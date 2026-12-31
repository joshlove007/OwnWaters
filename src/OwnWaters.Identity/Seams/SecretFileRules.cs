namespace OwnWaters.Identity;

/// <summary>
/// Where a <c>file:</c> secret may be read from. Only files under <see cref="Roots"/> are read, checked on the full path
/// and then walked one step at a time, a link followed only while it stays in the root, and never under
/// <see cref="Refused"/> or the app's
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

    /// <summary>
    /// The roots that are dropped, with why: not a full path, a network or device path, a path with <c>..</c>, a
    /// filesystem root, or one that contains the data folder or is inside it. Empty when every root is usable.
    /// </summary>
    public IReadOnlyList<SecretRootProblem> Check()
    {
        var problems = new List<SecretRootProblem>();
        var data = Acceptable(DataFolder) ? SecretPaths.FullPath(DataFolder) : null;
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
        var data = Acceptable(DataFolder) ? SecretPaths.FullPath(DataFolder) : null;
        return [.. Roots.Where(root => Problem(root, data) is null).Select(root => SecretPaths.FullPath(root)!)];
    }

    /// <summary>The folders never read: <see cref="Refused"/> and the data folder, as full paths.</summary>
    internal List<string> RefusedFolders() => [.. Refused.Append(DataFolder).Where(Acceptable).Select(folder => SecretPaths.FullPath(folder)!)];

    private static string? Problem(string? root, string? data)
    {
        if (string.IsNullOrWhiteSpace(root))
        {
            return "is empty";
        }

        if (root.Any(char.IsControl))
        {
            return "contains a control character";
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

        if (SecretPaths.FullPath(root) is not { } full)
        {
            return "is not a plain path";
        }

        if (string.Equals(full, Path.TrimEndingDirectorySeparator(Path.GetPathRoot(full) ?? string.Empty), SecretPaths.PathComparison))
        {
            return "is a filesystem root";
        }

        if (data is null)
        {
            return "can't be used without the app's data folder";
        }

        // Compared as written and with links followed, so a link can't hide that a root holds the data folder.
        string realRoot = full, realData = data;
        try
        {
            (realRoot, realData) = (SecretPaths.RealFolder(full), SecretPaths.RealFolder(data));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return "can't be looked into";
        }

        if (SecretPaths.IsInside(data, full) || SecretPaths.IsInside(realData, realRoot))
        {
            return "contains the app's data folder";
        }

        return SecretPaths.IsInside(full, data) || SecretPaths.IsInside(realRoot, realData) ? "is inside the app's data folder" : null;
    }

    // Fully qualified and a plain path (SecretPaths.FullPath).
    internal static bool Acceptable(string? path) =>
        !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) && SecretPaths.FullPath(path) is not null;

    private static bool IsNetworkOrDevice(string path) =>
        path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)
        || path.StartsWith(@"\??\", StringComparison.Ordinal);

    private static bool HasParentSegment(string path) => path.Split('/', '\\').Contains("..");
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
