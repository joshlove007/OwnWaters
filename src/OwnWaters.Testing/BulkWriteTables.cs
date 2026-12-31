using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OwnWaters.Identity;

namespace OwnWaters.Testing;

/// <summary>
/// Which entity types <see cref="BulkUpdateScan"/> treats as holding access and which the app has said are harmless, by
/// full type name (<c>MyApp.Data.Tab</c>). A bulk write is matched by the entity type the compiler resolves its query
/// to, so aliases and qualified names can't pass an access entity off as harmless. An entity on neither list fails
/// like an access entity, so a new table needs a decision before it passes.
/// </summary>
/// <remarks>
/// A harmless entity must not cascade into an access entity: a database cascade (or SET NULL) on delete changes the
/// access rows without EF Core's interceptor seeing it. Nor may it share a table or an inheritance hierarchy with one
/// that isn't harmless. An app with a harmless list must run <see cref="HarmlessProblems"/> (or
/// <see cref="ThrowIfHarmlessProblems"/>) against its context's model in its tests.
/// </remarks>
public sealed record BulkWriteTables
{
    /// <summary>The library's entities, all treated as holding access.</summary>
    public static readonly IReadOnlySet<string> IdentityAccessEntities = new HashSet<string>(StringComparer.Ordinal)
    {
        typeof(User).FullName!, typeof(Group).FullName!, typeof(Session).FullName!, typeof(ExternalLogin).FullName!,
        typeof(UserIdentifier).FullName!, typeof(AccountToken).FullName!, typeof(Invite).FullName!, typeof(KnownDevice).FullName!,
    };

    /// <summary>The library's access entities and nothing marked harmless.</summary>
    public static BulkWriteTables Default { get; } = new();

    /// <summary>
    /// Entity types whose bulk writes need an <c>AccessChanged(...)</c> after them or a marker, and that can't be listed
    /// as harmless. The library's, plus any the app adds
    /// (<c>new() { AccessEntities = new HashSet&lt;string&gt;(BulkWriteTables.IdentityAccessEntities) { "MyApp.Data.Grant" } }</c>).
    /// </summary>
    public IReadOnlySet<string> AccessEntities { get; init; } = IdentityAccessEntities;

    /// <summary>
    /// Entity types the app has said hold no access, each with why. Their <c>ExecuteUpdate</c> and <c>ExecuteDelete</c>
    /// pass; raw SQL never does, because the scan can't tell what it writes.
    /// </summary>
    public IReadOnlyDictionary<string, string> Harmless { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Refuses a harmless entity without a reason, or one that's also an access entity.</summary>
    public void Validate()
    {
        foreach (var (entity, reason) in Harmless)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException($"The harmless entity {entity} needs a reason.", nameof(Harmless));
            }

            if (AccessEntities.Contains(entity))
            {
                throw new ArgumentException($"{entity} can't be both an access entity and harmless.", nameof(Harmless));
            }
        }
    }

    /// <summary>
    /// What's wrong with <see cref="Harmless"/> for the app's model. Empty when it's sound. A harmless entity is wrong when
    /// it isn't in the model; when a base or derived type isn't harmless; when it shares its table (table splitting, an
    /// owned type) with an entity that isn't; or when its delete cascades or sets null into an entity that isn't. Run it
    /// in the app's tests with its context's model.
    /// </summary>
    public IReadOnlyList<string> HarmlessProblems(IModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Validate();
        var problems = new List<string>();
        foreach (var name in Harmless.Keys.Order(StringComparer.Ordinal))
        {
            var entity = model.GetEntityTypes().FirstOrDefault(e => NameOf(e) == name);
            if (entity is null)
            {
                problems.Add($"{name} is listed as harmless but isn't in the model");
                continue;
            }

            // A write through one type of a hierarchy reaches the rows of the others.
            foreach (var related in entity.GetAllBaseTypes().Concat(entity.GetDerivedTypes()))
            {
                if (!IsHarmless(related))
                {
                    problems.Add($"{name} shares an inheritance hierarchy with {NameOf(related)}, which isn't harmless");
                }
            }

            // A bulk write to a shared table changes the other entity's rows too.
            if (entity.GetTableName() is { } table)
            {
                var schema = entity.GetSchema();
                foreach (var other in model.GetEntityTypes().Where(e => e != entity && e.GetTableName() == table && e.GetSchema() == schema))
                {
                    if (!IsHarmless(other) && !entity.GetAllBaseTypes().Contains(other) && !entity.GetDerivedTypes().Contains(other))
                    {
                        problems.Add($"{name} shares its table {table} with {NameOf(other)}, which isn't harmless");
                    }
                }
            }

            // Deleting a row changes every dependent a cascade or set-null reaches, so each of those must be harmless too.
            foreach (var key in entity.GetReferencingForeignKeys())
            {
                if (key.DeleteBehavior is DeleteBehavior.Cascade or DeleteBehavior.SetNull && !IsHarmless(key.DeclaringEntityType))
                {
                    problems.Add($"Deleting {name} changes {NameOf(key.DeclaringEntityType)} ({key.DeleteBehavior}), which isn't harmless");
                }
            }
        }

        return problems;
    }

    /// <summary>Throws, listing every problem, when <see cref="HarmlessProblems"/> finds any: one line in the app's test.</summary>
    public void ThrowIfHarmlessProblems(IModel model)
    {
        var problems = HarmlessProblems(model);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException("The harmless bulk-write list doesn't fit the model:\n" + string.Join("\n", problems));
        }
    }

    private bool IsHarmless(IReadOnlyTypeBase type) => Harmless.ContainsKey(NameOf(type));

    // Shared-type and owned entities may have no CLR type of their own; their name is what's listed then.
    private static string NameOf(IReadOnlyTypeBase type) =>
        type.HasSharedClrType ? type.Name : type.ClrType.FullName ?? type.Name;
}
