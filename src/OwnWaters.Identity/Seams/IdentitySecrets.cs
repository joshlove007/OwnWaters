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
    /// <see cref="IIdentitySecretStore.ResolveAsync"/> for an app's adapter: a <see cref="FileReferencePrefix"/> value
    /// reads that file (trailing whitespace trimmed), anything else reads the stored secret <paramref name="name"/>. The
    /// file must be under one of <paramref name="rules"/>' roots and not under a refused folder. <c>..</c>, UNC, device
    /// and <c>name:stream</c> paths and control characters are refused by the text alone. Inside the root the path is
    /// walked one step at a time, and a link that leads out is refused without touching what it points at, even if it
    /// would come back. Only a regular file of 1 to 64 KB is read, at most 64 KB plus one byte from the open file and
    /// with a timeout, and blank text is refused. A refused, missing, unreadable or empty file all give null and the
    /// same warning, so the setting can't be used to probe for files. The value is never logged, and the path only with
    /// control characters escaped.
    /// </summary>
    public static async Task<string?> ResolveAsync(IIdentitySecretStore store, string name, string? settingValue, SecretFileRules rules, ILogger logger, string appName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(logger);
        if (settingValue is null || !settingValue.StartsWith(FileReferencePrefix, StringComparison.Ordinal))
        {
            return await store.GetAsync(name, cancellationToken);
        }

        var path = settingValue[FileReferencePrefix.Length..];
        try
        {
            if (SecretFile(path, rules) is { } file && await SecretPaths.ReadAsync(file, rules.UsableRoots(), rules.RefusedFolders(), cancellationToken) is { } text)
            {
                return text;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // A file the walk or the read can't handle is unreadable, never an error in sign-in.
        catch (Exception)
#pragma warning restore CA1031
        {
            // For example a Docker secret only root may read: the same answer as a missing file.
        }

        LogSecretFileRefused(logger, name, SecretPaths.ForLog(path), appName);
        return null;
    }

    /// <summary>The real path to read, or null when the rules refuse it. Touches the disk only once the full path passes.</summary>
    internal static string? SecretFile(string path, SecretFileRules rules) =>
        // Without a data folder nothing is read: it couldn't be refused.
        SecretPaths.FullPath(path) is { } full && SecretFileRules.Acceptable(rules.DataFolder)
            ? SecretPaths.Find(full, rules.UsableRoots(), rules.RefusedFolders())
            : null;

    [LoggerMessage(EventId = 106, Level = LogLevel.Warning, Message = "Secret {Name} points at {Path}, which {App} won't read: it must be an existing, readable, non-empty regular file under the secret folders the operator set")]
    private static partial void LogSecretFileRefused(ILogger logger, string name, string path, string app);
}
