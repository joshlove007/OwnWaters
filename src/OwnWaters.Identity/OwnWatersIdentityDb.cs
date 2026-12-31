using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity;

/// <summary>
/// What HomePort's <c>HomePortDb</c> does beyond holding tables, for the app's own context to call from its overrides:
/// <code>
/// public override int SaveChanges(bool acceptAllChangesOnSuccess) =&gt;
///     OwnWatersIdentityDb.SaveChanges(this, acceptAllChangesOnSuccess, base.SaveChanges);
/// public override Task&lt;int&gt; SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =&gt;
///     OwnWatersIdentityDb.SaveChangesAsync(this, acceptAllChangesOnSuccess, base.SaveChangesAsync, cancellationToken);
/// </code>
/// It keeps <see cref="UserIdentifier"/> rows in step with the accounts. An account's identifier rows are read and
/// written in one write-locked transaction (the caller's, else one of its own), so two saves changing the same account
/// at once can't both keep the key they wrote. <see cref="IdentityStartup.CheckAsync"/> fails when it isn't called.
/// </summary>
public static class OwnWatersIdentityDb
{
    // The contexts whose saves came through each helper, for IdentityStartup.CheckAsync. Weak, so contexts are still
    // collected. Sync and async are kept apart: an app that wires up only one would otherwise pass the check.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DbContext, object> UsedSync = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DbContext, object> UsedAsync = [];
    private static readonly object Seen = new();

    /// <summary>Whether a synchronous save of <paramref name="db"/> has come through <see cref="SaveChanges"/>.</summary>
    internal static bool WasUsedSync(DbContext db) => UsedSync.TryGetValue(db, out _);

    /// <summary>Whether an asynchronous save of <paramref name="db"/> has come through <see cref="SaveChangesAsync"/>.</summary>
    internal static bool WasUsedAsync(DbContext db) => UsedAsync.TryGetValue(db, out _);

    /// <summary>The synchronous save: <paramref name="baseSave"/> is the context's <c>base.SaveChanges</c>.</summary>
    public static int SaveChanges(DbContext db, bool acceptAllChangesOnSuccess, Func<bool, int> baseSave)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(baseSave);
        UsedSync.AddOrUpdate(db, Seen);
        using var transaction = db.Database.CurrentTransaction is null && UserIdentifier.HasChanges(db)
            ? db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable)
            : null;
        try
        {
            UserIdentifier.SyncAsync(db, async: false, CancellationToken.None).GetAwaiter().GetResult();
            if (transaction is null)
            {
                return baseSave(acceptAllChangesOnSuccess);
            }

            // Changes count as saved only once the transaction is committed, so a failed commit leaves them to save again.
            var saved = baseSave(false);
            transaction.Commit();
            if (acceptAllChangesOnSuccess)
            {
                db.ChangeTracker.AcceptAllChanges();
            }

            return saved;
        }
        finally
        {
            UserIdentifier.Forget(db);
        }
    }

    /// <summary>The asynchronous save: <paramref name="baseSave"/> is the context's <c>base.SaveChangesAsync</c>.</summary>
    public static async Task<int> SaveChangesAsync(
        DbContext db, bool acceptAllChangesOnSuccess, Func<bool, CancellationToken, Task<int>> baseSave, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(baseSave);
        UsedAsync.AddOrUpdate(db, Seen);
        await using var transaction = db.Database.CurrentTransaction is null && UserIdentifier.HasChanges(db)
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            await UserIdentifier.SyncAsync(db, async: true, cancellationToken);
            if (transaction is null)
            {
                return await baseSave(acceptAllChangesOnSuccess, cancellationToken);
            }

            // Changes count as saved only once the transaction is committed, so a failed commit leaves them to save again.
            // Once written, the commit isn't abandoned because the caller went away.
            var saved = await baseSave(false, cancellationToken);
            await transaction.CommitAsync(CancellationToken.None);
            if (acceptAllChangesOnSuccess)
            {
                db.ChangeTracker.AcceptAllChanges();
            }

            return saved;
        }
        finally
        {
            UserIdentifier.Forget(db);
        }
    }
}
