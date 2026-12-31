namespace OwnWaters.Identity;

/// <summary>
/// Where a <c>file:</c> secret may be read from. Only files under <see cref="Roots"/> are read, checked on the full path
/// and again on the real target after links are followed, and never under <see cref="Refused"/>. The operator names
/// them in the app's configuration or environment at startup, never through a setting a page or an API token can write.
/// </summary>
public sealed record SecretFileRules
{
    /// <summary>The folder Docker and Kubernetes mount secrets in.</summary>
    public static readonly IReadOnlyList<string> DefaultRoots = ["/run/secrets"];

    /// <summary>The folders secret files may be in: <see cref="DefaultRoots"/> unless the operator names others.</summary>
    public IReadOnlyList<string> Roots { get; init; } = DefaultRoots;

    /// <summary>Folders never read even under a root: the app's data folder, which holds its keys and database.</summary>
    public IReadOnlyList<string> Refused { get; init; } = [];
}
