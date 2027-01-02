using OwnWaters.Identity.Confirm;

namespace OwnWaters.Identity.Tests;

/// <summary>The setting, the group choices and the rules for changing them (docs/suite/confirm-its-you.md "The setting").</summary>
public sealed class ConfirmSettingTests
{
    internal static readonly ConfirmGroups Groups = new(
    [
        new("People", "Users and groups", ConfirmChoice.Follow),
        new("SignIn", "Sign-in settings", ConfirmChoice.Follow),
        new("StrongTokens", "API tokens that may do a lot", ConfirmChoice.EveryTime),
    ]);

    [Fact]
    public void NewInstallsAndUpgradesStartOnEvery8HoursWithGroupDefaults()
    {
        var setting = ConfirmSetting.Default();
        Assert.True(setting.Ask);
        Assert.Equal(8, setting.Hours);
        Assert.Equal(TimeSpan.FromHours(8), setting.Window());
        Assert.Equal(ConfirmChoice.Follow, setting.ChoiceFor(Groups, "People"));
        Assert.Equal(ConfirmChoice.EveryTime, setting.ChoiceFor(Groups, "StrongTokens"));
        Assert.Empty(setting.Groups);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(24, true)]
    [InlineData(25, false)]
    [InlineData(-3, false)]
    public void HoursAreAWholeNumberFrom1To24(int hours, bool valid)
    {
        Assert.Equal(valid, ConfirmSetting.IsValidHours(hours));
        var decision = ConfirmSettingChanges.Decide(Groups, ConfirmSetting.Default(), new ConfirmSetting { Hours = hours }, fromPersonSession: true);
        Assert.Equal(valid, decision.Verdict != ConfirmSettingVerdict.Invalid);
    }

    [Fact]
    public void AStoredWindowOutsideTheRangeIsHeldToIt()
    {
        Assert.Equal(TimeSpan.FromHours(24), new ConfirmSetting { Hours = 500 }.Window());
        Assert.Equal(TimeSpan.FromHours(1), new ConfirmSetting { Hours = 0 }.Window());
    }

    [Fact]
    public void OffMeansNoGroupAsksEvenEveryTime()
    {
        var setting = new ConfirmSetting { Ask = false };
        Assert.All(Groups, group => Assert.Equal(ConfirmChoice.Never, setting.ChoiceFor(Groups, group.Key)));
        // What was chosen stays, for when it's turned on again.
        Assert.Equal(ConfirmChoice.EveryTime, setting.Chosen(Groups, "StrongTokens"));
    }

    [Fact]
    public void ChoosingTheDefaultStoresNothing()
    {
        var setting = ConfirmSetting.Default();
        setting.Choose(Groups, "People", ConfirmChoice.Never);
        Assert.Equal("Never", setting.Groups["People"]);
        setting.Choose(Groups, "People", ConfirmChoice.Follow);
        Assert.Empty(setting.Groups);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("7")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("Never, Never")]
    [InlineData("Never,Follow")]
    [InlineData("never")]
    [InlineData(" Never")]
    [InlineData("")]
    public void AnythingStoredThatIsntAChoiceIsTheDefault(string stored)
    {
        var setting = new ConfirmSetting { Groups = new() { ["StrongTokens"] = stored } };
        Assert.Equal(ConfirmChoice.EveryTime, setting.Chosen(Groups, "StrongTokens"));
    }

    [Fact]
    public void AnUnknownGroupIsTheAppsMistake()
    {
        Assert.Throws<ArgumentException>(() => ConfirmSetting.Default().ChoiceFor(Groups, "Nope"));
        Assert.Throws<ArgumentException>(() => new ConfirmSetting { Ask = false }.ChoiceFor(Groups, "Nope"));
        Assert.Throws<ArgumentException>(() => new ConfirmGroups([new("A", "a", ConfirmChoice.Follow), new("A", "b", ConfirmChoice.Follow)]));
        Assert.Throws<ArgumentException>(() => new ConfirmGroups([]));
    }

