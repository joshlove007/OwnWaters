namespace OwnWaters.Identity.Confirm;

/// <summary>What an action takes to confirm (HomePort's <c>ConfirmNeed</c>).</summary>
public enum ConfirmNeed
{
    /// <summary>Any way that counts for the account.</summary>
    Any,

    /// <summary>A second step: not a password, and not a plain provider sign-in. The app passes it only while it requires one.</summary>
    SecondStep,

    /// <summary>
    /// Not a recovery code: one that was found would be worth ten new ones. <see cref="ConfirmFor.LinkSignIn"/> and
    /// <see cref="ConfirmFor.NewRecoveryCodes"/> never count one, whatever need the app passes.
    /// </summary>
    NoRecoveryCode,
}

/// <summary>
/// What a confirm is for: the purpose and the group, if any. Admin changes follow the setting and its window. The
/// person's own account (and any purpose the library doesn't know) always confirms again, as in HomePort: only a confirm
/// just given for that same purpose counts, never the window or an admin confirm. It works one way only: a fresh
/// own-account confirm starts the window admin changes use. The confirm just given is bound to its purpose and group.
/// </summary>
/// <param name="Purpose">
/// <see cref="AdminPurpose"/> for the app's sensitive admin changes, <see cref="OwnAccountPurpose"/> for the person's own
/// account, <see cref="LinkSignInPurpose"/> and <see cref="NewRecoveryCodesPurpose"/>, or the app's own. For linking a
/// sign-in and new recovery codes the library itself decides that a recovery code never counts
/// (<see cref="RecoveryCodeCounts"/>), whatever <see cref="ConfirmTrust"/> the app passes. A single-use confirm for one
/// purpose is never spent by another.
/// </param>
/// <param name="Group">The group of actions, or null for the setting itself and for the person's own account.</param>
public sealed record ConfirmFor(string Purpose, string? Group)
{
    public const string AdminPurpose = "admin";

    public const string OwnAccountPurpose = "own-account";

    /// <summary>Linking a sign-in provider to the person's own account: a recovery code never counts for it.</summary>
    public const string LinkSignInPurpose = "link-sign-in";

    /// <summary>Making new recovery codes for the person's own account: a recovery code never counts for it.</summary>
    public const string NewRecoveryCodesPurpose = "recovery-codes";

    /// <summary>A sensitive admin change in <paramref name="group"/>.</summary>
    public static ConfirmFor Admin(string group) => new(AdminPurpose, group);

    /// <summary>Weakening the Confirm it's you setting.</summary>
    public static ConfirmFor Setting { get; } = new(AdminPurpose, null);

    /// <summary>A change to the person's own account.</summary>
    public static ConfirmFor OwnAccount { get; } = new(OwnAccountPurpose, null);

    /// <summary>Linking a sign-in provider to the person's own account. It always confirms again, and never with a recovery code.</summary>
    public static ConfirmFor LinkSignIn { get; } = new(LinkSignInPurpose, null);

    /// <summary>Making new recovery codes. It always confirms again, and never with a recovery code.</summary>
    public static ConfirmFor NewRecoveryCodes { get; } = new(NewRecoveryCodesPurpose, null);

    /// <summary>
    /// Whether a recovery code can count for this purpose at all. False for <see cref="LinkSignInPurpose"/> and
    /// <see cref="NewRecoveryCodesPurpose"/>, whatever the group, the need or anything else the app passes.
    /// </summary>
    public bool RecoveryCodeCounts =>
        !string.Equals(Purpose, LinkSignInPurpose, StringComparison.Ordinal) && !string.Equals(Purpose, NewRecoveryCodesPurpose, StringComparison.Ordinal);
}

/// <summary>
/// Which recorded confirms count for this action and this session, from facts only the app knows (HomePort's
/// <c>SignInProof.CountsAsync</c> at 03d3d4bf). It fails closed: a provider counts only when the app lists it, and a way
/// the library doesn't know never counts.
/// </summary>
public sealed record ConfirmTrust
{
    /// <summary>What the action takes.</summary>
    public ConfirmNeed Need { get; init; }

    /// <summary>
    /// The providers whose second step counts in this session now: enabled, trusted for their second step, linked before
    /// the session began and not changed since (HomePort's <c>StepUp.SecondStepProvidersAsync</c>). An <c>in:</c> or
    /// <c>mfa:</c> confirm counts as a second step only for these.
    /// </summary>
    public IReadOnlyCollection<string> SecondStepProviders { get; init; } = [];

    /// <summary>
    /// The providers a plain fresh sign-in (<c>sso:</c>, or <c>mfa:</c> where the second step no longer counts) still counts
    /// for, where no second step is needed. HomePort: every provider, or only SHIP while it follows SHIP.
    /// </summary>
    public IReadOnlyCollection<string> SignInProviders { get; init; } = [];

    /// <summary>Whether the account's password counts at all (HomePort: not while it follows SHIP).</summary>
    public bool PasswordCounts { get; init; } = true;

    private bool Strong => Need == ConfirmNeed.SecondStep;

    /// <summary>Whether a confirm given with <paramref name="how"/> is enough.</summary>
    public bool Counts(string? how)
    {
        switch (how)
        {
            case ConfirmWindow.ByCode:
                return true;
            case null:
                return false;
            case ConfirmWindow.ByRecoveryCode:
                return Need != ConfirmNeed.NoRecoveryCode;
            case ConfirmWindow.ByPassword:
                return !Strong && PasswordCounts;
        }

        foreach (var kind in new[] { ConfirmWindow.AtSignIn, ConfirmWindow.WithSecondStep, ConfirmWindow.WithSignIn })
        {
            if (!how.StartsWith(kind, StringComparison.Ordinal))
            {
                continue;
            }

            if (kind != ConfirmWindow.WithSignIn && Any(SecondStepProviders, how, kind))
            {
                return true;
            }

            // At the sign-in, only a second step that still counts does; a fresh sign-in also counts as a plain one.
            return kind != ConfirmWindow.AtSignIn && !Strong && Any(SignInProviders, how, kind);
        }

        return false;
    }

    /// <summary>
    /// Whether a confirm given with <paramref name="how"/> is enough for <paramref name="asked"/>: <see cref="Counts(string?)"/>,
    /// and never a recovery code where the purpose refuses one (<see cref="ConfirmFor.RecoveryCodeCounts"/>). The library's
    /// gate and ways to confirm use this one.
    /// </summary>
    public bool Counts(ConfirmFor asked, string? how)
    {
        ArgumentNullException.ThrowIfNull(asked);
        return Counts(how) && (asked.RecoveryCodeCounts || !string.Equals(how, ConfirmWindow.ByRecoveryCode, StringComparison.Ordinal));
    }

    /// <summary>Whether a fresh sign-in at <paramref name="providerId"/>, with its second step or without, would count.</summary>
    public bool ProviderCounts(string providerId, bool secondStep) =>
        Counts(ConfirmWindow.ForProvider(secondStep ? ConfirmWindow.WithSecondStep : ConfirmWindow.WithSignIn, providerId));

    private static bool Any(IReadOnlyCollection<string> providers, string how, string kind) =>
        providers.Any(id => !string.IsNullOrWhiteSpace(id) && ConfirmWindow.IsProvider(how, kind, id));
}
