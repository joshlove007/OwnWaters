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
/// too; that needs the app's migrations to have run before the host starts.
/// </summary>
internal sealed partial class IdentityStartupService(IServiceProvider services, IOptions<OwnWatersIdentityOptions> options, ILogger<IdentityStartupService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var app = options.Value.AppName;
        try
        {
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

    [LoggerMessage(EventId = 109, Level = LogLevel.Critical, Message = "{App} can't start: its setup for OwnWaters.Identity is incomplete. The error says what to add")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception, string app);
}
