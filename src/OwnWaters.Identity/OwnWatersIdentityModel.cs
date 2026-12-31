using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace OwnWaters.Identity;

/// <summary>
/// The library's EF Core mapping, with HomePort's table and column names, types, keys and indexes exactly, so HomePort's
/// database doesn't change. Copied from <c>HomePortDb.OnModelCreating</c> and <c>ConfigureConventions</c>. The library
/// ships no migrations: each app owns its tables and adds a migration when a library release changes the model.
/// </summary>
public static class OwnWatersIdentityModel
{
    /// <summary>
    /// Maps users, groups, sessions, external logins, account tokens, invites, known devices and user identifiers. Call
    /// it from the app's <c>OnModelCreating</c>. Only tables HomePort already has are here. The app may add indexes, columns
    /// and relationships of its own, but <see cref="IdentityStartup.CheckAsync"/> fails if it changes or drops any of these.
    /// </summary>
    public static ModelBuilder ApplyOwnWatersIdentity(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // NOCASE makes SQLite compare (and enforce uniqueness) without regard to ASCII case, like Organizr.
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Username).UseCollation("NOCASE");
            user.HasIndex(u => u.Username).IsUnique();
            user.Property(u => u.Email).UseCollation("NOCASE");
            user.HasIndex(u => u.Email);
            user.Property(u => u.IsLocalAccount).HasDefaultValue(false);
            // Unique when set (SQLite allows any number of NULLs in a unique index).
            user.Property(u => u.PrincipalName).UseCollation("NOCASE");
            user.HasIndex(u => u.PrincipalName).IsUnique();
        });

        modelBuilder.Entity<Group>(group =>
        {
            group.Property(g => g.Name).UseCollation("NOCASE");
            group.HasIndex(g => g.Name).IsUnique();
            group.HasData(CreateDefaultGroups());
        });

        modelBuilder.Entity<Session>();

        modelBuilder.Entity<ExternalLogin>(login =>
        {
            login.HasIndex(l => new { l.Provider, l.Issuer, l.Subject }).IsUnique();
            // One identity per provider per user, so two sign-ins racing can't both attach one.
            login.HasIndex(l => new { l.UserId, l.Provider }).IsUnique();
        });

        modelBuilder.Entity<AccountToken>(token =>
        {
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasIndex(t => t.Expires);
            token.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Invite>(invite =>
        {
            invite.HasIndex(i => i.CodeHash).IsUnique();
            invite.HasIndex(i => i.CreatedByUserId);
        });

        modelBuilder.Entity<KnownDevice>(device =>
        {
            device.HasIndex(d => new { d.UserId, d.Key }).IsUnique();
            device.HasOne<User>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserIdentifier>();
        // IdentityStartup.CheckAsync looks for this, then compares the model with this method's.
        modelBuilder.HasAnnotation(IdentityModelCheck.Marker, true);
        return modelBuilder;
    }

    /// <summary>
    /// Marks every date as UTC when it's read: SQLite has no time zone, so values come back as Unspecified, and expiry
    /// times would compare wrongly. Call it from the app's <c>ConfigureConventions</c>.
    /// </summary>
    public static ModelConfigurationBuilder ApplyOwnWatersConventions(this ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcConverter>();
        return configurationBuilder;
    }

    /// <summary>
    /// The groups every install starts with, at Organizr's levels (HomePort's <c>HomePortDb.DefaultGroups</c>). New objects
    /// each time, so nobody can change the seed data by changing one.
    /// </summary>
    public static Group[] CreateDefaultGroups() =>
    [
        new() { Id = GroupLevels.Admin, Name = "Admin" },
        new() { Id = GroupLevels.CoAdmin, Name = "Co-Admin" },
        new() { Id = GroupLevels.SuperUser, Name = "Super User" },
        new() { Id = GroupLevels.PowerUser, Name = "Power User" },
        new() { Id = GroupLevels.User, Name = "User", IsDefault = true },
        new() { Id = GroupLevels.Guest, Name = "Guest" },
    ];

    internal sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
