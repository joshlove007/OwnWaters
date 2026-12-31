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
/// access rows without EF Core's interceptor seeing it. <see cref="CascadeProblems"/> checks that against the app's model.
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
    /// What's wrong with <see cref="Harmless"/> for the app's model: a harmless entity that isn't in it, or one whose
    /// delete cascades or sets null, directly or through other entities, into an entity that isn't harmless. Empty when
    /// it's sound. Run it in the app's tests with its context's model.
    /// </summary>
    public IReadOnlyList<string> CascadeProblems(IModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Validate();
        var problems = new List<string>();
        foreach (var name in Harmless.Keys.Order(StringComparer.Ordinal))
        {
            var entity = model.GetEntityTypes().FirstOrDefault(e => e.ClrType.FullName == name);
            if (entity is null)
            {
                problems.Add($"{name} is listed as harmless but isn't in the model");
                continue;
            }

            // Deleting a row changes every dependent a cascade or set-null reaches, so each of those must be harmless too.
            foreach (var key in entity.GetReferencingForeignKeys())
            {
                var dependent = key.DeclaringEntityType.ClrType.FullName ?? key.DeclaringEntityType.Name;
                if (key.DeleteBehavior is DeleteBehavior.Cascade or DeleteBehavior.SetNull && !Harmless.ContainsKey(dependent))
                {
                    problems.Add($"Deleting {name} changes {dependent} ({key.DeleteBehavior}), which isn't harmless");
                }
            }
        }

        return problems;
    }
}
