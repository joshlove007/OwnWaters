using System.Text.Json;
using System.Text.Json.Serialization;

namespace OwnWaters.Identity.Confirm;

/// <summary>
/// When a group of actions asks, from weak to strong (docs/suite/confirm-its-you.md). The order is the strength: a larger
/// value asks more. Stored by name, as HomePort's settings already are.
/// </summary>
public enum ConfirmChoice
{
    /// <summary>"Don't ask": never asks for this group, even while the setting is on.</summary>
    Never,

    /// <summary>"Follow the setting": once in the setting's hours.</summary>
    Follow,

    /// <summary>"Every time": before each action in the group.</summary>
    EveryTime,
}

/// <summary>One named group of an app's sensitive actions, with the choice it starts at.</summary>
/// <param name="Key">The name it's stored under. Never rename one: its stored choice would be lost.</param>
/// <param name="Title">What Admins see, for example "Users and groups".</param>
/// <param name="Default">
/// <see cref="ConfirmChoice.Follow"/>, or <see cref="ConfirmChoice.EveryTime"/> for a group that always asked for a fresh
/// code before the standard.
/// </param>
public sealed record ConfirmGroup(string Key, string Title, ConfirmChoice Default);

/// <summary>Every group an app has. Each app lists its own; the keys are unique.</summary>
public sealed class ConfirmGroups : IReadOnlyList<ConfirmGroup>
{
    private readonly ConfirmGroup[] _groups;

    public ConfirmGroups(IEnumerable<ConfirmGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        _groups = [.. groups];
        if (_groups.Length == 0)
        {
            throw new ArgumentException("An app has at least one group of sensitive actions.", nameof(groups));
        }

        foreach (var group in _groups)
        {
            ArgumentNullException.ThrowIfNull(group, nameof(groups));
            // The standard starts a group at Follow the setting or Every time, never at Don't ask.
            if (string.IsNullOrWhiteSpace(group.Key) || string.IsNullOrWhiteSpace(group.Title) ||
                group.Default is not (ConfirmChoice.Follow or ConfirmChoice.EveryTime))
            {
                throw new ArgumentException($"The group \"{group.Key}\" needs a key, a title and a default of Follow the setting or Every time.", nameof(groups));
            }
        }

        if (_groups.Select(g => g.Key).Distinct(StringComparer.Ordinal).Count() != _groups.Length)
        {
            throw new ArgumentException("Two groups have the same key.", nameof(groups));
        }
    }

    public int Count => _groups.Length;

    public ConfirmGroup this[int index] => _groups[index];

    /// <summary>The group named <paramref name="key"/>. An unknown key is the app's mistake, so it throws.</summary>
    public ConfirmGroup Find(string key) =>
        _groups.FirstOrDefault(g => string.Equals(g.Key, key, StringComparison.Ordinal))
        ?? throw new ArgumentException($"There's no group \"{key}\".", nameof(key));

    public IEnumerator<ConfirmGroup> GetEnumerator() => ((IEnumerable<ConfirmGroup>)_groups).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _groups.GetEnumerator();
}

/// <summary>
/// "Confirm it's you before sensitive changes": the one install-wide setting of the suite standard
/// (docs/suite/confirm-its-you.md), copied from HomePort's <c>StepUpSettings</c> (HomePort #362). The app stores it
/// (HomePort in its settings section <c>stepup</c>, next to two fields of its own); <see cref="ConfirmSettingChanges"/>
/// decides whether a change may be saved. A new install and an upgrade both start at <see cref="Default"/>.
/// </summary>
public sealed class ConfirmSetting
{
    public const int DefaultHours = 8;

    public const int MinHours = 1;

    public const int MaxHours = 24;

    /// <summary>On or Off. Off: nothing asks after the sign-in, whatever the groups say.</summary>
    public bool Ask { get; set; } = true;

    /// <summary>How long one confirm lasts in its session: a whole number from <see cref="MinHours"/> to <see cref="MaxHours"/>.</summary>
    public int Hours { get; set; } = DefaultHours;

    /// <summary>The groups whose choice isn't their default, by <see cref="ConfirmGroup.Key"/> and <see cref="ConfirmChoice"/> name.</summary>
    public Dictionary<string, string> Groups { get; set; } = [];

    /// <summary>
    /// The fields of the stored section the library doesn't know, such as HomePort's <c>Required</c> and <c>AcceptSso</c>:
    /// kept as they are when the section is read and written again, so saving this class never drops an app's own field
    /// (and a dropped <c>AcceptSso</c> would come back on). The library never reads the section itself: the app's
    /// serializer must match names case-insensitively (ASP.NET Core's web defaults and configuration binding do), or a
    /// known field stored as <c>hours</c> lands here and the default is read instead.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    /// <summary>On, every 8 hours, with every group at its default: new installs and upgrades alike.</summary>
    public static ConfirmSetting Default() => new();

    public static bool IsValidHours(int hours) => hours is >= MinHours and <= MaxHours;

    /// <summary>The window, with <see cref="Hours"/> held to 1 to 24 hours whatever was stored.</summary>
    public TimeSpan Window() => TimeSpan.FromHours(Math.Clamp(Hours, MinHours, MaxHours));

