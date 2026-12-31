using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OwnWaters.Identity;

/// <summary>
/// A number that changes whenever an account or session changes in a way that can end or narrow someone's access:
/// sign-out, revoked sessions, a lock, disable, delete, group or security-stamp change. In-memory caches of access
/// decisions (HomePort's forward auth) ignore anything they read under an older number, so such changes apply at once.
/// A reader takes <see cref="Current"/> before it reads the database, and keeps what it read only while the number is
/// unchanged.
/// Tracked changes to users and sessions are noticed by <see cref="Interceptor"/> (once when saved, again when their
/// transaction commits); code that changes them with <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> calls
/// <see cref="AccessChangeHooks.AccessChanged"/>.
/// The number only lives in this process. A command line beside the web app publishes a new shared stamp through the
/// app's <see cref="IAccessGenerationStore"/> once its change is committed (<see cref="PublishAsync"/>), and the web
/// app's cache notices it. From HomePort's <c>HomePort.Data.AccessGeneration</c>.
/// </summary>
public static class AccessGeneration
{
    private static long _value;

    /// <summary>The number now.</summary>
    public static long Current => Interlocked.Read(ref _value);

    /// <summary>
    /// The EF Core interceptor the app adds to its context (<c>optionsBuilder.AddInterceptors(AccessGeneration.Interceptor)</c>
    /// in <c>OnConfiguring</c>). <see cref="IdentityStartup.CheckAsync"/> fails without it.
    /// </summary>
    public static IInterceptor Interceptor => AccessInterceptor.Instance;

    internal static void Bump() => Interlocked.Increment(ref _value);

    /// <summary>
    /// For a process beside the web app (an admin or import command): when access changed here since
    /// <paramref name="since"/> (an earlier <see cref="Current"/>), publishes a new shared stamp. Call once the change
    /// is committed, so the web app can't cache what it reads in between under the new stamp.
    /// </summary>
    public static async Task PublishAsync(IAccessGenerationStore store, long since, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (Current == since)
        {
            return;
        }

        await store.WriteSharedAsync(cancellationToken);
    }

    private sealed class AccessInterceptor : ISaveChangesInterceptor, IDbTransactionInterceptor
    {
        public static AccessInterceptor Instance { get; } = new();

        public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Notice(eventData.Context);
            return result;
        }

        public ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Notice(eventData.Context);
            return ValueTask.FromResult(result);
        }

        public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            Saved(eventData.Context);
            return result;
        }

        public ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            Saved(eventData.Context);
            return ValueTask.FromResult(result);
        }

        public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) => Committed(eventData);

        public Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            Committed(eventData);
            return Task.CompletedTask;
        }

        public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => Forget(eventData);

        public Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            Forget(eventData);
            return Task.CompletedTask;
        }

        private static void Notice(DbContext? context)
        {
            if (context is IIdentityDb db && context.ChangeTracker.Entries().Any(entry =>
                    entry.Entity is User or Session && entry.State is EntityState.Modified or EntityState.Deleted))
            {
                db.AccessHooks.Pending = true;
            }
        }

        private static void Saved(DbContext? context)
        {
            if (context is IIdentityDb { AccessHooks.Pending: true } db)
            {
                Bump();
                // Inside a transaction, bump again on commit: a cache filled meanwhile still read the old rows.
                db.AccessHooks.Pending = db.Database.CurrentTransaction is not null;
            }
        }

        private static void Committed(TransactionEndEventData eventData)
        {
            if (eventData.Context is not IIdentityDb db)
            {
                return;
            }

            if (db.AccessHooks.Pending)
            {
                Bump();
                db.AccessHooks.Pending = false;
            }

            db.AccessHooks.TransactionEnded(eventData.TransactionId, committed: true);
        }

        private static void Forget(TransactionEndEventData eventData)
        {
            if (eventData.Context is IIdentityDb db)
            {
                db.AccessHooks.Pending = false;
                db.AccessHooks.TransactionEnded(eventData.TransactionId, committed: false);
            }
        }
    }
}