    [Theory]
    [InlineData(ConfirmChoice.Never)]
    [InlineData((ConfirmChoice)9)]
    public void AGroupStartsAtFollowOrEveryTimeOnly(ConfirmChoice start)
    {
        Assert.Throws<ArgumentException>(() => new ConfirmGroups([new("A", "a", start)]));
        Assert.Equal(2, new ConfirmGroups([new("A", "a", ConfirmChoice.Follow), new("B", "b", ConfirmChoice.EveryTime)]).Count);
    }

    [Fact]
    public void AnActionInSeveralGroupsUsesTheStrictest()
    {
        var setting = ConfirmSetting.Default();
        Assert.Equal("StrongTokens", setting.Strictest(Groups, ["People", "StrongTokens"]));
        setting.Choose(Groups, "People", ConfirmChoice.EveryTime);
        setting.Choose(Groups, "StrongTokens", ConfirmChoice.Never);
        Assert.Equal("People", setting.Strictest(Groups, ["StrongTokens", "People"]));
    }

    public static TheoryData<string, bool> Changes => new()
    {
        { "on 8 -> on 4", false },
        { "on 8 -> on 12", true },
        { "on 8 -> off", true },
        { "off -> on 24", false },
        { "off -> off 1", false },
        { "People Follow -> Never", true },
        { "People Follow -> EveryTime", false },
        { "StrongTokens EveryTime -> Follow", true },
        { "StrongTokens EveryTime -> Never", true },
    };

    [Theory]
    [MemberData(nameof(Changes))]
    public void StrongerAndWeakerFollowTheStandardsOrder(string change, bool weaker)
    {
        var (current, next) = Parse(change);
        Assert.Equal(weaker, current.IsWeakenedBy(Groups, next));
        var decision = ConfirmSettingChanges.Decide(Groups, current, next, fromPersonSession: true);
        if (current.Same(Groups, next))
        {
            Assert.Equal(ConfirmSettingVerdict.Unchanged, decision.Verdict);
            Assert.Null(decision.AuditAction);
        }
        else
        {
            Assert.Equal(weaker ? ConfirmSettingVerdict.ConfirmThenSave : ConfirmSettingVerdict.Save, decision.Verdict);
            Assert.Equal(weaker ? ConfirmSettingChanges.WeakenAction : ConfirmSettingChanges.UpdateAction, decision.AuditAction);
        }
    }

    [Fact]
    public void WeakeningOneGroupWhileStrengtheningAnotherStillAsks()
    {
        var next = ConfirmSetting.Default();
        next.Hours = 2;
        next.Choose(Groups, "People", ConfirmChoice.Never);
        Assert.Equal(ConfirmSettingVerdict.ConfirmThenSave, ConfirmSettingChanges.Decide(Groups, ConfirmSetting.Default(), next, true).Verdict);
    }

    [Fact]
    public void TokensCantChangeItEvenToStronger()
    {
        var stronger = new ConfirmSetting { Hours = 1 };
        var decision = ConfirmSettingChanges.Decide(Groups, ConfirmSetting.Default(), stronger, fromPersonSession: false);
        Assert.Equal(ConfirmSettingVerdict.Forbidden, decision.Verdict);
        Assert.Null(decision.AuditAction);
        Assert.Equal(ConfirmSettingVerdict.Forbidden, ConfirmSettingChanges.Decide(Groups, ConfirmSetting.Default(), ConfirmSetting.Default(), false).Verdict);
    }

    [Fact]
    public void ARestoreKeepsTheStrongerPartByPartAndSaysSo()
    {
        var current = new ConfirmSetting { Hours = 4 };
        current.Choose(Groups, "People", ConfirmChoice.Never);
        var restored = new ConfirmSetting { Ask = false, Hours = 12 };
        restored.Choose(Groups, "StrongTokens", ConfirmChoice.Never);
        restored.Choose(Groups, "People", ConfirmChoice.EveryTime);

        var (both, kept) = ConfirmSettingChanges.Restore(Groups, current, restored);
        Assert.True(kept);
        Assert.True(both.Ask);
        Assert.Equal(4, both.Hours);
        Assert.Equal(ConfirmChoice.EveryTime, both.Chosen(Groups, "People"));
        Assert.Equal(ConfirmChoice.EveryTime, both.Chosen(Groups, "StrongTokens"));
        Assert.False(current.IsWeakenedBy(Groups, both));
        Assert.False(restored.IsWeakenedBy(Groups, both));
    }

