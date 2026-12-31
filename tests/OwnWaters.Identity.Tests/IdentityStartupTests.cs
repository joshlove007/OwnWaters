using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace OwnWaters.Identity.Tests;

/// <summary>The startup checks and the identifier fill, ported from HomePort's DatabaseTests.</summary>
public sealed class IdentityStartupTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    // Without any keys a taken name would go unnoticed later.
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task The_app_only_starts_with_account_identifiers_it_cant_update_when_it_has_some(bool readOnly, bool hasKeys)
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using (var db = await temp.CreateAsync(cancel))
        {
            db.Users.Add(new User { Username = "Zo\u00eb", Email = "zoe@example.test" });
            await db.SaveChangesAsync(cancel);
            await db.UserIdentifiers.Where(row => !hasKeys || row.Kind == UserIdentifier.EmailKind).ExecuteDeleteAsync(cancel);
            if (!readOnly)
            {
                await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER no_keys BEFORE INSERT ON UserIdentifiers BEGIN SELECT RAISE(ABORT, 'full'); END", cancel);
            }

            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = DELETE", cancel);
        }

        SqliteConnection.ClearAllPools();
        var logger = new ListLogger();
        File.SetAttributes(temp.Path, readOnly ? FileAttributes.ReadOnly : FileAttributes.Normal);
        await using (var db = temp.Open())
        {
            await IdentityStartup.CheckAsync(db, cancel);
            if (!hasKeys)
            {
                await Assert.ThrowsAnyAsync<Exception>(() => IdentityStartup.FillIdentifiersAsync(db, logger, "HomePort", cancel));
                Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Critical &&
                    entry.Message.StartsWith("HomePort can't start", StringComparison.Ordinal) &&
                    entry.Message.Contains("Check that the database file and the data folder can be written to", StringComparison.Ordinal));
                return;
            }

            Assert.Equal(0, await IdentityStartup.FillIdentifiersAsync(db, logger, "HomePort", cancel));
            Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning &&
                entry.Message.StartsWith("Couldn't update the account identifiers for sign-in, so HomePort starts", StringComparison.Ordinal));
        }

        SqliteConnection.ClearAllPools();
        File.SetAttributes(temp.Path, FileAttributes.Normal);
        await using var after = temp.Open();
        Assert.Equal(1, await after.UserIdentifiers.CountAsync(cancel));
        Assert.Equal("Zo\u00eb", (await AccountLookup.FindForSignInAsync(after, "Zo\u00eb", cancel))?.Username);
    }

    [Fact]
    public async Task A_fresh_database_gets_the_default_groups_and_logs_what_it_filled()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await temp.CreateAsync(cancel);

        Assert.Equal(
            [(0, "Admin"), (1, "Co-Admin"), (2, "Super User"), (3, "Power User"), (4, "User"), (999, "Guest")],
            (await db.Groups.OrderBy(g => g.Id).ToListAsync(cancel)).Select(g => (g.Id, g.Name)));
        Assert.Equal(GroupLevels.User, (await db.Groups.SingleAsync(g => g.IsDefault, cancel)).Id);

        // An account written around the model, as one from before the table existed.
        await db.Database.OpenConnectionAsync(cancel);
        await UserIdentifierTests.InsertAsync(db.Database.GetDbConnection(), "Users", new() { ["Id"] = 3, ["Username"] = "Ann" }, cancel);
        var logger = new ListLogger();
        Assert.Equal(1, await IdentityStartup.FillIdentifiersAsync(db, logger, "Rigging", cancel));
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Information && entry.Message == "Indexed 1 account identifier(s) for sign-in and collision checks");
    }

    [Fact]
    public async Task Dates_come_back_as_utc()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using (var db = await temp.CreateAsync(cancel))
        {
            db.Users.Add(new User { Username = "Ann", Created = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc), LastLogin = new DateTime(2026, 12, 31, 13, 0, 0, DateTimeKind.Utc) });
            await db.SaveChangesAsync(cancel);
        }

        await using var read = temp.Open();
        var user = await read.Users.AsNoTracking().SingleAsync(cancel);
        Assert.Equal(DateTimeKind.Utc, user.Created.Kind);
        Assert.Equal(DateTimeKind.Utc, user.LastLogin!.Value.Kind);
        Assert.Equal(new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc), user.Created);
    }

    [Fact]
    public async Task The_check_passes_for_a_context_set_up_as_documented()
    {
        using var temp = new TempDatabase();
        await using var db = await temp.CreateAsync(TestContext.Current.CancellationToken);

        await IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task The_check_fails_without_the_identifier_sync_in_saves()
    {
        using var temp = new TempDatabase();
        await using var db = new NoSyncDb(temp.Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("OwnWatersIdentityDb.SaveChanges", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_fails_with_only_the_async_helper()
    {
        using var temp = new TempDatabase();
        await using var db = new AsyncOnlyDb(temp.Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("OwnWatersIdentityDb.SaveChanges", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_fails_with_only_the_sync_helper()
    {
        using var temp = new TempDatabase();
        await using var db = new SyncOnlyDb(temp.Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_check_fails_without_utc_dates()
    {
        using var temp = new TempDatabase();
        await using var db = new NoUtcDb(temp.Options);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("ApplyOwnWatersConventions", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_fails_without_the_access_interceptor()
    {
        using var temp = new TempDatabase();
        await using var db = new NoInterceptorDb(temp.Options);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("AccessGeneration.Interceptor", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_refuses_a_context_with_unsaved_changes()
    {
        using var temp = new TempDatabase();
        await using var db = await temp.CreateAsync(TestContext.Current.CancellationToken);
        db.Users.Add(new User { Username = "Ann" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_check_fails_when_access_hooks_are_new_on_every_read()
    {
        using var temp = new TempDatabase();
        await using var db = new FreshHooksDb(temp.Options);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("one AccessHooks", error.Message, StringComparison.Ordinal);
    }

    private sealed class FreshHooksDb(DbContextOptions options) : TestDb(options), IIdentityDb
    {
        AccessChangeHooks IIdentityDb.AccessHooks => new();
    }

    [Fact]
    public async Task The_check_fails_when_the_entities_are_mapped_without_the_library()
    {
        using var temp = new TempDatabase();
        await using var db = new NoMappingDb(temp.Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("ApplyOwnWatersIdentity()", error.Message, StringComparison.Ordinal);

        // What the check stops: without the mapping, two accounts get the same sign-in name.
        db.Users.AddRange(new User { Username = "ann" }, new User { Username = "ANN" });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task The_check_compares_the_mapping_not_only_the_marker()
    {
        using var temp = new TempDatabase();
        await using var db = new MarkerOnlyDb(temp.Options);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
        Assert.Contains("ApplyOwnWatersIdentity()", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_fails_when_the_app_undoes_part_of_the_mapping()
    {
        using var temp = new TempDatabase();
        await using (var db = new NotUniqueDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("User's index on Username must be unique", error.Message, StringComparison.Ordinal);
        }

        await using (var db = new NoCollationDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("User.Username must use the collation NOCASE", error.Message, StringComparison.Ordinal);
        }

        await using (var db = new NoCascadeDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("KnownDevice.UserId must be deleted with its User", error.Message, StringComparison.Ordinal);
        }

        await using (var db = new NoExpiresConverterDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("Session.Expires must use the converter UtcConverter", error.Message, StringComparison.Ordinal);
        }

        await using (var db = new UserFilterDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("User has a query filter", error.Message, StringComparison.Ordinal);
        }

        await using (var db = new ColumnTypeDb(temp.Options))
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken));
            Assert.Contains("User.Username must be stored as TEXT", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task The_check_allows_the_app_to_add_to_the_mapping()
    {
        using var temp = new TempDatabase();
        await using var db = new MoreMappingDb(temp.Options);
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        await IdentityStartup.CheckAsync(db, TestContext.Current.CancellationToken);
    }

    private sealed class NoSyncDb(DbContextOptions options) : TestDb(options)
    {
        public override int SaveChanges(bool acceptAllChangesOnSuccess) => SaveChangesWithoutSync(acceptAllChangesOnSuccess);

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
            SaveChangesWithoutSyncAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private sealed class AsyncOnlyDb(DbContextOptions options) : TestDb(options)
    {
        public override int SaveChanges(bool acceptAllChangesOnSuccess) => SaveChangesWithoutSync(acceptAllChangesOnSuccess);
    }

    private sealed class SyncOnlyDb(DbContextOptions options) : TestDb(options)
    {
        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
            SaveChangesWithoutSyncAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private sealed class NoInterceptorDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }
    }

    private sealed class NoUtcDb(DbContextOptions options) : TestDb(options)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
        }
    }

    private sealed class NoMappingDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
        }
    }

    private sealed class MarkerOnlyDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.HasAnnotation(IdentityModelCheck.Marker, true);
    }

    private sealed class NotUniqueDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique(false);
        }
    }

    private sealed class NoCollationDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().Property(u => u.Username).UseCollation(null);
        }
    }

    private sealed class NoCascadeDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<KnownDevice>().HasOne<User>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    private sealed class NoExpiresConverterDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Session>().Property(s => s.Expires).HasConversion((Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter?)null);
        }
    }

    private sealed class UserFilterDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().HasQueryFilter(u => u.Id > 0);
        }
    }

    private sealed class ColumnTypeDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().Property(u => u.Username).HasColumnType("BLOB");
        }
    }

    private sealed class MoreMappingDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().HasIndex(u => u.DisplayName);
            modelBuilder.Entity<Group>().HasData(new Group { Id = 5, Name = "Friends" });
        }
    }
}
