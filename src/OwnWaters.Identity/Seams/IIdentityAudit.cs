namespace OwnWaters.Identity;

/// <summary>
/// The app's audit log. An entry is always saved in the same transaction as the change it records, as HomePort's
/// <c>AdminAudit.Add</c> does: <see cref="Add"/> adds it to the caller's own context and doesn't save, so the library's next
/// save writes both, or neither. HomePort's adapter adds its <c>AuditEntry</c> rows; Rigging's adds its own.
/// </summary>
public interface IIdentityAudit
{
    /// <summary>Adds <paramref name="entry"/> to <paramref name="db"/>, unsaved.</summary>
    void Add(IIdentityDb db, IdentityAuditEntry entry);
}

/// <summary>One audit entry, with HomePort's fields. Never put a secret in <see cref="Detail"/>.</summary>
public sealed record IdentityAuditEntry
{
    /// <summary>When, UTC.</summary>
    public required DateTime Time { get; init; }

    /// <summary>A short dotted key, HomePort's current names, for example <c>signin.ok</c> or <c>user.update</c>.</summary>
    public required string Action { get; init; }

    /// <summary>Who, or null for an anonymous or system action.</summary>
    public int? UserId { get; init; }

    /// <summary>The user name at the time.</summary>
    public string? Username { get; init; }

    /// <summary>What happened, in words.</summary>
    public string? Detail { get; init; }

    /// <summary>Through what: <c>ui</c>, <c>api:12</c>, <c>cli</c> and so on, or null.</summary>
    public string? Via { get; init; }

    /// <summary>For a sign-in, the session it started.</summary>
    public string? SessionId { get; init; }
}
