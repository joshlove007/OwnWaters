using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OwnWaters.Identity;

/// <summary>
/// Registered by <see cref="IdentityServices.AddOwnWatersIdentity"/>, so an app can't forget the startup checks: when the
/// host starts it runs <see cref="IdentityServices.CheckSeams"/> and <see cref="IdentityStartup.CheckAsync"/> on a fresh
/// context, and stops the host if either fails. With <see cref="OwnWatersIdentityOptions.FillIdentifiersAtStart"/> it
/// then runs <see cref="IdentityStartup.FillIdentifiersAsync"/> and <see cref="IdentityStartup.ClearReservedEmailsAsync"/>
/// too; that needs the app's migrations to have run before the host starts. First it checks the secret folders
/// (<see cref="SecretFileRules.Check"/>): a bad one is dropped, logged as an error and listed in
/// <see cref="IdentityStartupReport"/>, and with <see cref="BadSecretRoot.Stop"/> the host doesn't start.
/// </summary>
internal sealed partial class IdentityStartupService(IServiceProvider services, IOptions<OwnWatersIdentityOptions> options, IdentityStartupReport report, ILogger<IdentityStartupService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var app = options.Value.AppName;
        try
        {
            // A bad secret root is dropped either way; Stop also keeps the host from starting.
            var rules = options.Value.SecretFiles;
            var problems = rules.Check();
            report.SecretRootProblems = problems;
            foreach (var problem in problems)
            {
                LogBadSecretRoot(logger, problem.Root, problem.Reason, app);
            }

            if (problems.Count > 0 && rules.OnBadRoot == BadSecretRoot.Stop)
            {
                throw new InvalidOperationException(
                    $"The secret folder {problems[0].Root} {problems[0].Reason}. Fix the secret folders in the configuration, or set SecretFiles.OnBadRoot to Ignore.");
            }

            IdentityServices.CheckSeams(services);
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IIdentityDb>();
            await IdentityStartup.CheckAsync(db, cancellationToken);
            if (!options.Value.FillIdentifiersAtStart)
            {
                return;
            }

            await IdentityStartup.FillIdentifiersAsync(db, logger, app, cancellationToken);
            var time = scope.ServiceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
            await IdentityStartup.ClearReservedEmailsAsync(db, scope.ServiceProvider.GetRequiredService<IIdentityAudit>(), time, logger, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidOperationException or OptionsValidationException)
        {
            LogCheckFailed(logger, exception, app);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(EventId = 110, Level = LogLevel.Error, Message = "The secret folder {Root} {Reason}, so {App} doesn't read secret files from it. Fix the secret folders in the configuration")]
    private static partial void LogBadSecretRoot(ILogger logger, string root, string reason, string app);

    [LoggerMessage(EventId = 109, Level = LogLevel.Critical, Message = "{App} can't start: its setup for OwnWaters.Identity is incomplete. The error says what to add")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception, string app);
}
