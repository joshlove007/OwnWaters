using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Tests;

/// <summary>An app's context as the library expects it: its own tables plus the library's mapping and helpers.</summary>
internal class TestDb(DbContextOptions options) : DbContext(options), IIdentityDb
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();

    public DbSet<AccountToken> AccountTokens => Set<AccountToken>();

    public DbSet<Invite> Invites => Set<Invite>();

    public DbSet<KnownDevice> KnownDevices => Set<KnownDevice>();

    public DbSet<UserIdentifier> UserIdentifiers => Set<UserIdentifier>();

    public AccessChangeHooks AccessHooks { get; } = new();

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        OwnWatersIdentityDb.SaveChanges(this, acceptAllChangesOnSuccess, base.SaveChanges);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        OwnWatersIdentityDb.SaveChangesAsync(this, acceptAllChangesOnSuccess, base.SaveChangesAsync, cancellationToken);

    /// <summary>A save the way an app that forgot the helpers would do it.</summary>
    protected int SaveChangesWithoutSync(bool acceptAllChangesOnSuccess) => base.SaveChanges(acceptAllChangesOnSuccess);

    /// <inheritdoc cref="SaveChangesWithoutSync"/>
    protected Task<int> SaveChangesWithoutSyncAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken) =>
        base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.AddInterceptors(AccessGeneration.Interceptor);

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyOwnWatersIdentity();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ApplyOwnWatersConventions();

    public static DbContextOptions Options(string path) =>
        new DbContextOptionsBuilder<TestDb>().UseSqlite($"Data Source={path};Pooling=False;Foreign Keys=True").Options;
}

/// <summary>A real SQLite file in the temp folder, deleted afterwards.</summary>
internal sealed class TempDatabase : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ownwaters-identity-{Guid.NewGuid():N}.db");

    public DbContextOptions Options => TestDb.Options(Path);

    public TestDb Open() => new(Options);

    public async Task<TestDb> CreateAsync(CancellationToken cancellationToken)
    {
        var db = Open();
        await db.Database.EnsureCreatedAsync(cancellationToken);
        return db;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(Path))
        {
            File.SetAttributes(Path, FileAttributes.Normal);
        }

        foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
        {
            File.Delete(Path + suffix);
        }
    }
}
