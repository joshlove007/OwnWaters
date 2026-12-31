using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace OwnWaters.Identity;

/// <summary>
/// How a secret submitted from a page or the API is applied, the same for every app. From HomePort's <c>SecretStore</c>
/// (with the trimming of pasted keys from HomePort #336).
/// </summary>
public static partial class IdentitySecrets
{
    /// <summary>A secret setting that starts with this reads the secret from the file after it (HomePort's <c>SecretStore.FileReferencePrefix</c>).</summary>
    public const string FileReferencePrefix = "file:";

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

    /// <summary>
    /// <see cref="IIdentitySecretStore.ResolveAsync"/> as HomePort's <c>SecretStore.ResolveAsync</c> does it, for an app's
    /// adapter: a <see cref="FileReferencePrefix"/> value reads that absolute file (trailing whitespace trimmed), anything
    /// else reads the stored secret <paramref name="name"/>. A missing or unreadable file gives null and a warning that
    /// names the secret and the path, never the value.
    /// </summary>
    public static async Task<string?> ResolveAsync(IIdentitySecretStore store, string name, string? settingValue, ILogger logger, string appName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(logger);
        if (settingValue is null || !settingValue.StartsWith(FileReferencePrefix, StringComparison.Ordinal))
        {
            return await store.GetAsync(name, cancellationToken);
        }

        var path = settingValue[FileReferencePrefix.Length..];
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            LogMissingFile(logger, name, path);
            return null;
        }

        try
        {
            return (await File.ReadAllTextAsync(path, cancellationToken)).TrimEnd();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            // For example a Docker secret only root may read. Treated like a missing file, so callers fail safe.
            LogUnreadableFile(logger, name, path, appName, exception.GetType().Name);
            return null;
        }
    }

    [LoggerMessage(EventId = 106, Level = LogLevel.Warning, Message = "Secret {Name} points at {Path}, which isn't an existing absolute file path")]
    private static partial void LogMissingFile(ILogger logger, string name, string path);

    [LoggerMessage(EventId = 107, Level = LogLevel.Warning, Message = "Secret {Name} points at {Path}, which {App} can't read ({Reason}). Check the file's owner and permissions.")]
    private static partial void LogUnreadableFile(ILogger logger, string name, string path, string app, string reason);
}
