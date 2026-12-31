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
    /// file must be under one of <paramref name="rules"/>' roots, on its full path and on its real target after links
    /// are followed, and not under a refused folder; <c>..</c>, UNC and device paths are refused. Nothing about a refused
    /// path is looked up on disk, and a refused, missing or unreadable file all give null and the same warning, so the
    /// setting can't be used to probe for files. The value is never logged.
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
        var file = SecretFile(path, rules);
        if (file is not null)
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Exists && info.Length <= MaxSecretFileBytes)
                {
                    return (await File.ReadAllTextAsync(file, cancellationToken)).TrimEnd();
                }
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
            {
                // For example a Docker secret only root may read: the same answer as a missing file.
            }
        }

        LogSecretFileRefused(logger, name, path, appName);
        return null;
    }

    /// <summary>A secret file is small; anything bigger isn't one.</summary>
    private const long MaxSecretFileBytes = 64 * 1024;

    private const int MaxLinks = 32;

    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>The real path to read, or null when the rules refuse it. Touches the disk only once the full path passes.</summary>
    internal static string? SecretFile(string path, SecretFileRules rules)
    {
        if (!Acceptable(path))
        {
            return null;
        }

        var full = Path.GetFullPath(path);
        var roots = rules.Roots.Where(Acceptable).Select(Path.GetFullPath).ToList();
        var refused = rules.Refused.Where(Acceptable).Select(Path.GetFullPath).ToList();
        if (!Allowed(full, roots, refused))
        {
            return null;
        }

        // Docker and Kubernetes secrets can be links inside the folder: check where they really lead.
        try
        {
            var real = RealPath(full, 0);
            var realRoots = roots.Select(root => RealPath(root, 0)).OfType<string>().ToList();
            var realRefused = refused.Concat(refused.Select(folder => RealPath(folder, 0)).OfType<string>()).ToList();
            return real is not null && Allowed(real, realRoots, realRefused) ? real : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Fully qualified, no "..", not UNC or a device path (\server, \?\, \.\, //server).
    private static bool Acceptable(string path) =>
        !string.IsNullOrWhiteSpace(path) && !path.Contains('\0', StringComparison.Ordinal)
        && !path.StartsWith(@"\\", StringComparison.Ordinal) && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.StartsWith(@"\??\", StringComparison.Ordinal)
        && !path.Split('/', '\\').Contains("..") && Path.IsPathFullyQualified(path);

    private static bool Allowed(string path, List<string> roots, List<string> refused) =>
        roots.Exists(root => Under(path, root)) && !refused.Exists(folder => Under(path, folder));

    private static bool Under(string path, string folder)
    {
        folder = Path.TrimEndingDirectorySeparator(folder);
        return path.Length > folder.Length && path.StartsWith(folder, PathComparison)
            && (path[folder.Length] == Path.DirectorySeparatorChar || path[folder.Length] == Path.AltDirectorySeparatorChar);
    }

    // The path with every link along it followed, or null when there are too many.
    private static string? RealPath(string full, int depth)
    {
        if (depth > MaxLinks)
        {
            return null;
        }

        var root = Path.GetPathRoot(full) ?? string.Empty;
        var current = root;
        foreach (var part in full[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(current, part);
            var info = new FileInfo(next);
            if (info.LinkTarget is null)
            {
                current = next;
                continue;
            }

            var target = info.ResolveLinkTarget(returnFinalTarget: true);
            var resolved = target is null ? null : RealPath(Path.GetFullPath(target.FullName), depth + 1);
            if (resolved is null)
            {
                return null;
            }

            current = resolved;
        }

        return current;
    }

    [LoggerMessage(EventId = 106, Level = LogLevel.Warning, Message = "Secret {Name} points at {Path}, which {App} won't read: it must be an existing, readable file under the secret folders the operator set")]
    private static partial void LogSecretFileRefused(ILogger logger, string name, string path, string app);
}
