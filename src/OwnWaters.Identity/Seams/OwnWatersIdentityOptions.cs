namespace OwnWaters.Identity;

/// <summary>The app's startup options for the library: <c>services.AddOwnWatersIdentity(dataFolder, o =&gt; ...)</c>.</summary>
public sealed class OwnWatersIdentityOptions
{
    /// <summary>The app's name in messages, for example "HomePort".</summary>
    public string AppName { get; set; } = string.Empty;

    /// <summary>Every purpose string and secret name (<see cref="IdentityProtectionNames.HomePort"/> for HomePort).</summary>
    public IdentityProtectionNames? ProtectionNames { get; set; }

    /// <summary>
    /// Whether the library's startup service also runs <see cref="IdentityStartup.FillIdentifiersAsync"/> and
    /// <see cref="IdentityStartup.ClearReservedEmailsAsync"/> after its checks. Set it when the app migrates its database
    /// before the host starts (HomePort's <c>await app.MigrateHomePortDataAsync()</c> before <c>RunAsync</c>). Leave it off
    /// when the app already calls them itself after its migrations, as HomePort's <c>DatabaseSetup</c> does today. Off by
    /// default.
    /// </summary>
    public bool FillIdentifiersAtStart { get; set; }

    /// <summary>
    /// Where <c>file:</c> secrets may be read from (<see cref="SecretFileRules"/>): <c>/run/secrets</c> unless the operator
    /// names other folders. Set it from configuration or the environment, never from a setting a page or token can write.
    /// The data folder given to <see cref="IdentityServices.AddOwnWatersIdentity"/> is always refused.
    /// </summary>
    public SecretFileRules SecretFiles { get; set; } = new();
}
