using System.Security.Cryptography;
using System.Text;

namespace OwnWaters.Identity.Confirm;

/// <summary>Where the sensitive submit comes from, as the app's page tells it (Dock 1.6, docs/suite/confirm-its-you.md "Docked").</summary>
public enum ConfirmFrame
{
    /// <summary>The app's own page at the top level. Also every app that is never framed, such as HomePort today.</summary>
    TopLevel,

    /// <summary>Framed, and the browser proved the frame visible (IntersectionObserver v2 <c>isVisible</c>): the setting applies as at the top level.</summary>
    FramedVisible,

    /// <summary>
    /// Framed, and the browser can't prove the frame visible (Firefox and Safari today): every sensitive submit asks anew,
    /// whatever the setting says, and the 10-minute recent sign-in fallback doesn't count. A page that can't tell passes this.
    /// </summary>
    FramedUnproven,
}

/// <summary>A confirm recorded on a session: how it was given and when its window started.</summary>
public sealed record ConfirmWindowState(string How, DateTime At);

/// <summary>
/// The confirm a session carries (<see cref="Session.ConfirmedProvider"/> and <see cref="Session.ConfirmedAt"/>), in
/// HomePort's format (HomePort #362), so the sessions HomePort has today keep their window when it switches over. The
/// value is bound to the account's security stamp and level, so a new password, a reset second factor or a new level ends it.
/// </summary>
public static class ConfirmWindow
{
    /// <summary>With the app's own second factor (an authenticator code or a passkey).</summary>
    public const string ByCode = "code";

    /// <summary>With a recovery code.</summary>
    public const string ByRecoveryCode = "recovery";

    /// <summary>With the account's own password.</summary>
    public const string ByPassword = "password";

    /// <summary>A fresh sign-in at a provider with a second step, before the provider's id: <c>mfa:ship</c>.</summary>
    public const string WithSecondStep = "mfa:";

    /// <summary>A fresh sign-in at a provider without one.</summary>
    public const string WithSignIn = "sso:";

    /// <summary>The sign-in itself, with the provider's second step.</summary>
    public const string AtSignIn = "in:";

    /// <summary>What <see cref="Session.SecondFactor"/> holds when the identity provider said a second step was done.</summary>
    public const string ByProvider = "provider";

    /// <summary>The longest value <see cref="Session.ConfirmedProvider"/> holds (its column).</summary>
    public const int MaxStoredLength = 50;

    // "#" and 16 hex characters after the way it was confirmed.
    private const int StampLength = 17;

    /// <summary>
    /// The value to store in <see cref="Session.ConfirmedProvider"/> for <paramref name="how"/>. One that wouldn't fit the
    /// column, or that holds a <c>#</c>, is refused rather than cut short: build provider ways with <see cref="ForProvider"/>.
    /// </summary>
    public static string Stamp(string how, User user)
    {
        ArgumentException.ThrowIfNullOrEmpty(how);
        ArgumentNullException.ThrowIfNull(user);
        if (how.Length + StampLength > MaxStoredLength || how.Contains('#', StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"\"{how}\" can't be stored as a confirm: it must be at most {MaxStoredLength - StampLength} characters, without \"#\".", nameof(how));
        }

        return how + "#" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{user.SecurityStamp}|{user.GroupId}")))[..16];
    }