    [Fact]
    public void ARestoreOfSomethingStrongerIsTakenAsItIs()
    {
        var restored = new ConfirmSetting { Hours = 2 };
        restored.Choose(Groups, "People", ConfirmChoice.EveryTime);
        var (both, kept) = ConfirmSettingChanges.Restore(Groups, ConfirmSetting.Default(), restored);
        Assert.False(kept);
        Assert.True(both.Same(Groups, restored));
    }

    [Fact]
    public void BothOffKeepTheShorterHours()
    {
        var (both, _) = ConfirmSettingChanges.Restore(Groups, new ConfirmSetting { Ask = false, Hours = 20 }, new ConfirmSetting { Ask = false, Hours = 3 });
        Assert.False(both.Ask);
        Assert.Equal(3, both.Hours);
        // Only one on: its hours.
        Assert.Equal(20, ConfirmSettingChanges.Restore(Groups, new ConfirmSetting { Hours = 20 }, new ConfirmSetting { Ask = false, Hours = 3 }).Setting.Hours);
    }

    [Fact]
    public void TheAuditWordsNameWhatsNotTheDefault()
    {
        var setting = new ConfirmSetting { Hours = 1 };
        setting.Choose(Groups, "People", ConfirmChoice.Never);
        Assert.Equal("Confirm it's you: every hour; Users and groups: Don't ask", ConfirmSettingChanges.Describe(Groups, setting));
        Assert.Equal("Confirm it's you: off", ConfirmSettingChanges.Describe(Groups, new ConfirmSetting { Ask = false }));
        Assert.Equal("Confirm it's you: every 8 hours", ConfirmSettingChanges.Describe(Groups, ConfirmSetting.Default()));
    }

    [Fact]
    public void TheWordsAreTheStandards()
    {
        Assert.Equal("Confirm it's you before sensitive changes", ConfirmWords.SettingName);
        Assert.Equal("Confirm it's you", ConfirmWords.Title);
        Assert.Equal("Enter the code from your authenticator app, or use your passkey.", ConfirmWords.CodeText);
        Assert.Equal("Enter your password.", ConfirmWords.PasswordText);
        Assert.Equal(["Don't ask", "Follow the setting", "Every time"], Enum.GetValues<ConfirmChoice>().Select(ConfirmWords.Choice));
    }

    [Fact]
    public void FieldsTheLibraryDoesntKnowAreKeptWhenTheSectionIsReadAndWrittenAgain()
    {
        const string stored = """{"Ask":true,"Hours":4,"Groups":{"People":"EveryTime"},"Required":false,"AcceptSso":false}""";
        var setting = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>(stored)!;
        Assert.Equal(4, setting.Hours);
        Assert.Equal(ConfirmChoice.EveryTime, setting.Chosen(Groups, "People"));

        setting.Hours = 2;
        var saved = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(setting))!;
        Assert.Equal(2, (int)saved["Hours"]!);
        Assert.False((bool)saved["Required"]!);
        Assert.False((bool)saved["AcceptSso"]!);

