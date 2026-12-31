namespace OwnWaters.Identity;

/// <summary>
/// Where a <c>file:</c> secret may be read from. Only files under <see cref="Roots"/> are read, checked on the full path
/// and again on the real target after links are followed, and never under <see cref="Refused"/> or the app's
/// <see cref="DataFolder"/>. The operator names the roots in the app's configuration or environment at startup, never
/// through a setting a page or an API token can write.
/// </summary>
public sealed record SecretFileRules
{
    /// <summary>The folder Docker and Kubernetes mount secrets in.</summary>
    public static readonly IReadOnlyList<string> DefaultRoots = ["/run/secrets"];

    /// <summary>
    /// The folders secret files may be in: <see cref="DefaultRoots"/> unless the operator names others. A bad root (see
    /// <see cref="Check"/>) is never read from.
    /// </summary>
    public IReadOnlyList<string> Roots { get; init; } = DefaultRoots;

    /// <summary>More folders never read even under a root. The data folder is always refused as well.</summary>
    public IReadOnlyList<string> Refused { get; init; } = [];

    /// <summary>
    /// The app's data folder (its keys and database), always refused. <see cref="IdentityServices.AddOwnWatersIdentity"/>
    /// sets it from the folder the app passes; without one, no file secret is read at all.
    /// </summary>
    public string? DataFolder { get; init; }

    /// <summary>What startup does about a bad root. Either way the root is dropped and never read from.</summary>
    public BadSecretRoot OnBadRoot { get; init; } = BadSecretRoot.Ignore;

    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>
    /// The roots that are dropped, with why: not a full path, a network or device path, a path with <c>..</c>, a
    /// filesystem root, or one that contains the data folder or is inside it. Empty when every root is usable.
    /// </summary>
    public IReadOnlyList<SecretRootProblem> Check()
    {
        var problems = new List<SecretRootProblem>();
        var data = Acceptable(DataFolder) ? Path.GetFullPath(DataFolder!) : null;
        foreach (var root in Roots)
        {
            // The default is a Linux path; on Windows (a developer's machine) it simply never matches.
            if (DefaultRoots.Contains(root) && !Path.IsPathFullyQualified(root))
            {
                continue;
            }

            if (Problem(root, data) is { } reason)
            {
                problems.Add(new(root, reason));
            }
        }

        return problems;
    }

    /// <summary>The roots that pass <see cref="Check"/>, as full paths.</summary>
    internal List<string> UsableRoots()
    {
        var data = Acceptable(DataFolder) ? Path.GetFullPath(DataFolder!) : null;
        return [.. Roots.Where(root => Problem(root, data) is null).Select(Path.GetFullPath)];
    }

    /// <summary>The folders never read: <see cref="Refused"/> and the data folder, as full paths.</summary>
    internal List<string> RefusedFolders() => [.. Refused.Append(DataFolder).Where(Acceptable).Select(folder => Path.GetFullPath(folder!))];

    private static string? Problem(string? root, string? data)
    {
        if (string.IsNullOrWhiteSpace(root) || root.Contains('\0', StringComparison.Ordinal))
        {
            return "is empty";
        }

        if (IsNetworkOrDevice(root))
        {
            return "is a network or device path";
        }

        if (HasParentSegment(root))
        {
            return "contains ..";
        }

        if (!Path.IsPathFullyQualified(root))
        {
            return "is not a full path";
        }

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (string.Equals(full, Path.TrimEndingDirectorySeparator(Path.GetPathRoot(full) ?? string.Empty), PathComparison))
        {
            return "is a filesystem root";
        }

        if (data is null)
        {
            return "can't be used without the app's data folder";
        }

        if (Same(full, data) || Under(data, full))
        {
            return "contains the app's data folder";
        }

        return Under(full, data) ? "is inside the app's data folder" : null;
    }

    // Fully qualified, no "..", not UNC or a device path (\\server, \\?\, \\.\, //server).
    internal static bool Acceptable(string? path) =>
        !string.IsNullOrWhiteSpace(path) && !path.Contains('\0', StringComparison.Ordinal) && !IsNetworkOrDevice(path)
        && !HasParentSegment(path) && Path.IsPathFullyQualified(path);

    private static bool IsNetworkOrDevice(string path) =>
        path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)
        || path.StartsWith(@"\??\", StringComparison.Ordinal);

    private static bool HasParentSegment(string path) => path.Split('/', '\\').Contains("..");

    private static bool Same(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), PathComparison);

    /// <summary>Whether <paramref name="path"/> is strictly inside <paramref name="folder"/>.</summary>
    internal static bool Under(string path, string folder)
    {
        folder = Path.TrimEndingDirectorySeparator(folder);
        return path.Length > folder.Length && path.StartsWith(folder, PathComparison)
            && (path[folder.Length] == Path.DirectorySeparatorChar || path[folder.Length] == Path.AltDirectorySeparatorChar);
    }
}

/// <summary>What startup does about a bad secret root (<see cref="SecretFileRules.Check"/>).</summary>
public enum BadSecretRoot
{
    /// <summary>Drop it, log an error with the reason and list it in <see cref="IdentityStartupReport"/>; the app starts.</summary>
    Ignore,

    /// <summary>Drop it and stop the host from starting.</summary>
    Stop,
}

/// <summary>A secret root that is dropped, and why.</summary>
public sealed record SecretRootProblem(string Root, string Reason);

/// <summary>
/// What the library's startup service found that the app may want to show an Admin on its pages, such as dropped secret
/// roots. Registered by <see cref="IdentityServices.AddOwnWatersIdentity"/>; filled when the host starts.
/// </summary>
public sealed class IdentityStartupReport
{
    /// <summary>The secret roots that were dropped, with why. Empty when all are usable.</summary>
    public IReadOnlyList<SecretRootProblem> SecretRootProblems { get; internal set; } = [];
}
