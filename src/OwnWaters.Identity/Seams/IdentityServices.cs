using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace OwnWaters.Identity;

/// <summary>Registers the library, and checks that the app provides every seam.</summary>
public static class IdentityServices
{
    /// <summary>The seams the app must register itself, in the order the startup message names them.</summary>
    public static IReadOnlyList<Type> RequiredSeams { get; } =
    [
        typeof(IIdentityDb), typeof(IAccessGenerationStore), typeof(ISessionCookieNames), typeof(IIdentitySettingsStore), typeof(IIdentitySecretStore), typeof(IIdentityAudit),
    ];

    /// <summary>
    /// Adds the library's options, checked when the host starts: an app name, and protection names with none blank and
    /// no purpose twice. The app registers the seams (<see cref="RequiredSeams"/>, its context as a scoped
    /// <see cref="IIdentityDb"/> among them) itself. Also adds a hosted service that runs <see cref="CheckSeams"/> and
    /// <see cref="IdentityStartup.CheckAsync"/> when the host starts and stops it if either fails. The identifier fill
    /// runs there too with <see cref="OwnWatersIdentityOptions.FillIdentifiersAtStart"/>; otherwise the app calls
    /// <see cref="IdentityStartup.FillIdentifiersAsync"/> after its migrations, as today.
    /// </summary>
    /// <param name="services">The app's services.</param>
    /// <param name="dataFolder">
    /// The app's data folder (its keys and database), as a full path. File secrets are never read from it, whatever
    /// <see cref="SecretFileRules.Refused"/> says, and a secret root that contains it or is inside it is dropped.
    /// </param>
    /// <param name="configure">Sets the options.</param>
    public static IServiceCollection AddOwnWatersIdentity(this IServiceCollection services, string dataFolder, Action<OwnWatersIdentityOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        if (!SecretFileRules.Acceptable(dataFolder))
        {
            throw new ArgumentException("The app's data folder must be a full local path.", nameof(dataFolder));
        }

        services.TryAddSingleton<IdentityStartupReport>();
        services.AddOptions<OwnWatersIdentityOptions>()
            .Configure(configure)
            .PostConfigure(options => options.SecretFiles = (options.SecretFiles ?? new()) with { DataFolder = dataFolder })
            .Validate(options => !string.IsNullOrWhiteSpace(options.AppName), "OwnWatersIdentityOptions.AppName is blank.")
            .Validate(options => options.ProtectionNames is { } names && names.Problem() is null,
                "OwnWatersIdentityOptions.ProtectionNames is missing, has a blank name or uses a purpose twice.")
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, IdentityStartupService>());
        return services;
    }

    /// <summary>
    /// Fails, naming them, when a seam in <see cref="RequiredSeams"/> isn't registered. Without
    /// <see cref="IAccessGenerationStore"/>, say, a command line's sign-out would never reach the web app's caches, and
    /// every test of the library alone would still pass. The startup service from <see cref="AddOwnWatersIdentity"/> calls it.
    /// </summary>
    public static void CheckSeams(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var check = services.GetService<IServiceProviderIsService>();
        var missing = RequiredSeams.Where(seam => check is null ? services.GetService(seam) is null : !check.IsService(seam)).Select(seam => seam.Name).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"The app must register {string.Join(", ", missing)} for OwnWaters.Identity.");
        }

        _ = services.GetRequiredService<IOptions<OwnWatersIdentityOptions>>().Value;
    }
}
