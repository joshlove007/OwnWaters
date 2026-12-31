namespace OwnWaters.Testing;

/// <summary>
/// Which tables <see cref="BulkUpdateScan"/> treats as holding access and which the app has said are harmless. Names
/// are the DbSet property (<c>db.Sessions</c>) or, for <c>Set&lt;T&gt;()</c>, the entity type (<c>Session</c>), compared
/// exactly. A table on neither list fails like an access table, so a new table needs a decision before it passes.
/// </summary>
public sealed record BulkWriteTables
{
    /// <summary>The library's access tables, as DbSets and as entity types.</summary>
    public static readonly IReadOnlySet<string> IdentityAccessTables = new HashSet<string>(StringComparer.Ordinal)
    {
        "Users", "Groups", "GroupLevels", "Sessions", "ExternalLogins", "UserIdentifiers", "AccountTokens",
        "User", "Group", "Session", "ExternalLogin", "UserIdentifier", "AccountToken",
    };

    /// <summary>The library's access tables and nothing marked harmless.</summary>
    public static BulkWriteTables Default { get; } = new();

    /// <summary>
    /// Tables whose bulk writes need an <c>AccessChanged(...)</c> after them or a marker. The library's, plus any the app
    /// adds (<c>Default with { AccessTables = [.. BulkWriteTables.IdentityAccessTables, "Tabs"] }</c>).
    /// </summary>
    public IReadOnlySet<string> AccessTables { get; init; } = IdentityAccessTables;

    /// <summary>
    /// Tables the app has said hold no access, each with why. Their <c>ExecuteUpdate</c> and <c>ExecuteDelete</c> pass;
    /// raw SQL never does, because the scan can't tell what it writes.
    /// </summary>
    public IReadOnlyDictionary<string, string> Harmless { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Refuses a harmless table without a reason, or one that's also an access table.</summary>
    public void Validate()
    {
        foreach (var (table, reason) in Harmless)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException($"The harmless table {table} needs a reason.", nameof(Harmless));
            }

            if (AccessTables.Contains(table))
            {
                throw new ArgumentException($"{table} can't be both an access table and harmless.", nameof(Harmless));
            }
        }
    }
}