    /// <summary>What was chosen for <paramref name="key"/>, also while <see cref="Ask"/> is off. Anything stored that isn't a choice counts as the default.</summary>
    public ConfirmChoice Chosen(ConfirmGroups groups, string key)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var group = groups.Find(key);
        return Parse(Groups?.GetValueOrDefault(group.Key)) ?? group.Default;
    }

    /// <summary>
    /// Only an exact, case-sensitive choice name counts. <see cref="Enum.TryParse{TEnum}(string, out TEnum)"/> also takes
    /// numbers and comma lists, so "0" or "Never, Never" could turn off a group that asks every time.
    /// </summary>
    private static ConfirmChoice? Parse(string? name)
    {
        foreach (var choice in Enum.GetValues<ConfirmChoice>())
        {
            if (string.Equals(name, choice.ToString(), StringComparison.Ordinal))
            {
                return choice;
            }
        }

        return null;
    }

    public void Choose(ConfirmGroups groups, string key, ConfirmChoice choice)
    {
        ArgumentNullException.ThrowIfNull(groups);
        if (!Enum.IsDefined(choice))
        {
            throw new ArgumentOutOfRangeException(nameof(choice));
        }

        var group = groups.Find(key);
        Groups ??= [];
        if (choice == group.Default)
        {
            Groups.Remove(group.Key);
        }
        else
        {
            Groups[group.Key] = choice.ToString();
        }
    }

    /// <summary>What applies to <paramref name="key"/> now: <see cref="ConfirmChoice.Never"/> while the setting is off.</summary>
    public ConfirmChoice ChoiceFor(ConfirmGroups groups, string key)
    {
        // Looked up also while off, so an unknown key fails either way.
        var chosen = Chosen(groups, key);
        return Ask ? chosen : ConfirmChoice.Never;
    }

    /// <summary>The group that asks most among <paramref name="keys"/>, for an action that belongs to several.</summary>
    public string Strictest(ConfirmGroups groups, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var list = keys.ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("Name at least one group.", nameof(keys));
        }

        return list.MaxBy(key => ChoiceFor(groups, key))!;
    }

    /// <summary>
    /// Whether saving <paramref name="next"/> over this asks less anywhere. Strong to weak: On with a smaller N, then a larger
    /// N, then Off; for a group Every time, then Follow the setting, then Don't ask.
    /// </summary>
    public bool IsWeakenedBy(ConfirmGroups groups, ConfirmSetting next)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(next);
        return (Ask && (!next.Ask || next.Window() > Window())) || groups.Any(group => next.Chosen(groups, group.Key) < Chosen(groups, group.Key));
    }

    /// <summary>
    /// The stronger of each part, for an import or a backup restore: it never asks less than this install does now.
    /// <see cref="Extra"/> keeps the fields the library doesn't know from both: every field of this install, and every
    /// field of <paramref name="other"/> this install doesn't have. A field both have keeps this install's value; the app
    /// decides the stronger of its own fields.
    /// </summary>
    public ConfirmSetting StrongerOf(ConfirmGroups groups, ConfirmSetting other)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(other);
        var both = new ConfirmSetting
        {
            Ask = Ask || other.Ask,
            Hours = (int)(Ask == other.Ask ? TimeSpan.FromHours(Math.Min(Window().TotalHours, other.Window().TotalHours)) : (Ask ? this : other).Window()).TotalHours,
            Extra = MergeExtra(Extra, other.Extra),
        };
        foreach (var group in groups)
        {
            both.Choose(groups, group.Key, (ConfirmChoice)Math.Max((int)Chosen(groups, group.Key), (int)other.Chosen(groups, group.Key)));
        }

        return both;
    }

    // The names of this class's own fields, compared without case, as the app's serializer reads them.
    private static readonly HashSet<string> OwnFields = new(
        typeof(ConfirmSetting).GetProperties().Where(p => p.Name != nameof(Extra)).Select(p => p.Name),
        StringComparer.OrdinalIgnoreCase);

    // Both inputs' unknown fields; on a key both have, the first's value stays. Keys are compared without case, as the
    // app's serializer reads them, so a second key that differs only in case, or that names one of this class's own
    // fields, is left out and can't override the first's value when read. Null when neither has any.
    private static Dictionary<string, JsonElement>? MergeExtra(Dictionary<string, JsonElement>? first, Dictionary<string, JsonElement>? second)
    {
        if (first is null && second is null)
        {
            return null;
        }

        var merged = new Dictionary<string, JsonElement>(first ?? [], StringComparer.Ordinal);
        var seen = new HashSet<string>(merged.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in second ?? [])
        {
            if (!OwnFields.Contains(key) && seen.Add(key))
            {
                merged.Add(key, value);
            }
        }

        return merged;
    }

    public ConfirmSetting Copy() => new()
    {
        Ask = Ask, Hours = (int)Window().TotalHours, Groups = new(Groups ?? [], StringComparer.Ordinal),
        Extra = Extra is null ? null : new(Extra, StringComparer.Ordinal),
    };

    /// <summary>Whether both ask the same everywhere.</summary>
    public bool Same(ConfirmGroups groups, ConfirmSetting other)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(other);
        return Ask == other.Ask && Window() == other.Window() && groups.All(group => Chosen(groups, group.Key) == other.Chosen(groups, group.Key));
    }
}
