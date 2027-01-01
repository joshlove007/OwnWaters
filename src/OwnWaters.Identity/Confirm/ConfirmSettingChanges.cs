using System.Globalization;

namespace OwnWaters.Identity.Confirm;

/// <summary>What may happen to a change of <see cref="ConfirmSetting"/>.</summary>
public enum ConfirmSettingVerdict
{
    /// <summary>It asks the same as before: nothing to save or audit.</summary>
    Unchanged,

    /// <summary>It asks as much or more: save it and audit <see cref="ConfirmSettingChanges.UpdateAction"/>.</summary>
    Save,

    /// <summary>
    /// It asks less somewhere: the person confirms it's them first, at that moment, even while nothing else would ask (the
    /// gate's <see cref="ConfirmChoice.EveryTime"/>). Then save it and audit <see cref="ConfirmSettingChanges.WeakenAction"/>.
    /// </summary>
    ConfirmThenSave,

    /// <summary>Only a person in a signed-in session changes it; API and service tokens never do.</summary>
    Forbidden,

    /// <summary>The hours aren't a whole number from 1 to 24.</summary>
    Invalid,
}

/// <summary>What may happen to one change, and what to record.</summary>
/// <param name="Verdict">Whether it may be saved, and how.</param>
/// <param name="AuditAction">The audit action to record with who made it, or null when there's nothing to record.</param>
/// <param name="Problem">What to tell the caller when it's refused.</param>
public sealed record ConfirmSettingDecision(ConfirmSettingVerdict Verdict, string? AuditAction, string? Problem);

/// <summary>The result of an import or a backup restore (<see cref="ConfirmSettingChanges.Restore"/>).</summary>
/// <param name="Setting">What to save: the stronger of the current and the restored one, part by part.</param>
/// <param name="KeptStronger">Part of the restored setting asked less, so this install's stronger choice was kept: say so.</param>
public sealed record ConfirmSettingRestore(ConfirmSetting Setting, bool KeptStronger);

/// <summary>
/// The rules for changing <see cref="ConfirmSetting"/>, copied from HomePort's <c>StepUpAdmin</c> (HomePort #362): only
/// a person in a signed-in session, a weaker choice asks once and is audited, and an import never weakens it.
/// </summary>
public static class ConfirmSettingChanges
{
    /// <summary>HomePort's audit action for a change that asks as much or more.</summary>
    public const string UpdateAction = "stepup.update";

    /// <summary>HomePort's audit action for a change that asks less somewhere. HomePort raises a security alert on it.</summary>
    public const string WeakenAction = "stepup.weaken";

    /// <summary>
    /// Whether <paramref name="next"/> may replace <paramref name="current"/>. <paramref name="fromPersonSession"/> is true
    /// only for a person in a signed-in session in the app's own pages; false for every API or service token.
    /// </summary>
    public static ConfirmSettingDecision Decide(ConfirmGroups groups, ConfirmSetting current, ConfirmSetting next, bool fromPersonSession)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(next);
        if (!fromPersonSession)
        {
            return new(ConfirmSettingVerdict.Forbidden, null, "Only an Admin changes this, in the app's own pages.");
        }

        if (!ConfirmSetting.IsValidHours(next.Hours))
        {
            return new(ConfirmSettingVerdict.Invalid, null,
                string.Create(CultureInfo.InvariantCulture, $"Ask again after {ConfirmSetting.MinHours} to {ConfirmSetting.MaxHours} hours."));
        }

        if (current.Same(groups, next))
        {
            return new(ConfirmSettingVerdict.Unchanged, null, null);
        }

        return current.IsWeakenedBy(groups, next)
            ? new(ConfirmSettingVerdict.ConfirmThenSave, WeakenAction, null)
            : new(ConfirmSettingVerdict.Save, UpdateAction, null);
    }

    /// <summary>For an import or a backup restore: keeps the stronger of the two for the setting and for each group.</summary>
    public static ConfirmSettingRestore Restore(ConfirmGroups groups, ConfirmSetting current, ConfirmSetting restored)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(restored);
        var both = current.StrongerOf(groups, restored);
        return new(both, !both.Same(groups, restored));
    }

    /// <summary>The setting in words for the audit log: "Confirm it's you: every 8 hours; Users and groups: Every time".</summary>
    public static string Describe(ConfirmGroups groups, ConfirmSetting setting)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(setting);
        var others = groups.Where(group => setting.Chosen(groups, group.Key) != group.Default)
            .Select(group => $"; {group.Title}: {ConfirmWords.Choice(setting.Chosen(groups, group.Key))}");
        return $"Confirm it's you: {(setting.Ask ? HoursWords(setting) : "off")}{string.Concat(others)}";
    }

    /// <summary>"every hour" or "every 8 hours".</summary>
    public static string HoursWords(ConfirmSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return setting.Window().TotalHours is 1 ? "every hour" : string.Create(CultureInfo.InvariantCulture, $"every {setting.Window().TotalHours:0} hours");
    }
}

/// <summary>The words every app uses (docs/suite/confirm-its-you.md "Wording").</summary>
public static class ConfirmWords
{
    public const string SettingName = "Confirm it's you before sensitive changes";

    public const string Title = "Confirm it's you";

    public const string CodeText = "Enter the code from your authenticator app, or use your passkey.";

    public const string PasswordText = "Enter your password.";

    public const string ConfirmButton = "Confirm";

    public const string CancelButton = "Cancel";

    public const string Follow = "Follow the setting";

    public const string EveryTime = "Every time";

    public const string Never = "Don't ask";

    public static string Choice(ConfirmChoice choice) => choice switch
    {
        ConfirmChoice.EveryTime => EveryTime,
        ConfirmChoice.Follow => Follow,
        _ => Never,
    };
}
