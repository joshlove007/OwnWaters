namespace OwnWaters.Identity.Confirm;

/// <summary>A way to confirm it's you, in the order the dialog offers them (docs/suite/confirm-its-you.md "When it asks").</summary>
public enum ConfirmMethodKind
{
    /// <summary>The app's own second factor: an authenticator code or a passkey. Always first.</summary>
    OwnFactor,

    /// <summary>A recovery code, for people with no other factor at hand.</summary>
    RecoveryCode,

    /// <summary>The account's current password: only for a local account with no second factor.</summary>
    Password,

    /// <summary>
    /// A fresh sign-in at a provider (the SHIP window, or Entra and others with <c>prompt=login</c> or <c>max_age=0</c>).
    /// The app runs the flow; <see cref="ConfirmMethods.CompleteProviderAsync"/> records it.
    /// </summary>
    Provider,
}

/// <summary>What checking an answer found.</summary>
public enum ConfirmAnswerResult
{
    Ok,

    Wrong,

    /// <summary>The right code, but it was used already: wait for the next one.</summary>
    Used,

    /// <summary>Too many wrong tries, or it can't be checked right now.</summary>
    Wait,

    /// <summary>That way isn't on offer for this person now.</summary>
    Unavailable,
}

/// <summary>The person confirming, in their session, where the submit comes from and when, and what for.</summary>
/// <param name="User">The signed-in account.</param>
/// <param name="Session">Its session.</param>
/// <param name="Frame">Where the submit comes from.</param>
/// <param name="Now">The clock.</param>
/// <param name="Asked">What the confirm is for: the fresh confirm counts for this only.</param>
/// <param name="Trust">What counts for this action: only ways that count are offered, and only those pass.</param>
public sealed record ConfirmContext(User User, Session Session, ConfirmFrame Frame, DateTime Now, ConfirmFor Asked, ConfirmTrust Trust);

/// <param name="Result">What the check found.</param>
/// <param name="How">For <see cref="ConfirmAnswerResult.Ok"/>: how it was confirmed (<see cref="ConfirmWindow.ByCode"/> and the rest).</param>
/// <param name="Fresh">For <see cref="ConfirmAnswerResult.Ok"/>: the confirm for the action it was asked for, to pass to the gate.</param>
public sealed record ConfirmAnswer(ConfirmAnswerResult Result, string? How = null, ConfirmFresh? Fresh = null);

/// <summary>
/// One way to confirm, which the app provides: its own second factor, the local password, its provider sign-in. The
/// library provides <see cref="RecoveryCodeMethod"/>. A method limits wrong tries itself.
/// </summary>
public interface IConfirmMethod
{
    ConfirmMethodKind Kind { get; }

    /// <summary>Whether this way can confirm for <paramref name="context"/>'s person now: they have the factor, the password, the linked provider.</summary>
    Task<bool> IsAvailableAsync(ConfirmContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Checks what the person typed, and uses a one-time code up. <see cref="ConfirmAnswer.How"/> says how it was confirmed.
    /// A <see cref="ConfirmMethodKind.Provider"/> method isn't asked: its flow completes through <see cref="ConfirmMethods.CompleteProviderAsync"/>.
    /// </summary>
    Task<ConfirmAnswer> CheckAsync(ConfirmContext context, string answer, CancellationToken cancellationToken);
}

/// <summary>What the dialog offers, or what to do when it has nothing.</summary>
/// <param name="Ways">The ways on offer, in order: the app's own factor first.</param>
/// <param name="RecentSignInCounts">
/// Nothing else can confirm, at the top level, and the session was signed in within the last 10 minutes: that counts
/// (the person can always sign out and in again).
/// </param>
/// <param name="OpenAtTopLevel">Framed, and nothing can confirm here: refuse the submit and offer to open the app at the top level.</param>
/// <param name="ProviderNeedsSecondStep">
/// A provider sign-in counts only with a second step the app trusts: the person has their own factor, or the action needs one.
/// </param>
public sealed record ConfirmOffer(IReadOnlyList<ConfirmMethodKind> Ways, bool RecentSignInCounts, bool OpenAtTopLevel, bool ProviderNeedsSecondStep = false)
{
    /// <summary>Nothing confirms: the action is refused, never skipped. The person signs out and in again, then tries within 10 minutes.</summary>
    public bool Refused => Ways.Count == 0 && !RecentSignInCounts && !OpenAtTopLevel;
}

/// <summary>
/// Picks and checks the ways to confirm (docs/suite/confirm-its-you.md "When it asks"; HomePort's <c>SignInProof</c>
/// at 03d3d4bf): the app's own second factor first, then recovery codes, then the local password for a local account with
/// no factor, then a provider sign-in. With none of them, a sign-in in the last 10 minutes counts at the top level only.
/// </summary>
public static class ConfirmMethods
{
    /// <summary>How recent a sign-in counts when there's nothing else to confirm with.</summary>
    public static readonly TimeSpan RecentSignIn = TimeSpan.FromMinutes(10);

