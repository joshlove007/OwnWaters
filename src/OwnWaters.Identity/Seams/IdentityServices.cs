using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace OwnWaters.Identity;

/// <summary>Registers the library, and checks that the app provides every seam.</summary>
public static class IdentityServices
{
    /// <summary>The seams the app must register itself, in the order the startup message names them.</summary>
    public static IReadOnlyList<Type> RequiredSeams { get; } =
    [
        typeof(IAccessGenerationStore), typeof(ISessionCookieNames), typeof(IIdentitySettingsStore), typeof(IIdentitySecretStore), typeof(IIdentityAudit),
    ];

    /// <summary>
    /// Adds the library's options, checked when the host starts: an app name, and protection names with none blank and
    /// no purpose twice. The app registers the seams (<see cref="RequiredSeams"/>) itself.
    /// </summary>
    public static IServiceCollection AddOwnWatersIdentity(this IServiceCollection services, Action<OwnWatersIdentityOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.AddOptions<OwnWatersIdentityOptions>()
            .Configure(configure)
            .Validate(options => !string.IsNullOrWhiteSpace(options.AppName), "OwnWatersIdentityOptions.AppName is blank.")
            .Validate(options => options.ProtectionNames is { } names && names.Problem() is null,
                "OwnWatersIdentityOptions.ProtectionNames is missing, has a blank name or uses a purpose twice.")
            .ValidateOnStart();
        return services;
    }

    /// <summary>
    /// Fails, naming them, when a seam in <see cref="RequiredSeams"/> isn't registered. Without
    /// <see cref="IAccessGenerationStore"/>, say, a command line's sign-out would never reach the web app's caches, and
    /// every test of the library alone would still pass. Call it at startup next to <see cref="IdentityStartup.CheckAsync"/>.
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