    /// <summary>
    /// The way a provider confirmed: <paramref name="kind"/> (<see cref="WithSecondStep"/>, <see cref="WithSignIn"/> or
    /// <see cref="AtSignIn"/>) and the provider's id, as HomePort stores it (<c>mfa:ship</c>). An id too long for the column,
    /// or holding <c>:</c>, <c>#</c> or <c>~</c>, is stored as <c>~</c> and 16 hex characters of its SHA-256 instead, so the
    /// value always fits and is never cut short. HomePort's reader today matches the id as it is for a second step, so
    /// <c>in:~…</c> and <c>mfa:~…</c> never count where one is needed. Where none is, while HomePort doesn't follow SHIP,
    /// it counts any <c>sso:</c> or <c>mfa:</c> value as a plain sign-in whatever the id, so those count there as any
    /// plain sign-in does. <see cref="IsProvider"/> matches both forms.
    /// </summary>
    public static string ForProvider(string kind, string providerId)
    {
        if (kind is not (WithSecondStep or WithSignIn or AtSignIn))
        {
            throw new ArgumentException("A provider confirms with a second step, without one, or at the sign-in.", nameof(kind));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        return kind.Length + providerId.Length + StampLength <= MaxStoredLength && providerId.IndexOfAny([':', '#', '~']) < 0
            ? kind + providerId
            : kind + "~" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(providerId)))[..16];
    }

    /// <summary>Whether <paramref name="how"/> is a provider confirm of <paramref name="kind"/> for <paramref name="providerId"/>, in either form.</summary>
    public static bool IsProvider(string how, string kind, string providerId) =>
        how is not null && string.Equals(how, ForProvider(kind, providerId), StringComparison.Ordinal);

    /// <summary>The confirm <paramref name="session"/> carries for <paramref name="user"/>, or null when it has none or it no longer holds for the account.</summary>
    public static ConfirmWindowState? Read(Session session, User user)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(user);
        return session is { ConfirmedProvider: { } value, ConfirmedAt: { } at } && session.UserId == user.Id &&
               value.Split('#')[0] is { Length: > 0 } how && how.Length + StampLength <= MaxStoredLength &&
               string.Equals(value, Stamp(how, user), StringComparison.Ordinal)
            ? new ConfirmWindowState(how, at)
            : null;
    }

    /// <summary>
    /// Starts the window on <paramref name="session"/> with a confirm given now, or at <paramref name="at"/> (a provider's
    /// <c>auth_time</c>), never later than now. The app saves the session. The window starts at a confirm only: nothing else
    /// moves it.
    /// </summary>
    public static void Record(Session session, User user, string how, DateTime now, DateTime? at = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        (session.ConfirmedProvider, session.ConfirmedAt) = (Stamp(how, user), at is { } time && time < now ? time : now);
    }

    /// <summary>
    /// A new session whose second factor was entered at that sign-in starts the window (HomePort's <c>SignInProof.Began</c>):
    /// with the app's own factor (<paramref name="ownFactorHow"/>, <see cref="ByCode"/> or <see cref="ByRecoveryCode"/>) from
    /// now, or with the provider's from the real sign-in time (<see cref="Session.AuthTime"/>) when the provider said so
    /// (<see cref="SaysSecondFactor"/>). A password-only sign-in, or one where a remembered device skipped the factor,
    /// starts nothing: the app passes no <paramref name="ownFactorHow"/> and no <see cref="ByProvider"/> then.
    /// </summary>
    /// <returns>Whether the window started.</returns>
    public static bool BeginAtSignIn(Session session, User user, DateTime now, string? ownFactorHow, string? mfaAcr = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (ownFactorHow is ByCode or ByRecoveryCode)
        {
            Record(session, user, ownFactorHow, now);
            return true;
        }

        if (ownFactorHow is not null)
        {
            throw new ArgumentException("Only the app's own factor or a recovery code starts the window at sign-in.", nameof(ownFactorHow));
        }

        // An auth_time more than the allowed skew ahead of the clock counts as no time (HomePort).
        if (session is { SecondFactor: ByProvider, AuthTime: { } authTime } && authTime <= now + ConfirmGate.MaxAuthTimeSkew &&
            ProviderOf(session.Method) is { } provider &&
            SaysSecondFactor(session.Amr?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [], session.Acr, mfaAcr))
        {
            Record(session, user, ForProvider(AtSignIn, provider), now, authTime);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Whether the provider said itself that a second step was done: <c>mfa</c> in <c>amr</c> (C10 1.2), or <c>acr</c>
    /// exactly the value an Admin set for the provider (<paramref name="mfaAcr"/>, HomePort's "two-factor acr"; none by
    /// default). A password next to another method isn't enough: a remembered device can be one.
    /// </summary>
    public static bool SaysSecondFactor(IReadOnlyCollection<string> amr, string? acr, string? mfaAcr)
    {
        ArgumentNullException.ThrowIfNull(amr);
        return amr.Contains("mfa", StringComparer.Ordinal) ||
               (!string.IsNullOrWhiteSpace(mfaAcr) && acr is not null && string.Equals(acr, mfaAcr.Trim(), StringComparison.Ordinal));
    }

    // oidc:ship -> ship.
    private static string? ProviderOf(string? method) =>
        method is { Length: > 5 } && method.StartsWith("oidc:", StringComparison.Ordinal) ? method[5..] : null;
}

/// <summary>
/// A confirm given just now in the dialog (HomePort's remembered sign-in proof, <c>SignInProof.Keep</c>). It belongs to
/// one person, one session and what it was asked for (<see cref="ConfirmFor"/>: the purpose and the group), under the
/// account's security stamp, and lasts <see cref="JustNow"/> from when it was given, never renewed. The app keeps it with
/// the session. One confirm makes at most one successful change: a <see cref="ConfirmChange"/> holds it while the change
/// runs, uses it up when the change succeeds, and gives it back for a retry when the change is refused. One given in a
/// frame the browser couldn't prove visible counts for that one submit only, with no retry.
/// </summary>
public sealed class ConfirmFresh
{
    /// <summary>As HomePort's <c>SignInProof.JustNow</c>.</summary>
    public static readonly TimeSpan JustNow = TimeSpan.FromMinutes(10);

    private const int Free = 0;
    private const int Held = 1;
    private const int Used = 2;

    private int _state;

    private ConfirmFresh(int userId, string sessionId, string stamp, ConfirmFor asked, string how, DateTime at, bool singleSubmit) =>
        (UserId, SessionId, Stamp, Asked, How, At, SingleSubmit) = (userId, sessionId, stamp, asked, how, at, singleSubmit);

    public int UserId { get; }

    public string SessionId { get; }

    public string Stamp { get; }

    /// <summary>What it was asked for: it counts for nothing else.</summary>
    public ConfirmFor Asked { get; }

    public string How { get; }

    public DateTime At { get; }

    /// <summary>Given in a frame without proven visibility: it counts for the one submit it was asked for, and isn't held for a retry.</summary>
    public bool SingleSubmit { get; }

    /// <summary>Used up by a change that succeeded, or by a single submit.</summary>
    public bool IsUsed => Volatile.Read(ref _state) == Used;

    /// <summary>A confirm <paramref name="user"/> just gave in <paramref name="session"/> for <paramref name="asked"/>, in <paramref name="frame"/>.</summary>
    public static ConfirmFresh For(User user, Session session, ConfirmFor asked, string how, DateTime now, ConfirmFrame frame)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(asked);
        ArgumentException.ThrowIfNullOrEmpty(how);
        return new(user.Id, session.Id, user.SecurityStamp, asked, how, now, frame == ConfirmFrame.FramedUnproven);
    }

    /// <summary>
    /// Whether it still belongs to <paramref name="user"/> in <paramref name="session"/>, for exactly <paramref name="asked"/>,
    /// and may be used in <paramref name="frame"/>; it doesn't use it up. In a frame without proven visibility only one
    /// given there counts.
    /// </summary>
    public bool HoldsFor(User user, Session session, ConfirmFor asked, DateTime now, ConfirmFrame frame)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(session);
        return !IsUsed && UserId == user.Id && session.UserId == user.Id && string.Equals(SessionId, session.Id, StringComparison.Ordinal) &&
               string.Equals(Stamp, user.SecurityStamp, StringComparison.Ordinal) && Asked == asked &&
               (frame != ConfirmFrame.FramedUnproven || SingleSubmit) && !ConfirmGate.HasPassed(JustNow, At, now);
    }

    /// <summary>Uses it up at once. False when a change holds it or it was used: two requests can't both use it.</summary>
    public bool TryUse() => Interlocked.CompareExchange(ref _state, Used, Free) == Free;

    internal bool TryHold() => Interlocked.CompareExchange(ref _state, Held, Free) == Free;

    internal void GiveBack() => Interlocked.CompareExchange(ref _state, Free, Held);

    // Only the change holding it calls this: a hold is used up by the change that took it, never by another.
    internal void UseHeld() => Interlocked.CompareExchange(ref _state, Used, Held);
}

