using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace OwnWaters.Identity;

/// <summary>
/// Compares the app's model with what <see cref="OwnWatersIdentityModel.ApplyOwnWatersIdentity"/> declares, so a context
/// that only finds the entities through its DbSets (no unique names, no NOCASE, no default groups, no cascades) or that
/// changes the mapping afterwards doesn't start. That covers column types, value converters (the UTC one on every
/// date), concurrency tokens and value generation, and no query filter on a library entity. The app may add to the identity tables but not take anything away.
/// </summary>
internal static class IdentityModelCheck
{
    /// <summary>Set on the model by <see cref="OwnWatersIdentityModel.ApplyOwnWatersIdentity"/>.</summary>
    internal const string Marker = "OwnWaters:IdentityMapping";

    private static readonly Lazy<IModel> Reference = new(() =>
    {
        using var db = new ReferenceDb();
        return db.GetService<IDesignTimeModel>().Model;
    });

    /// <summary>The first way the app's model differs from the library's mapping, or null when it has all of it.</summary>
    internal static string? Difference(IModel app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (app.FindAnnotation(Marker) is null)
        {
            return "it doesn't call it";
        }

        foreach (var wanted in Reference.Value.GetEntityTypes())
        {
            var name = wanted.ClrType.Name;
            var found = app.FindEntityType(wanted.ClrType);
            if (found is null)
            {
                return $"{name} isn't mapped";
            }

            if (found.GetTableName() != wanted.GetTableName() || found.GetSchema() != wanted.GetSchema())
            {
                return $"{name} must be in the table {wanted.GetTableName()}";
            }

            if (!SameNames(found.FindPrimaryKey()?.Properties, wanted.FindPrimaryKey()?.Properties))
            {
                return $"{name} has a different key";
            }

            // A filter would hide accounts from sign-in, lookups and the collision checks.
            if (found.GetDeclaredQueryFilters().Count > 0)
            {
                return $"{name} has a query filter, and the library's entities can't have one";
            }

            var problem = Properties(name, found, wanted) ?? Indexes(name, found, wanted)
                ?? ForeignKeys(name, found, wanted) ?? SeedData(name, found, wanted);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    private static string? Properties(string name, IEntityType found, IEntityType wanted)
    {
        foreach (var property in wanted.GetProperties())
        {
            var other = found.FindProperty(property.Name);
            if (other is null)
            {
                return $"{name}.{property.Name} isn't mapped";
            }

            if (other.GetColumnName() != property.GetColumnName() || other.IsNullable != property.IsNullable
                || other.GetMaxLength() != property.GetMaxLength())
            {
                return $"{name}.{property.Name} has a different column";
            }

            if (!string.Equals(other.GetCollation(), property.GetCollation(), StringComparison.OrdinalIgnoreCase))
            {
                return $"{name}.{property.Name} must use the collation {property.GetCollation() ?? "of the database"}";
            }

            if (!Equals(other.GetDefaultValue(), property.GetDefaultValue()) || other.GetDefaultValueSql() != property.GetDefaultValueSql())
            {
                return $"{name}.{property.Name} has a different default";
            }

            if (!string.Equals(other.GetColumnType(), property.GetColumnType(), StringComparison.OrdinalIgnoreCase))
            {
                return $"{name}.{property.Name} must be stored as {property.GetColumnType()}";
            }

            if (ConverterOf(other) != ConverterOf(property))
            {
                return $"{name}.{property.Name} must use the converter {ConverterOf(property)?.Name ?? "none"} (dates: ApplyOwnWatersConventions)";
            }

            if (other.IsConcurrencyToken != property.IsConcurrencyToken || other.ValueGenerated != property.ValueGenerated)
            {
                return $"{name}.{property.Name} has a different concurrency token or value generation";
            }
        }

        return null;
    }

    private static Type? ConverterOf(IProperty property) =>
        (property.GetValueConverter() ?? property.FindTypeMapping()?.Converter)?.GetType();

    private static string? Indexes(string name, IEntityType found, IEntityType wanted)
    {
        foreach (var index in wanted.GetIndexes())
        {
            var columns = string.Join(", ", index.Properties.Select(p => p.Name));
            var match = found.GetIndexes().FirstOrDefault(i => SameNames(i.Properties, index.Properties));
            if (match is null)
            {
                return $"{name} needs an index on {columns}";
            }

            if (match.IsUnique != index.IsUnique || match.GetFilter() != index.GetFilter())
            {
                return index.IsUnique ? $"{name}'s index on {columns} must be unique" : $"{name}'s index on {columns} is different";
            }
        }

        return null;
    }

    private static string? ForeignKeys(string name, IEntityType found, IEntityType wanted)
    {
        foreach (var key in wanted.GetForeignKeys())
        {
            var columns = string.Join(", ", key.Properties.Select(p => p.Name));
            var match = found.GetForeignKeys().FirstOrDefault(k =>
                SameNames(k.Properties, key.Properties) && k.PrincipalEntityType.ClrType == key.PrincipalEntityType.ClrType);
            if (match is null)
            {
                return $"{name}.{columns} must refer to {key.PrincipalEntityType.ClrType.Name}";
            }

            if (match.DeleteBehavior != key.DeleteBehavior || match.IsRequired != key.IsRequired || match.IsUnique != key.IsUnique)
            {
                return $"{name}.{columns} must be deleted with its {key.PrincipalEntityType.ClrType.Name} ({key.DeleteBehavior})";
            }
        }

        return null;
    }

    private static string? SeedData(string name, IEntityType found, IEntityType wanted)
    {
        var rows = found.GetSeedData().ToList();
        foreach (var row in wanted.GetSeedData())
        {
            if (!rows.Any(r => row.All(value => r.TryGetValue(value.Key, out var other) && Equals(other, value.Value))))
            {
                return $"{name} is missing a default row";
            }
        }

        return null;
    }

    private static bool SameNames(IReadOnlyList<IPropertyBase>? a, IReadOnlyList<IPropertyBase>? b) =>
        a is null || b is null ? a == b : a.Select(p => p.Name).SequenceEqual(b.Select(p => p.Name), StringComparer.Ordinal);

    /// <summary>
    /// The library's mapping alone, with <see cref="IIdentityDb"/>'s DbSets, which name the tables. Building its model opens
    /// no connection.
    /// </summary>
    private sealed class ReferenceDb : DbContext
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<Group> Groups => Set<Group>();
        public DbSet<Session> Sessions => Set<Session>();
        public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
        public DbSet<AccountToken> AccountTokens => Set<AccountToken>();
        public DbSet<Invite> Invites => Set<Invite>();
        public DbSet<KnownDevice> KnownDevices => Set<KnownDevice>();
        public DbSet<UserIdentifier> UserIdentifiers => Set<UserIdentifier>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite("Data Source=:memory:");

        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyOwnWatersIdentity();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
            configurationBuilder.ApplyOwnWatersConventions();
    }
}
