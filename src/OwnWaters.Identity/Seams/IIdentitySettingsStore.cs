namespace OwnWaters.Identity;

/// <summary>
/// The app's saved settings, one JSON document per section (<c>signin</c>, <c>ldap</c>, the single sign-on providers),
/// with the same section names and JSON the app has today, so nothing is entered again. HomePort's adapter reads and
/// writes its <c>Settings</c> rows. The library only goes through <see cref="IdentitySettings"/>, which keeps fields the
/// library doesn't know and checks the version.
/// </summary>
public interface IIdentitySettingsStore
{
    /// <summary>The section's JSON and its version now, or null when it was never saved.</summary>
    Task<StoredSettings?> ReadAsync(string section, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the section's JSON when its version is still <paramref name="expectedVersion"/> (null: when it was never
    /// saved), in one statement, and returns false without writing when someone else saved it in between. Each write gives
    /// the section a new version.
    /// </summary>
    Task<bool> WriteAsync(string section, string json, string? expectedVersion, CancellationToken cancellationToken = default);
}

/// <summary>A section's JSON as stored, and its version (opaque to the library: HomePort's adapter uses the row's <c>Updated</c>).</summary>
public sealed record StoredSettings(string Json, string Version);

/// <summary>A section's settings, and the version they were read at, for the ETag of a page or API answer.</summary>
public sealed record VersionedSettings<T>(T Value, string? Version);