/// <summary>What the gate says.</summary>
public enum ConfirmGateVerdict
{
    /// <summary>Go on without asking.</summary>
    Pass,

    /// <summary>Ask: show the dialog, or refuse the API call with what to send.</summary>
    Ask,

    /// <summary>The session or the account ended: nothing can confirm in it. Refuse; the person signs in again.</summary>
    SessionEnded,
}

/// <param name="Verdict">What to do.</param>
/// <param name="Covers">
/// For <see cref="ConfirmGateVerdict.Pass"/>, why: <see cref="ConfirmChoice.Never"/> (the group doesn't ask),
/// <see cref="ConfirmChoice.Follow"/> (the window stands) or <see cref="ConfirmChoice.EveryTime"/> (a fresh confirm).
/// </param>
public sealed record ConfirmGateResult(ConfirmGateVerdict Verdict, ConfirmChoice? Covers = null)
{
    public bool NeedsConfirm => Verdict != ConfirmGateVerdict.Pass;
}

/// <summary>
/// Whether a sensitive action needs a confirm now, for a group, a session and the clock (docs/suite/confirm-its-you.md).
/// It decides only; the app shows the dialog and checks the answer. Only people's signed-in sessions come here: API and
/// service tokens never confirm, their scopes decide. What counts is the app's <see cref="ConfirmTrust"/>, which fails
/// closed. A change that may be refused and retried, or that checks several groups, goes through a <see cref="ConfirmChange"/>.
/// </summary>
public static class ConfirmGate
{
    /// <summary>A confirm time a few minutes ahead is only the clock being set (HomePort's <c>ClockAhead</c>).</summary>
    public static readonly TimeSpan ClockSlack = TimeSpan.FromMinutes(5);

