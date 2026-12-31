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
    /// <param name="db">The context these hooks belong to, whose open transaction the second bump waits for.</param>
    public void AccessChanged(IIdentityDb db)
    {
        ArgumentNullException.ThrowIfNull(db);
        Check(db);
        AccessGeneration.Bump();
        Pending |= db.Database.CurrentTransaction is not null;
    }

    /// <summary>
    /// Runs <paramref name="action"/> once the current transaction commits, never when it's rolled back or abandoned: for
    /// what mustn't happen over a change that didn't, such as an email about it.
    /// </summary>
    public void OnCommit(IIdentityDb db, Action action)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(action);
        Check(db);
        _onCommit.Add(((db.Database.CurrentTransaction ?? throw new InvalidOperationException("OnCommit needs a transaction.")).TransactionId, action));
    }

    // Another context's hooks would wait for the wrong transaction.
    private void Check(IIdentityDb db)
    {
        if (!ReferenceEquals(db.AccessHooks, this))
        {
            throw new ArgumentException("Pass the context these hooks belong to: db.AccessHooks.AccessChanged(db).", nameof(db));
        }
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