    private static readonly ConfirmMethodKind[] Order =
        [ConfirmMethodKind.OwnFactor, ConfirmMethodKind.RecoveryCode, ConfirmMethodKind.Password, ConfirmMethodKind.Provider];

    /// <summary>What the dialog offers <paramref name="context"/>'s person. Each kind counts once: the first method of a kind is the one asked.</summary>
    public static async Task<ConfirmOffer> OfferAsync(IEnumerable<IConfirmMethod> methods, ConfirmContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(methods);
        ArgumentNullException.ThrowIfNull(context);
        var available = new HashSet<ConfirmMethodKind>();
        foreach (var method in Distinct(methods))
        {
            if (await method.IsAvailableAsync(context, cancellationToken))
            {
                available.Add(method.Kind);
            }
        }

        var trust = context.Trust ?? throw new ArgumentException("The context needs the action's trust.", nameof(context));
        var asked = context.Asked ?? throw new ArgumentException("The context needs what the confirm is for.", nameof(context));
        var ownFactor = available.Contains(ConfirmMethodKind.OwnFactor);
        var strong = trust.Need == ConfirmNeed.SecondStep;

        // Only ways that will count are offered, so the dialog can't loop and a weak way can't pass. An account with its
        // own second factor confirms with it: its password alone doesn't do then, and a provider only with a second step
        // the app trusts (HomePort's rule).
        var providerNeedsSecondStep = ownFactor || strong;
        if (ownFactor || strong || !trust.PasswordCounts)
        {
            available.Remove(ConfirmMethodKind.Password);
        }

        // Linking a sign-in and new recovery codes never take a recovery code, whatever need the app passed.
        if (trust.Need == ConfirmNeed.NoRecoveryCode || !asked.RecoveryCodeCounts)
        {
            available.Remove(ConfirmMethodKind.RecoveryCode);
        }

        if (providerNeedsSecondStep ? trust.SecondStepProviders.Count == 0 : trust.SecondStepProviders.Count == 0 && trust.SignInProviders.Count == 0)
        {
            available.Remove(ConfirmMethodKind.Provider);
        }

        var ways = Order.Where(available.Contains).ToList();
        if (ways.Count > 0)
        {
            return new ConfirmOffer(ways, false, false, providerNeedsSecondStep);
        }

        // With nothing to confirm with, a sign-in just now counts, at the top level only (framed, the person may do nothing
        // new), and never where a second step is needed.
        if (context.Frame != ConfirmFrame.TopLevel)
        {
            return new ConfirmOffer([], false, OpenAtTopLevel: true, providerNeedsSecondStep);
        }

        return new ConfirmOffer([], !strong && SignedInRecently(context), false, providerNeedsSecondStep);
    }

    /// <summary>
    /// Checks <paramref name="answer"/> with the way the person chose, when it's on offer. On success the window starts
    /// on the session (the app saves it) and the answer carries the fresh confirm for the gate.
    /// </summary>
    public static async Task<ConfirmAnswer> AnswerAsync(
        IEnumerable<IConfirmMethod> methods, ConfirmOffer offer, ConfirmMethodKind kind, ConfirmContext context, string? answer, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(methods);
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(context);
        if (kind == ConfirmMethodKind.Provider || !offer.Ways.Contains(kind) || string.IsNullOrWhiteSpace(answer) ||
            !ConfirmGate.IsLive(context.Session, context.User, context.Now) ||
            Distinct(methods).FirstOrDefault(m => m.Kind == kind) is not { } method)
        {
            return new ConfirmAnswer(ConfirmAnswerResult.Unavailable);
        }

        // Offered again now: what changed since the offer (a factor set up, say) mustn't let a weaker way through.
        if (!(await OfferAsync(methods, context, cancellationToken)).Ways.Contains(kind))
        {
            return new ConfirmAnswer(ConfirmAnswerResult.Unavailable);
        }

        var checkedAnswer = await method.CheckAsync(context, answer, cancellationToken);
        if (checkedAnswer.Result != ConfirmAnswerResult.Ok)
        {
            return new ConfirmAnswer(checkedAnswer.Result);
        }

        var how = checkedAnswer.How ?? kind switch
        {
            ConfirmMethodKind.OwnFactor => ConfirmWindow.ByCode,
            ConfirmMethodKind.RecoveryCode => ConfirmWindow.ByRecoveryCode,
            _ => ConfirmWindow.ByPassword,
        };

        // A way that doesn't count for this action never passes, whatever the method said.
        return context.Trust.Counts(context.Asked, how) ? Confirmed(context, how, context.Now) : new ConfirmAnswer(ConfirmAnswerResult.Unavailable);
    }