    /// <summary>How far ahead of the clock a provider's <c>auth_time</c> may be; further counts as no time (HomePort).</summary>
    public static readonly TimeSpan MaxAuthTimeSkew = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Whether <paramref name="asked"/> is an admin change, which the setting and its window govern. Everything else, the
    /// person's own account and any purpose the library doesn't know included, always confirms again.
    /// </summary>
    public static bool IsAdmin(ConfirmFor? asked) => string.Equals(asked?.Purpose, ConfirmFor.AdminPurpose, StringComparison.Ordinal);

    /// <summary>Whether <paramref name="interval"/> has passed since <paramref name="last"/>, or <paramref name="last"/> lies too far ahead to be right.</summary>
    public static bool HasPassed(TimeSpan interval, DateTime last, DateTime now) => now - last >= interval || last > now + ClockSlack;

    /// <summary>Whether <paramref name="session"/> is still open for <paramref name="user"/>: a window never outlives its session.</summary>
    public static bool IsLive(Session? session, User? user, DateTime now) =>
        session is { Revoked: false, ScreenLocked: false } && user is { Locked: false, Disabled: false } && session.UserId == user.Id && session.Expires > now;

    /// <summary>
    /// The gate for one admin action in <paramref name="group"/>, by the setting. <paramref name="fresh"/> is a confirm
    /// just given in the dialog for this group, used up at once when the gate relies on it.
    /// </summary>
    public static ConfirmGateResult Check(
        ConfirmSetting setting, ConfirmGroups groups, string group, Session? session, User? user, DateTime now, ConfirmFrame frame,
        ConfirmTrust trust, ConfirmFresh? fresh = null)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return CheckChoice(ConfirmFor.Admin(group), setting.ChoiceFor(groups, group), setting.Window(), session, user, now, frame, trust, fresh);
    }

    /// <summary>
    /// The gate for weakening the setting: it asks once at that moment, even while the setting is off or the group says
    /// Don't ask. Only a confirm asked for the setting itself (<see cref="ConfirmFor.Setting"/>) counts.
    /// </summary>
    public static ConfirmGateResult CheckWeakening(Session? session, User? user, DateTime now, ConfirmFrame frame, ConfirmTrust trust, ConfirmFresh? fresh = null) =>
        CheckChoice(ConfirmFor.Setting, ConfirmChoice.EveryTime, TimeSpan.Zero, session, user, now, frame, trust, fresh);

    /// <summary>
    /// The gate for a choice the app worked out itself: the strictest of several groups, or <see cref="ConfirmChoice.EveryTime"/>
    /// for the person's own account (<see cref="ConfirmFor.OwnAccount"/>), which always asks.
    /// </summary>
    public static ConfirmGateResult CheckChoice(
        ConfirmFor asked, ConfirmChoice choice, TimeSpan window, Session? session, User? user, DateTime now, ConfirmFrame frame,
        ConfirmTrust trust, ConfirmFresh? fresh = null)
    {
        ArgumentNullException.ThrowIfNull(asked);
        // Own-account changes always confirm again: neither the setting nor the window covers them.
        var result = Decide(IsAdmin(asked) ? choice : ConfirmChoice.EveryTime, window, session, user, now, frame, trust);
        return result.Verdict == ConfirmGateVerdict.Ask && fresh is not null && Counts(fresh, asked, session!, user!, now, frame, trust) && fresh.TryUse()
            ? new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime)
            : result;
    }

    internal static bool Counts(ConfirmFresh fresh, ConfirmFor asked, Session session, User user, DateTime now, ConfirmFrame frame, ConfirmTrust trust) =>
        fresh.HoldsFor(user, session, asked, now, frame) && trust.Counts(asked, fresh.How);

    // The setting and the window alone; a fresh confirm is the caller's.
    internal static ConfirmGateResult Decide(
        ConfirmChoice choice, TimeSpan window, Session? session, User? user, DateTime now, ConfirmFrame frame, ConfirmTrust trust)
    {
        ArgumentNullException.ThrowIfNull(trust);
        if (!Enum.IsDefined(choice))
        {
            throw new ArgumentOutOfRangeException(nameof(choice));
        }

        if (!Enum.IsDefined(frame))
        {
            throw new ArgumentOutOfRangeException(nameof(frame));
        }

        if (!IsLive(session, user, now))
        {
            return new(ConfirmGateVerdict.SessionEnded);
        }

        // Framed where the browser can't prove the frame visible: every submit asks anew, whatever the setting says. It's
        // a clickjacking protection, not a time limit, so neither Don't ask nor the window lets it through.
        var unproven = frame == ConfirmFrame.FramedUnproven;
        if (choice == ConfirmChoice.Never && !unproven)
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.Never);
        }

        if (choice == ConfirmChoice.Follow && !unproven && ConfirmWindow.Read(session!, user!) is { } state &&
            !HasPassed(window, state.At, now) && trust.Counts(state.How))
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.Follow);
        }

        return new(ConfirmGateVerdict.Ask);
    }
}

