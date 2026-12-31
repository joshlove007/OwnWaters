using System.Diagnostics.CodeAnalysis;

namespace OwnWaters.Identity;

/// <summary>
/// How a secret submitted from a page or the API is applied, the same for every app. From HomePort's <c>SecretStore</c>
/// (with the trimming of pasted keys from HomePort #336).
/// </summary>
public static class IdentitySecrets
{
    /// <summary>
    /// What the UI and API show instead of a stored secret. Sent back unchanged, it means "keep the stored value", so
    /// reading settings and saving them again never wipes a working credential.
    /// </summary>
    public const string Masked = "***Secure***";

    // Keys and tokens an app or provider made, by how their names end. HomePort's own exceptions for secrets that aren't
    // the library's (a widget's token that may be a password) stay in HomePort's SecretStore.
    private static readonly string[] MadeSecrets = ["apiKey", "ApiKey", "token", "Token", "clientSecret", "webhookSecret", ".secretKey", ".publicKey"];

    /// <summary>
    /// Whether a submitted value is <see cref="Masked"/>, whitespace around it ignored (a pasted or padded mask is still
    /// the mask). Every "keep the stored secret" decision uses this, so it always agrees with <see cref="ApplyAsync"/>.
    /// </summary>
    public static bool IsMasked(string? submitted) => submitted is not null && submitted.Trim() == Masked;

    /// <summary>Whether a submitted value leaves the stored secret as it is: null or <see cref="IsMasked"/>.</summary>
    public static bool KeepsStored([NotNullWhen(false)] string? submitted) => submitted is null || IsMasked(submitted);

    /// <summary>
    /// <paramref name="submitted"/> as it's stored under <paramref name="name"/>: without the spaces and line breaks that
    /// came along when a key or token was pasted (a client secret, say). A password, and a secret the library doesn't know,
    /// stays as typed: a space can be part of it.
    /// </summary>
    [return: NotNullIfNotNull(nameof(submitted))]
    public static string? Cleaned(string name, string? submitted)
    {
        ArgumentNullException.ThrowIfNull(name);
        return !name.StartsWith("unmapped.", StringComparison.Ordinal) &&
            Array.Exists(MadeSecrets, end => name.EndsWith(end, StringComparison.Ordinal)) ? submitted?.Trim() : submitted;
    }

    /// <summary>
    /// Applies a value submitted from a form or the API: null or <see cref="Masked"/> (<see cref="IsMasked"/>) leaves the
    /// secret as it is, an empty string removes it, anything else replaces it, <see cref="Cleaned"/>.
    /// </summary>
    public static async Task ApplyAsync(IIdentitySecretStore store, string name, string? submitted, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (KeepsStored(submitted))
        {
            return;
        }

        submitted = Cleaned(name, submitted);
        if (submitted.Length == 0)
        {
            await store.RemoveAsync(name, cancellationToken);
        }
        else
        {
            await store.SetAsync(name, submitted, cancellationToken);
        }
    }
}
