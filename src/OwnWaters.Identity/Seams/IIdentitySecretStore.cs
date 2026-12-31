namespace OwnWaters.Identity;

/// <summary>
/// The app's encrypted secret store (client secrets, the LDAP bind password, two-factor secrets). HomePort's adapter is
/// its <c>SecretStore</c>; Rigging's is its own. The library never logs or returns a secret, and changes them only
/// through <see cref="IdentitySecrets.ApplyAsync"/>.
/// </summary>
public interface IIdentitySecretStore
{
    /// <summary>The plaintext, or null when there's no such secret or it can't be decrypted.</summary>
    Task<string?> GetAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Whether a secret with this name is stored, whether or not it can still be decrypted.</summary>
    Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Stores <paramref name="plaintext"/> under <paramref name="name"/>, encrypted, replacing what was there.</summary>
    Task SetAsync(string name, string plaintext, CancellationToken cancellationToken = default);

    /// <summary>Removes the secret, if there is one.</summary>
    Task RemoveAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// The value for a secret setting that may point at a file instead (<c>file:/run/secrets/name</c>, as
    /// <see cref="IdentitySecrets.FileReferencePrefix"/>): that file is read, trailing whitespace trimmed, and nothing is
    /// stored; otherwise the stored secret <paramref name="name"/>. Only files the operator's
    /// <see cref="SecretFileRules"/> allow are read; null when the file is refused, missing or can't be read, so sign-in
    /// fails safe. <see cref="IdentitySecrets.ResolveAsync"/> implements it.
    /// </summary>
    Task<string?> ResolveAsync(string name, string? settingValue, CancellationToken cancellationToken = default);
}