    /// <summary>
    /// A fresh provider sign-in for this confirm came back (<see cref="ProviderConfirm.Accepts"/> said yes): the window
    /// starts at its <c>auth_time</c> on the session (the app saves it). The offer is worked out again now, not taken from
    /// when the window opened: someone who set up their own factor meanwhile isn't let in by a plain sign-in. It counts
    /// only when a provider is on offer now and the sign-in counts for the action: where the person has their own factor
    /// or the action needs a second step, only with a second step of a provider the app trusts for it.
    /// </summary>
    public static async Task<ConfirmAnswer> CompleteProviderAsync(
        IEnumerable<IConfirmMethod> methods, ConfirmContext context, string providerId, bool secondStep, DateTime authTime, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(methods);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        var offer = await OfferAsync(methods, context, cancellationToken);
        var how = ConfirmWindow.ForProvider(secondStep ? ConfirmWindow.WithSecondStep : ConfirmWindow.WithSignIn, providerId);
        var secondStepCounts = secondStep && context.Trust.SecondStepProviders.Any(id => ConfirmWindow.IsProvider(how, ConfirmWindow.WithSecondStep, id));
        return offer.Ways.Contains(ConfirmMethodKind.Provider) && (!offer.ProviderNeedsSecondStep || secondStepCounts) &&
               ConfirmGate.IsLive(context.Session, context.User, context.Now) && context.Trust.Counts(context.Asked, how) &&
               authTime <= context.Now + ConfirmGate.MaxAuthTimeSkew
            ? Confirmed(context, how, authTime)
            : new ConfirmAnswer(ConfirmAnswerResult.Unavailable);
    }

    private static ConfirmAnswer Confirmed(ConfirmContext context, string how, DateTime at)
    {
        ConfirmWindow.Record(context.Session, context.User, how, context.Now, at);
        return new ConfirmAnswer(ConfirmAnswerResult.Ok, how, ConfirmFresh.For(context.User, context.Session, context.Asked, how, context.Now, context.Frame));
    }

    private static bool SignedInRecently(ConfirmContext context) =>
        ConfirmGate.IsLive(context.Session, context.User, context.Now) &&
        context.Session.Created > context.Now - RecentSignIn && context.Session.Created <= context.Now + ConfirmGate.ClockSlack;

    private static IEnumerable<IConfirmMethod> Distinct(IEnumerable<IConfirmMethod> methods) =>
        methods.Where(m => m is not null && Enum.IsDefined(m.Kind)).DistinctBy(m => m.Kind);
}

/// <summary>The checks on a fresh provider sign-in for a confirm (docs/suite/confirm-its-you.md "The SHIP window").</summary>
public static class ProviderConfirm
{
    /// <summary>
    /// Whether the code the app's server redeemed completes this confirm: <paramref name="sub"/> is the signed-in account's
    /// own identity at that provider, and <paramref name="authTime"/> is later than <paramref name="confirmStarted"/>. A
    /// remembered provider session without a new sign-in has an older <c>auth_time</c> and doesn't count. One more than
    /// <paramref name="maxSkew"/> ahead of <paramref name="now"/> counts as no time, as in HomePort:
    /// <see cref="ConfirmGate.MaxAuthTimeSkew"/> (60 seconds) when the app sets none, and never more. The app also checks
    /// its own <c>state</c>, <c>nonce</c> and PKCE, which belong to this one confirm.
    /// </summary>
    public static bool Accepts(string expectedSub, string? sub, DateTime? authTime, DateTime confirmStarted, DateTime now, TimeSpan? maxSkew = null)
    {
        var skew = maxSkew is { } set && set >= TimeSpan.Zero && set < ConfirmGate.MaxAuthTimeSkew ? set : ConfirmGate.MaxAuthTimeSkew;
        return !string.IsNullOrEmpty(expectedSub) && string.Equals(expectedSub, sub, StringComparison.Ordinal) &&
               authTime is { } at && at > confirmStarted && at <= now + skew;
    }
}

/// <summary>Recovery codes as a way to confirm, with the account's stored codes.</summary>
public sealed class RecoveryCodeMethod(IIdentityDb db) : IConfirmMethod
{
    public ConfirmMethodKind Kind => ConfirmMethodKind.RecoveryCode;

    public Task<bool> IsAvailableAsync(ConfirmContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(RecoveryCodes.Left(context.User.TotpRecoveryCodes) > 0);
    }

    public async Task<ConfirmAnswer> CheckAsync(ConfirmContext context, string answer, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return RecoveryCodes.LooksLike(answer) && await RecoveryCodes.ConsumeAsync(db, context.User, answer, context.User.SecurityStamp, cancellationToken)
            ? new ConfirmAnswer(ConfirmAnswerResult.Ok, ConfirmWindow.ByRecoveryCode)
            : new ConfirmAnswer(ConfirmAnswerResult.Wrong);
    }
}
