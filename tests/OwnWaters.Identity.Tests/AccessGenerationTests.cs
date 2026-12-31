using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Tests;

[CollectionDefinition(nameof(AccessGenerationTests), DisableParallelization = true)]
public sealed class AccessGenerationRunsAlone;

/// <summary>
/// Ending access at once. Runs alone: <see cref="AccessGeneration"/> is process-wide, and other tests' saves would move
/// it in between.
/// </summary>
[Collection(nameof(AccessGenerationTests))]
public sealed class AccessGenerationTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static async Task<(TempDatabase Temp, TestDb Db, User User)> SeedAsync()
    {
        var temp = new TempDatabase();
        var db = await temp.CreateAsync(Cancel);
        var user = new User { Username = "ann" };
        db.Users.Add(user);
        db.Sessions.Add(new Session { Id = "s1", User = user, Expires = DateTime.UtcNow.AddDays(1) });
        await db.SaveChangesAsync(Cancel);
        return (temp, db, user);
    }

    [Fact]
    public async Task A_changed_account_or_session_moves_the_number_when_saved_and_a_new_one_does_not()
    {
        var (temp, db, user) = await SeedAsync();
        using (temp)
        await using (db)
        {
            var before = AccessGeneration.Current;
            db.Users.Add(new User { Username = "bob" });
            await db.SaveChangesAsync(Cancel);
            Assert.Equal(before, AccessGeneration.Current);

            user.Disabled = true;
            await db.SaveChangesAsync(Cancel);
            Assert.Equal(before + 1, AccessGeneration.Current);

            (await db.Sessions.SingleAsync(Cancel)).Revoked = true;
            db.SaveChanges();
            Assert.Equal(before + 2, AccessGeneration.Current);
        }
    }

    [Fact]
    public async Task Inside_a_transaction_it_moves_on_save_and_again_on_commit_but_not_on_rollback()
    {
        var (temp, db, user) = await SeedAsync();
        using (temp)
        await using (db)
        {
            var before = AccessGeneration.Current;
            await using (var transaction = await db.Database.BeginTransactionAsync(Cancel))
            {
                user.GroupId = GroupLevels.Guest;
                await db.SaveChangesAsync(Cancel);
                Assert.Equal(before + 1, AccessGeneration.Current);
                await transaction.CommitAsync(Cancel);
            }

            Assert.Equal(before + 2, AccessGeneration.Current);

            await using (var transaction = await db.Database.BeginTransactionAsync(Cancel))
            {
                user.Locked = true;
                await db.SaveChangesAsync(Cancel);
                await transaction.RollbackAsync(Cancel);
            }

            Assert.Equal(before + 3, AccessGeneration.Current);
            // The rolled-back change left nothing pending for the next commit.
            await using (var transaction = await db.Database.BeginTransactionAsync(Cancel))
            {
                await transaction.CommitAsync(Cancel);
            }

            Assert.Equal(before + 3, AccessGeneration.Current);
        }
    }

    [Fact]
    public async Task A_bulk_change_calls_access_changed_and_inside_a_transaction_that_waits_for_the_commit_too()
    {
        var (temp, db, _) = await SeedAsync();
        using (temp)
        await using (db)
        {
            var before = AccessGeneration.Current;
            await db.Sessions.ExecuteUpdateAsync(s => s.SetProperty(x => x.Revoked, true), Cancel);
            Assert.Equal(before, AccessGeneration.Current);
            db.AccessHooks.AccessChanged(db);
            Assert.Equal(before + 1, AccessGeneration.Current);

            await using var transaction = await db.Database.BeginTransactionAsync(Cancel);
            await db.Users.ExecuteUpdateAsync(s => s.SetProperty(x => x.Disabled, true), Cancel);
            db.AccessHooks.AccessChanged(db);
            Assert.Equal(before + 2, AccessGeneration.Current);
            await transaction.CommitAsync(Cancel);
            Assert.Equal(before + 3, AccessGeneration.Current);
        }
    }

    [Fact]
    public async Task On_commit_runs_only_when_its_transaction_commits()
    {
        var (temp, db, _) = await SeedAsync();
        using (temp)
        await using (db)
        {
            var ran = new List<string>();
            Assert.Throws<InvalidOperationException>(() => db.AccessHooks.OnCommit(db, () => ran.Add("none")));
            await using (var other = temp.Open())
            {
                // Another context's hooks would wait for the wrong transaction.
                Assert.Throws<ArgumentException>(() => other.AccessHooks.AccessChanged(db));
            }

            await using (var transaction = await db.Database.BeginTransactionAsync(Cancel))
            {
                db.AccessHooks.OnCommit(db, () => ran.Add("rolled back"));
                await transaction.RollbackAsync(Cancel);
            }

            await using (var transaction = await db.Database.BeginTransactionAsync(Cancel))
            {
                db.AccessHooks.OnCommit(db, () => ran.Add("committed"));
                Assert.Empty(ran);
                await transaction.CommitAsync(Cancel);
            }

            Assert.Equal(["committed"], ran);
        }
    }

    [Fact]
    public async Task A_command_publishes_a_stamp_only_when_it_changed_access()
    {
        var store = new CountingStore();
        var since = AccessGeneration.Current;

        await AccessGeneration.PublishAsync(store, since, Cancel);
        Assert.Equal(0, store.Writes);

        var (temp, db, user) = await SeedAsync();
        using (temp)
        await using (db)
        {
            since = AccessGeneration.Current;
            user.Disabled = true;
            await db.SaveChangesAsync(Cancel);
        }

        await AccessGeneration.PublishAsync(store, since, Cancel);
        Assert.Equal(1, store.Writes);
    }

    private sealed class CountingStore : IAccessGenerationStore
    {
        public int Writes { get; private set; }

        public Task<string?> ReadSharedAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

        public Task WriteSharedAsync(CancellationToken cancellationToken = default)
        {
            Writes++;
            return Task.CompletedTask;
        }
    }
}
