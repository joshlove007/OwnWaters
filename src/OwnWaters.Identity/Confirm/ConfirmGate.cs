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

    /// <summary>The value to store in <see cref="Session.ConfirmedProvider"/> for <paramref name="how"/>.</summary>
    public static string Stamp(string how, User user)
    {
        ArgumentException.ThrowIfNullOrEmpty(how);
        ArgumentNullException.ThrowIfNull(user);
        return how + "#" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{user.SecurityStamp}|{user.GroupId}")))[..16];
    }

    /// <summary>The confirm <paramref name="session"/> carries for <paramref name="user"/>, or null when it has none or it no longer holds for the account.</summary>
    public static ConfirmWindowState? Read(Session session, User user)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(user);
        return session is { ConfirmedProvider: { } value, ConfirmedAt: { } at } && session.UserId == user.Id &&
               value.Split('#')[0] is { Length: > 0 } how && string.Equals(value, Stamp(how, user), StringComparison.Ordinal)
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

        if (session is { SecondFactor: ByProvider, AuthTime: { } authTime } && ProviderOf(session.Method) is { } provider &&
            SaysSecondFactor(session.Amr?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [], session.Acr, mfaAcr))
        {
            Record(session, user, AtSignIn + provider, now, authTime);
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
/// A confirm given just now in the dialog, for the one action it was asked for (HomePort's remembered sign-in proof). It
/// counts once, within <see cref="JustNow"/>, under the account's security stamp; the app keeps it with the session.
/// </summary>
public sealed class ConfirmFresh(string stamp, string how, DateTime at)
{
    public static readonly TimeSpan JustNow = TimeSpan.FromMinutes(10);

    private int _used;

    public string Stamp { get; } = stamp;

    public string How { get; } = how;

    public DateTime At { get; } = at;

    public static ConfirmFresh For(User user, string how, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new(user.SecurityStamp, how, now);
    }

    /// <summary>Whether it still counts for <paramref name="user"/>; it doesn't use it up.</summary>
    public bool HoldsFor(User user, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Volatile.Read(ref _used) == 0 && string.Equals(Stamp, user.SecurityStamp, StringComparison.Ordinal) && !ConfirmGate.HasPassed(JustNow, At, now);
    }

    /// <summary>Uses it up. False when another request already did: two at the same moment can't both use it.</summary>
    public bool TryUse() => Interlocked.Exchange(ref _used, 1) == 0;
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
/// <see cref="ConfirmChoice.Follow"/> (the window stands) or <see cref="ConfirmChoice.EveryTime"/> (a fresh confirm, now used up).
/// </param>
public sealed record ConfirmGateResult(ConfirmGateVerdict Verdict, ConfirmChoice? Covers = null)
{
    public bool NeedsConfirm => Verdict != ConfirmGateVerdict.Pass;
}

/// <summary>
/// Whether a sensitive action needs a confirm now, for a group, a session and the clock (docs/suite/confirm-its-you.md).
/// It decides only; the app shows the dialog and checks the answer. Only people's
/// signed-in sessions come here: API and service tokens never confirm, their scopes decide.
/// </summary>
public static class ConfirmGate
{
    /// <summary>A confirm time a few minutes ahead is only the clock being set (HomePort's <c>ClockAhead</c>).</summary>
    public static readonly TimeSpan ClockSlack = TimeSpan.FromMinutes(5);

    /// <summary>Whether <paramref name="interval"/> has passed since <paramref name="last"/>, or <paramref name="last"/> lies too far ahead to be right.</summary>
    public static bool HasPassed(TimeSpan interval, DateTime last, DateTime now) => now - last >= interval || last > now + ClockSlack;

    /// <summary>Whether <paramref name="session"/> is still open for <paramref name="user"/>: a window never outlives its session.</summary>
    public static bool IsLive(Session? session, User? user, DateTime now) =>
        session is { Revoked: false, ScreenLocked: false } && user is { Locked: false, Disabled: false } && session.UserId == user.Id && session.Expires > now;

    /// <summary>
    /// The gate for an action in <paramref name="group"/>, by the setting. <paramref name="counts"/> is the app's own say on
    /// whether a recorded confirm is enough for this action (every one is, if null). <paramref name="fresh"/> is a confirm
    /// just given in the dialog for this action, used up when the gate relies on it.
    /// </summary>
    public static ConfirmGateResult Check(
        ConfirmSetting setting, ConfirmGroups groups, string group, Session? session, User? user, DateTime now, ConfirmFrame frame,
        Func<ConfirmWindowState, bool>? counts = null, ConfirmFresh? fresh = null)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return CheckChoice(setting.ChoiceFor(groups, group), setting.Window(), session, user, now, frame, counts, fresh);
    }

    /// <summary>
    /// The gate for weakening the setting: it asks once at that moment, even while the setting is off or the group says
    /// Don't ask.
    /// </summary>
    public static ConfirmGateResult CheckWeakening(Session? session, User? user, DateTime now, ConfirmFrame frame, ConfirmFresh? fresh = null) =>
        CheckChoice(ConfirmChoice.EveryTime, TimeSpan.Zero, session, user, now, frame, null, fresh);

    /// <summary>The gate for a choice the app worked out itself (<see cref="ConfirmSetting.ChoiceFor"/>, or the strictest of several).</summary>
    public static ConfirmGateResult CheckChoice(
        ConfirmChoice choice, TimeSpan window, Session? session, User? user, DateTime now, ConfirmFrame frame,
        Func<ConfirmWindowState, bool>? counts = null, ConfirmFresh? fresh = null)
    {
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
            !HasPassed(window, state.At, now) && (counts?.Invoke(state) ?? true))
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.Follow);
        }

        if (fresh is not null && fresh.HoldsFor(user!, now) &&
            (counts?.Invoke(new ConfirmWindowState(fresh.How, fresh.At)) ?? true) && fresh.TryUse())
        {
            return new(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime);
        }

        return new(ConfirmGateVerdict.Ask);
    }
}