/// <summary>
/// One change, such as a page's save, that may check several groups and may be refused after the gate let it through
/// (HomePort's <c>Confirmation</c> with <c>SignInProof.GuardAsync</c> and <c>UsedUp</c>). The rules, as HomePort's:
/// <list type="bullet">
/// <item>A fresh confirm counts only for its own purpose, and for the group it was asked for or a later group once the
/// change checked that one: the page runs the same change again after the dialog, so a save of two groups asks once at most.</item>
/// <item>Once a fresh confirm let the change through, it covers the rest of the change. A pass by the window alone
/// doesn't cover a later Every time group.</item>
/// <item>The change holds the fresh confirm while it runs, so a second change at the same moment asks. <see cref="Complete"/>
/// uses the one it holds when the change succeeded, and a free one for its purpose and groups when anything asked; a
/// confirm for something else, one another change holds, or a change where every group said Don't ask leaves it.
/// Weakening the setting and the person's own account take only a confirm given for exactly that.
/// Disposing without <see cref="Complete"/> (the change was refused) gives it back for a retry within its 10 minutes,
/// except one given in a frame without proven visibility, which is used up by its one submit.</item>
/// </list>
/// </summary>
public sealed class ConfirmChange : IDisposable
{
    private readonly ConfirmSetting _setting;
    private readonly ConfirmGroups _groups;
    private readonly Session? _session;
    private readonly User? _user;
    private readonly DateTime _now;
    private readonly ConfirmFrame _frame;
    private readonly ConfirmTrust _trust;
    private readonly ConfirmFresh? _fresh;
    private readonly string _purpose;
    private readonly HashSet<string?> _checked = [];
    private readonly HashSet<ConfirmFor> _passedExactly = [];
    private bool _covered;
    private bool _asked;
    private bool _held;
    private bool _took;
    private bool _done;

