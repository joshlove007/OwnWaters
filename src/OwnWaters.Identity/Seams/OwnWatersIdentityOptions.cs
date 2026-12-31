namespace OwnWaters.Identity;

/// <summary>The app's startup options for the library: <c>services.AddOwnWatersIdentity(o =&gt; ...)</c>.</summary>
public sealed class OwnWatersIdentityOptions
{
    /// <summary>The app's name in messages, for example "HomePort".</summary>
    public string AppName { get; set; } = string.Empty;

    /// <summary>Every purpose string and secret name (<see cref="IdentityProtectionNames.HomePort"/> for HomePort).</summary>
    public IdentityProtectionNames? ProtectionNames { get; set; }
}
