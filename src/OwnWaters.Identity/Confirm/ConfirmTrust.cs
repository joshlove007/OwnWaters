namespace OwnWaters.Identity.Confirm;

/// <summary>What an action takes to confirm (HomePort's <c>ConfirmNeed</c>).</summary>
public enum ConfirmNeed
{
    /// <summary>Any way that counts for the account.</summary>
    Any,

    /// <summary>A second step: not a password, and not a plain provider sign-in. The app passes it only while it requires one.</summary>
    SecondStep,

    /// <summary>Not a recovery code: one that was found would be worth ten new ones.</summary>
    NoRecoveryCode,

    /// <summary>
    /// The app's own second factor only (HomePort's <c>ForOwn</c> need): for new recovery codes and linking a sign-in, which
    /// prove the account is the person's. No recovery code, password or provider sign-in counts.
    /// </summary>
    OwnFactor,
}

/// <summary>
/// What a single-use confirm was asked for: the purpose and the group, if any. It binds only the confirm just given (held
/// for a retry, for Every time, or for one framed submit without proven visibility). The window doesn't look at it: within
/// the window a confirm counts for any action whose need its way meets, as in HomePort (<see cref="ConfirmTrust"/>).
/// </summary>
/// <param name="Purpose">
/// <see cref="AdminPurpose"/> for the app's sensitive admin changes, <see cref="OwnAccountPurpose"/> for the person's own
/// account (two-factor setup, new recovery codes, linking a sign-in), or the app's own. A single-use confirm for one
/// purpose is never spent by another.
/// </param>
/// <param name="Group">The group of actions, or null for the setting itself and for the person's own account.</param>
public sealed record ConfirmFor(string Purpose, string? Group)
{
    public const string AdminPurpose = "admin";

    public const string OwnAccountPurpose = "own-account";

    /// <summary>A sensitive admin change in <paramref name="group"/>.</summary>
    public static ConfirmFor Admin(string group) => new(AdminPurpose, group);

    /// <summary>Weakening the Confirm it's you setting.</summary>
    public static ConfirmFor Setting { get; } = new(AdminPurpose, null);

    /// <summary>A change to the person's own account.</summary>
    public static ConfirmFor OwnAccount { get; } = new(OwnAccountPurpose, null);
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
            case var _ when Need == ConfirmNeed.OwnFactor:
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

    /// <summary>Whether a fresh sign-in at <paramref name="providerId"/>, with its second step or without, would count.</summary>
    public bool ProviderCounts(string providerId, bool secondStep) =>
        Counts(ConfirmWindow.ForProvider(secondStep ? ConfirmWindow.WithSecondStep : ConfirmWindow.WithSignIn, providerId));

    private static bool Any(IReadOnlyCollection<string> providers, string how, string kind) =>
        providers.Any(id => !string.IsNullOrWhiteSpace(id) && ConfirmWindow.IsProvider(how, kind, id));
}