        // A copy and the stronger of a restore keep this install's own fields too.
        foreach (var kept in new[] { setting.Copy(), setting.StrongerOf(Groups, ConfirmSetting.Default()) })
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(kept))!;
            Assert.False((bool)json["AcceptSso"]!);
            Assert.False((bool)json["Required"]!);
        }
    }

    [Fact]
    public void TheStrongerOfARestoreKeepsTheUnknownFieldsOfBothAndThisInstallsValueWhereBothHaveOne()
    {
        var current = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>("""{"Ask":true,"Hours":8,"AcceptSso":false,"Required":true}""")!;
        var restored = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>("""{"Ask":true,"Hours":4,"AcceptSso":true,"Organizr":"on"}""")!;

        var both = current.StrongerOf(Groups, restored);
        Assert.Equal(4, both.Hours);
        Assert.Equal(["AcceptSso", "Organizr", "Required"], both.Extra!.Keys.Order(StringComparer.Ordinal));
        Assert.False(both.Extra["AcceptSso"].GetBoolean());
        Assert.True(both.Extra["Required"].GetBoolean());
        Assert.Equal("on", both.Extra["Organizr"].GetString());

        // Each input keeps its own dictionary.
        Assert.Equal(2, current.Extra!.Count);
        Assert.Equal(2, restored.Extra!.Count);

        // Only one side has any, or neither.
        Assert.Equal(["AcceptSso", "Organizr"], ConfirmSetting.Default().StrongerOf(Groups, restored).Extra!.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["AcceptSso", "Required"], current.StrongerOf(Groups, ConfirmSetting.Default()).Extra!.Keys.Order(StringComparer.Ordinal));
        Assert.Null(ConfirmSetting.Default().StrongerOf(Groups, ConfirmSetting.Default()).Extra);
    }

    private static readonly System.Text.Json.JsonSerializerOptions IgnoreCase = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void TheStrongerOfARestoreComparesUnknownFieldsWithoutCaseAsTheAppReadsThem()
    {
        var current = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>("""{"Ask":true,"Hours":8,"AcceptSso":false}""")!;
        var restored = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>("""{"Ask":true,"Hours":8,"acceptSso":true,"hours":1,"ASK":false,"Other":1}""")!;

        var both = current.StrongerOf(Groups, restored);
        Assert.Equal(["AcceptSso", "Other"], both.Extra!.Keys.Order(StringComparer.Ordinal));

        // Read back the way apps read it, without case: this install's value stays, and no unknown field can stand in
        // for one of the setting's own.
        var read = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>(
            System.Text.Json.JsonSerializer.Serialize(both),
            IgnoreCase)!;
        Assert.False(read.Extra!["AcceptSso"].GetBoolean());
        Assert.True(read.Ask);
        Assert.Equal(8, read.Hours);
    }

    [Fact]
    public void KnownFieldsStoredInOtherCasingAreReadWithTheWebDefaults()
    {
        const string stored = """{"ask":true,"hours":3,"groups":{"People":"EveryTime"},"acceptSso":false}""";
        var setting = System.Text.Json.JsonSerializer.Deserialize<ConfirmSetting>(stored, System.Text.Json.JsonSerializerOptions.Web)!;
        Assert.Equal(3, setting.Hours);
        Assert.Equal(ConfirmChoice.EveryTime, setting.Chosen(Groups, "People"));
        Assert.Equal(["acceptSso"], setting.Extra!.Keys);
    }

    [Fact]
    public void ACopyIsIndependent()
    {
        var setting = ConfirmSetting.Default();
        var copy = setting.Copy();
        copy.Choose(Groups, "People", ConfirmChoice.EveryTime);
        Assert.Empty(setting.Groups);
    }

    // "on 8 -> off", "People Follow -> Never".
    private static (ConfirmSetting Current, ConfirmSetting Next) Parse(string change)
    {
        var parts = change.Split(" -> ");
        if (parts[0].StartsWith("on", StringComparison.Ordinal) || parts[0].StartsWith("off", StringComparison.Ordinal))
        {
            return (Setting(parts[0]), Setting(parts[1]));
        }

        var words = parts[0].Split(' ');
        var current = ConfirmSetting.Default();
        current.Choose(Groups, words[0], Enum.Parse<ConfirmChoice>(words[1]));
        var next = ConfirmSetting.Default();
        next.Choose(Groups, words[0], Enum.Parse<ConfirmChoice>(parts[1]));
        return (current, next);

        static ConfirmSetting Setting(string words) => words.Split(' ') switch
        {
            ["off"] => new ConfirmSetting { Ask = false },
            ["off", var hours] => new ConfirmSetting { Ask = false, Hours = int.Parse(hours, System.Globalization.CultureInfo.InvariantCulture) },
            [_, var hours] => new ConfirmSetting { Hours = int.Parse(hours, System.Globalization.CultureInfo.InvariantCulture) },
            _ => throw new ArgumentException(words),
        };
    }
}