    public ConfirmChange(
        ConfirmSetting setting, ConfirmGroups groups, Session? session, User? user, DateTime now, ConfirmFrame frame, ConfirmTrust trust,
        string purpose, ConfirmFresh? fresh = null)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(trust);
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        (_setting, _groups, _session, _user, _now, _frame, _trust, _fresh, _purpose) = (setting, groups, session, user, now, frame, trust, fresh, purpose);
    }

    /// <summary>The gate for the part of the change in <paramref name="group"/>.</summary>
    public ConfirmGateResult Check(string group)
    {
        // Looked up whatever the purpose, so an unknown group fails either way. Own-account changes always confirm again.
        var choice = _setting.ChoiceFor(_groups, group);
        return Check(group, ConfirmGate.IsAdmin(new ConfirmFor(_purpose, group)) ? choice : ConfirmChoice.EveryTime, _setting.Window());
    }

    /// <summary>
    /// The gate for weakening the setting within this change: it asks even while the setting is off, and only a confirm
    /// given for <see cref="ConfirmFor.Setting"/> passes it, whatever else this change was confirmed for.
    /// </summary>
    public ConfirmGateResult CheckWeakening() => CheckExactly(ConfirmFor.Setting);

    /// <summary>
    /// The gate for a change to the person's own account in this change: it always confirms again, and only a confirm
    /// given for the own account passes it, whatever else this change was confirmed for.
    /// </summary>
    public ConfirmGateResult CheckOwnAccount() =>
        CheckExactly(ConfirmGate.IsAdmin(new ConfirmFor(_purpose, null)) ? ConfirmFor.OwnAccount : new ConfirmFor(_purpose, null));

    /// <summary>
    /// The change succeeded. The confirm this change holds is used up, and so is a free one given for this change's
    /// purpose and one of its groups when it asked. A confirm for something else, or one another change holds, stays.
    /// </summary>
    public void Complete()
    {
        ObjectDisposedException.ThrowIf(_done, this);
        _done = true;
        if (_held)
        {
            _fresh!.UseHeld();
        }
        else if (_asked && _fresh is not null && Matches(_fresh))
        {
            _fresh.TryUse();
        }
    }

    /// <summary>Without <see cref="Complete"/>: the change was refused, so a fresh confirm it held is there for the retry.</summary>
    public void Dispose()
    {
        if (!_done && _held)
        {
            _fresh!.GiveBack();
        }

        _done = true;
    }

    private ConfirmGateResult Check(string? group, ConfirmChoice choice, TimeSpan window)
    {
        ObjectDisposedException.ThrowIf(_done, this);
        var result = ConfirmGate.Decide(choice, window, _session, _user, _now, _frame, _trust);
        _checked.Add(group);
        if (result.Verdict == ConfirmGateVerdict.SessionEnded)
        {
            return result;
        }

        if (result.Covers != ConfirmChoice.Never)
        {
            _asked = true;
        }

        if (result.Verdict == ConfirmGateVerdict.Pass)
        {
            return result;
        }

        if (_covered)
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime);
        }

        if (_fresh is not null && Matches(_fresh) && Take(_fresh))
        {
            _covered = true;
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime);
        }

        return result;
    }

    // A check only a confirm given for exactly this passes: what else the change was covered by doesn't count.
    private ConfirmGateResult CheckExactly(ConfirmFor asked)
    {
        ObjectDisposedException.ThrowIf(_done, this);
        var result = ConfirmGate.Decide(ConfirmChoice.EveryTime, TimeSpan.Zero, _session, _user, _now, _frame, _trust);
        if (result.Verdict == ConfirmGateVerdict.SessionEnded)
        {
            return result;
        }

        _asked = true;
        if (asked.Purpose == _purpose)
        {
            _checked.Add(asked.Group);
        }

        // Passed before in this change: a confirm used by a single framed submit is gone, but this change still has it.
        if (_passedExactly.Contains(asked))
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime);
        }

        if (_fresh is { } fresh && fresh.Asked == asked && ConfirmGate.Counts(fresh, asked, _session!, _user!, _now, _frame, _trust) && Take(fresh))
        {
            _passedExactly.Add(asked);
            // One way only: it covers the rest of this change's groups, but an admin confirm never an own-account change.
            if (!ConfirmGate.IsAdmin(asked) || ConfirmGate.IsAdmin(new ConfirmFor(_purpose, null)))
            {
                _covered = true;
            }

            return new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime);
        }

        return result;
    }

    private bool Matches(ConfirmFresh fresh) =>
        string.Equals(fresh.Asked.Purpose, _purpose, StringComparison.Ordinal) && _checked.Contains(fresh.Asked.Group) &&
        ConfirmGate.Counts(fresh, fresh.Asked, _session!, _user!, _now, _frame, _trust);

    // Takes the confirm for this change: held for a retry, or used at once for a single framed submit. Once is enough.
    private bool Take(ConfirmFresh fresh)
    {
        if (_held || _took)
        {
            return true;
        }

        if (fresh.SingleSubmit ? fresh.TryUse() : fresh.TryHold())
        {
            (_held, _took) = (!fresh.SingleSubmit, true);
            return true;
        }

        return false;
    }
}
