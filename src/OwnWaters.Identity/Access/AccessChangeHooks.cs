using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OwnWaters.Identity;

/// <summary>
/// The per-context state ending access needs, held by the app's context (<see cref="IIdentityDb.AccessHooks"/>, one
/// <c>new()</c> per context): whether an access change waits for its save or commit, and what runs once the current
/// transaction commits. From HomePort's <c>HomePortDb.AccessChanged</c>, <c>OnCommit</c> and <c>TransactionEnded</c>.
/// </summary>
public sealed class AccessChangeHooks
{
    private readonly List<(Guid Transaction, Action Run)> _onCommit = [];

    /// <summary>An access change waits for its save or transaction commit to bump <see cref="AccessGeneration"/>.</summary>
    internal bool Pending { get; set; }

    /// <summary>
    /// Call after changing users or sessions with <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> in a way that can end or
    /// narrow access (revoking sessions, for example), so caches of access decisions drop what they read. Tracked changes
    /// through <c>SaveChanges</c> are noticed on their own. Inside a transaction it bumps again when that commits.
    /// </summary>
    public void AccessChanged(DatabaseFacade database)
    {
        ArgumentNullException.ThrowIfNull(database);
        AccessGeneration.Bump();
        Pending |= database.CurrentTransaction is not null;
    }

    /// <summary>
    /// Runs <paramref name="action"/> once the current transaction commits, never when it's rolled back or abandoned: for
    /// what mustn't happen over a change that didn't, such as an email about it.
    /// </summary>
    public void OnCommit(DatabaseFacade database, Action action)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(action);
        _onCommit.Add(((database.CurrentTransaction ?? throw new InvalidOperationException("OnCommit needs a transaction.")).TransactionId, action));
    }

    /// <summary>Called by <see cref="AccessGeneration.Interceptor"/> when a transaction commits or rolls back.</summary>
    internal void TransactionEnded(Guid transaction, bool committed)
    {
        var due = committed ? _onCommit.Where(pending => pending.Transaction == transaction).ToList() : [];
        // Anything else was left by a transaction that was abandoned.
        _onCommit.Clear();
        foreach (var (_, run) in due)
        {
            run();
        }
    }
}
