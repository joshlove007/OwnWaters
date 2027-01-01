using OwnWaters.Identity.Confirm;

namespace OwnWaters.Identity.Tests;

/// <summary>
/// A confirm held for one change and its retry, ported from HomePort #362's ConfirmSettingTests (at 03d3d4bf):
/// One_confirmation_covers_a_change_of_several_steps_but_a_weaker_pass_not_a_stricter_step,
/// A_change_of_two_groups_asks_once_at_most, An_api_call_uses_up_what_was_just_confirmed_unless_its_group_never_asks,
/// Someone_locked_or_disabled_meanwhile_confirms_nothing and Two_admins_at_once_each_confirm_for_themselves, plus the
/// retry after a refused change (SignInProof.GuardAsync) and ForOwn (what's confirmed for an admin page doesn't count on
/// the person's own account page).
/// </summary>
public sealed class ConfirmChangeTests
{
    private static readonly ConfirmGroups Groups = new(
    [
        new("Apps", "Tabs and apps", ConfirmChoice.Follow),
        new("Addresses", "Addresses, certificates and the gate", ConfirmChoice.Follow),
        new("StrongTokens", "API tokens that may do a lot", ConfirmChoice.EveryTime),
        new("Mail", "Email, alerts and logs", ConfirmChoice.Follow),
    ]);

    private static readonly ConfirmTrust Trust = new();

    private static readonly DateTime Start = new(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);

    private sealed class Person
    {
        public User User { get; }

        public Session Session { get; }

        // What the app keeps for the session: the last confirm given in the dialog.
        public ConfirmFresh? Fresh { get; set; }

        public Person(int id, string sessionId)
        {
            User = new User { Id = id, Username = "admin" + id, GroupId = GroupLevels.Admin };
            Session = new Session { Id = sessionId, UserId = id, Created = Start, Expires = Start.AddDays(7), LastSeen = Start };
        }

        // As the dialog does on a right answer: the window starts and the fresh confirm is kept for what was asked.
        public void Answer(ConfirmFor asked, DateTime now, ConfirmFrame frame = ConfirmFrame.TopLevel)
        {
            ConfirmWindow.Record(Session, User, ConfirmWindow.ByPassword, now);
            Fresh = ConfirmFresh.For(User, Session, asked, ConfirmWindow.ByPassword, now, frame);
        }

        public void Answer(string group, DateTime now) => Answer(ConfirmFor.Admin(group), now);

        public ConfirmChange Change(ConfirmSetting setting, DateTime now, ConfirmFrame frame = ConfirmFrame.TopLevel, string purpose = ConfirmFor.AdminPurpose) =>
            new(setting, Groups, Session, User, now, frame, Trust, Fresh, purpose);
    }

    // A page's save: every group in turn, the first that asks refuses the whole save. The group that asked, or null.
    private static string? Save(Person person, ConfirmSetting setting, DateTime now, params string[] groups)
    {
        using var change = person.Change(setting, now);
        foreach (var group in groups)
        {
            if (change.Check(group).NeedsConfirm)
            {
                return group;
            }
        }

        change.Complete();
        return null;
    }

    [Fact]
    public void AfterARefusedChangeTheConfirmIsHeldForTheRetry()
    {
        var person = new Person(7, "s1");
        var setting = ConfirmSetting.Default();
        person.Answer("StrongTokens", Start);

        // The form had a mistake: the gate let it through, the change itself was refused.
        using (var refused = person.Change(setting, Start.AddMinutes(1)))
        {
            Assert.False(refused.Check("StrongTokens").NeedsConfirm);
        }

        Assert.False(person.Fresh!.IsUsed);
        Assert.Null(Save(person, setting, Start.AddMinutes(2), "StrongTokens"));
        Assert.True(person.Fresh.IsUsed);

        // Every time: one successful change per confirm.
        Assert.Equal("StrongTokens", Save(person, setting, Start.AddMinutes(3), "StrongTokens"));
    }

    [Fact]
    public void AHeldConfirmIsGoneAfterTenMinutesAndIsNeverRenewed()
    {
        var person = new Person(7, "s1");
        var setting = ConfirmSetting.Default();
        person.Answer("StrongTokens", Start);
        using (var refused = person.Change(setting, Start.AddMinutes(9)))
        {
            Assert.False(refused.Check("StrongTokens").NeedsConfirm);
        }

        Assert.Equal("StrongTokens", Save(person, setting, Start.AddMinutes(10), "StrongTokens"));
    }

    [Fact]
    public void AHeldConfirmIsForItsOwnPersonSessionAndGroup()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer("StrongTokens", Start);

        // Another session of the same person.
        var otherSession = new Person(7, "s2") { Fresh = person.Fresh };
        Assert.Equal("StrongTokens", Save(otherSession, setting, Start.AddMinutes(1), "StrongTokens"));

        // Another person in a session with the same id.
        var otherPerson = new Person(8, "s1") { Fresh = person.Fresh };
        otherPerson.User.SecurityStamp = person.User.SecurityStamp;
        Assert.Equal("StrongTokens", Save(otherPerson, setting, Start.AddMinutes(1), "StrongTokens"));

        // Another group on its own: asked for Apps, it doesn't open StrongTokens.
        var apps = new Person(9, "s3");
        apps.Answer("Apps", Start);
        Assert.Equal("StrongTokens", Save(apps, setting, Start.AddMinutes(1), "StrongTokens"));

        Assert.False(person.Fresh!.IsUsed);
        Assert.Null(Save(person, setting, Start.AddMinutes(1), "StrongTokens"));
    }

    [Fact]
    public void AnAdminConfirmDoesntCountForThePersonsOwnAccountNorTheOtherWay()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer("StrongTokens", Start);

        // New recovery codes or a new link on their own account page: always asks, and an admin confirm isn't it.
        Assert.True(ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.EveryTime, TimeSpan.Zero, person.Session, person.User,
            Start.AddMinutes(1), ConfirmFrame.TopLevel, Trust, person.Fresh).NeedsConfirm);
        using (var own = person.Change(setting, Start.AddMinutes(1), purpose: ConfirmFor.OwnAccountPurpose))
        {
            Assert.True(own.Check("StrongTokens").NeedsConfirm);
        }

        person.Answer(ConfirmFor.OwnAccount, Start.AddMinutes(2));
        Assert.Equal("StrongTokens", Save(person, setting, Start.AddMinutes(3), "StrongTokens"));
        Assert.True(ConfirmGate.CheckWeakening(person.Session, person.User, Start.AddMinutes(3), ConfirmFrame.TopLevel, Trust, person.Fresh).NeedsConfirm);
        Assert.False(ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.EveryTime, TimeSpan.Zero, person.Session, person.User,
            Start.AddMinutes(3), ConfirmFrame.TopLevel, Trust, person.Fresh).NeedsConfirm);
    }

    [Fact]
    public void InsideTheWindowAnOwnAccountConfirmWithTheOwnFactorCountsForAnAdminChange()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        // Given on their own account page with the app's own factor: the window starts, whatever it was asked for.
        ConfirmWindow.Record(person.Session, person.User, ConfirmWindow.ByCode, Start);
        person.Fresh = ConfirmFresh.For(person.User, person.Session, ConfirmFor.OwnAccount, ConfirmWindow.ByCode, Start, ConfirmFrame.TopLevel);

        var strong = new ConfirmTrust { Need = ConfirmNeed.SecondStep };
        using (var change = new ConfirmChange(setting, Groups, person.Session, person.User, Start.AddHours(7), ConfirmFrame.TopLevel, strong, person.Fresh))
        {
            Assert.Equal(new ConfirmGateResult(ConfirmGateVerdict.Pass, ConfirmChoice.Follow), change.Check("Apps"));
            // The single-use part stays bound: an Every time admin group still asks.
            Assert.True(change.Check("StrongTokens").NeedsConfirm);
        }

        // And for new recovery codes (no recovery code allowed), in the window too.
        Assert.False(ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.Follow, setting.Window(), person.Session, person.User,
            Start.AddHours(1), ConfirmFrame.TopLevel, new ConfirmTrust { Need = ConfirmNeed.NoRecoveryCode }).NeedsConfirm);
    }

    [Fact]
    public void InsideTheWindowAWeakerOwnAccountConfirmCountsOnlyWhereItsWayMeetsTheNeed()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer(ConfirmFor.OwnAccount, Start);
        Assert.Equal(ConfirmWindow.ByPassword, ConfirmWindow.Read(person.Session, person.User)!.How);

        ConfirmGateResult Admin(ConfirmNeed need)
        {
            using var change = new ConfirmChange(setting, Groups, person.Session, person.User, Start.AddHours(1), ConfirmFrame.TopLevel,
                new ConfirmTrust { Need = need }, person.Fresh);
            return change.Check("Apps");
        }

        Assert.False(Admin(ConfirmNeed.Any).NeedsConfirm);
        Assert.True(Admin(ConfirmNeed.SecondStep).NeedsConfirm);
        // Linking a sign-in takes any way: a local account without a second factor can still link.
        Assert.False(ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.Follow, setting.Window(), person.Session, person.User,
            Start.AddHours(1), ConfirmFrame.TopLevel, new ConfirmTrust()).NeedsConfirm);
    }

    [Fact]
    public void ARecoveryCodeWindowDoesntOpenNewRecoveryCodes()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        ConfirmWindow.Record(person.Session, person.User, ConfirmWindow.ByRecoveryCode, Start);
        ConfirmGateResult Own(ConfirmNeed need) => ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.Follow, setting.Window(),
            person.Session, person.User, Start.AddHours(1), ConfirmFrame.TopLevel, new ConfirmTrust { Need = need });
        Assert.True(Own(ConfirmNeed.NoRecoveryCode).NeedsConfirm);
        Assert.False(Own(ConfirmNeed.Any).NeedsConfirm);

        // A trusted provider's second step still renews them, as in HomePort today.
        ConfirmWindow.Record(person.Session, person.User, "mfa:ship", Start);
        Assert.False(ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.Follow, setting.Window(), person.Session, person.User, Start.AddHours(1),
            ConfirmFrame.TopLevel, new ConfirmTrust { Need = ConfirmNeed.NoRecoveryCode, SecondStepProviders = ["ship"] }).NeedsConfirm);
    }

    [Fact]
    public void WhateverChangesTheAccountEndsAHeldConfirm()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer("StrongTokens", Start);
        person.User.RotateSecurityStamp();
        Assert.Equal("StrongTokens", Save(person, setting, Start.AddMinutes(1), "StrongTokens"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SomeoneLockedOrDisabledMeanwhileConfirmsNothing(bool locked)
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer("StrongTokens", Start);
        (person.User.Locked, person.User.Disabled) = (locked, !locked);
        using var change = person.Change(setting, Start.AddMinutes(1));
        Assert.Equal(ConfirmGateVerdict.SessionEnded, change.Check("Apps").Verdict);
        Assert.Equal(ConfirmGateVerdict.SessionEnded, change.Check("StrongTokens").Verdict);
    }

    [Fact]
    public void OneConfirmCoversAChangeOfSeveralStepsButAWindowPassNotAStricterStep()
    {
        var setting = ConfirmSetting.Default();

        // Covered by the fresh confirm from its own group on: everything after it in the change.
        var covered = new Person(8, "s2");
        covered.Answer("StrongTokens", Start);
        using (var change = covered.Change(setting, Start.AddMinutes(1)))
        {
            Assert.False(change.Check("StrongTokens").NeedsConfirm);
            Assert.False(change.Check("Apps").NeedsConfirm);
            Assert.False(change.Check("Addresses").NeedsConfirm);
        }

        // Passed by the hours alone, the step that asks every time still asks.
        var standing = new Person(9, "s3");
        ConfirmWindow.Record(standing.Session, standing.User, ConfirmWindow.ByCode, Start);
        using var windowOnly = standing.Change(setting, Start.AddMinutes(1));
        Assert.False(windowOnly.Check("Apps").NeedsConfirm);
        Assert.True(windowOnly.Check("StrongTokens").NeedsConfirm);
    }

    public static TheoryData<string, string, bool> Pairs()
    {
        var pairs = new TheoryData<string, string, bool>();
        foreach (var first in Enum.GetNames<ConfirmChoice>())
        {
            foreach (var second in Enum.GetNames<ConfirmChoice>())
            {
                pairs.Add(first, second, false);
                pairs.Add(first, second, true);
            }
        }

        return pairs;
    }

    // As a page saves: refused, confirmed in the box, and run again from the start.
    [Theory]
    [MemberData(nameof(Pairs))]
    public void AChangeOfTwoGroupsAsksOnceAtMost(string first, string second, bool inHours)
    {
        var setting = ConfirmSetting.Default();
        setting.Choose(Groups, "Apps", Enum.Parse<ConfirmChoice>(first));
        setting.Choose(Groups, "Addresses", Enum.Parse<ConfirmChoice>(second));
        var person = new Person(7, "s1");
        if (inHours)
        {
            ConfirmWindow.Record(person.Session, person.User, ConfirmWindow.ByCode, Start);
        }

        var now = Start.AddMinutes(1);
        var asks = new[] { first, second }.Any(c => c == nameof(ConfirmChoice.EveryTime) || (c == nameof(ConfirmChoice.Follow) && !inHours));
        var asked = Save(person, setting, now, "Apps", "Addresses");
        Assert.Equal(asks, asked is not null);
        if (asked is not null)
        {
            person.Answer(asked, now);
            Assert.Null(Save(person, setting, now, "Apps", "Addresses"));
        }

        // One answer was for one save.
        Assert.Equal(first == nameof(ConfirmChoice.EveryTime) || second == nameof(ConfirmChoice.EveryTime),
            Save(person, setting, now, "Apps", "Addresses") is not null);
    }

    [Theory]
    [InlineData("Apps", false)]
    [InlineData("Mail", true)]
    public void AChangeUsesUpWhatWasJustConfirmedUnlessItsGroupNeverAsks(string group, bool left)
    {
        var setting = ConfirmSetting.Default();
        setting.Choose(Groups, "Mail", ConfirmChoice.Never);
        var person = new Person(7, "s1");
        ConfirmWindow.Record(person.Session, person.User, ConfirmWindow.ByCode, Start);
        person.Fresh = ConfirmFresh.For(person.User, person.Session, ConfirmFor.Admin(group), ConfirmWindow.ByPassword, Start, ConfirmFrame.TopLevel);

        Assert.Null(Save(person, setting, Start.AddMinutes(1), group));
        Assert.Equal(!left, person.Fresh.IsUsed);
    }

    [Fact]
    public void TwoChangesAtOnceCantBothUseOneConfirm()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        person.Answer("StrongTokens", Start);

        using var one = person.Change(setting, Start.AddMinutes(1));
        using var two = person.Change(setting, Start.AddMinutes(1));
        Assert.False(one.Check("StrongTokens").NeedsConfirm);
        Assert.True(two.Check("StrongTokens").NeedsConfirm);
        one.Complete();
        Assert.True(person.Fresh!.IsUsed);
    }

    [Fact]
    public void TwoAdminsAtOnceEachConfirmForThemselves()
    {
        var setting = ConfirmSetting.Default();
        var alice = new Person(7, "a");
        var carol = new Person(8, "c");
        alice.Answer("Apps", Start);
        Assert.Null(Save(alice, setting, Start.AddMinutes(1), "Apps"));
        Assert.Equal("Apps", Save(carol, setting, Start.AddMinutes(1), "Apps"));

        alice.Answer("StrongTokens", Start.AddMinutes(2));
        carol.Answer("StrongTokens", Start.AddMinutes(2));
        Assert.Null(Save(alice, setting, Start.AddMinutes(3), "StrongTokens"));
        Assert.Null(Save(carol, setting, Start.AddMinutes(3), "StrongTokens"));
        Assert.NotNull(Save(alice, setting, Start.AddMinutes(3), "StrongTokens"));
        Assert.NotNull(Save(carol, setting, Start.AddMinutes(3), "StrongTokens"));
        Assert.Null(Save(alice, setting, Start.AddMinutes(3), "Apps"));
        Assert.Null(Save(carol, setting, Start.AddMinutes(3), "Apps"));

        // A session of one with the other's account counts for nobody.
        var swapped = new Person(8, "a") { Fresh = alice.Fresh };
        swapped.User.SecurityStamp = alice.User.SecurityStamp;
        Assert.Equal("Apps", Save(swapped, setting, Start.AddMinutes(3), "Apps"));
    }

    [Fact]
    public void WeakeningInAChangeAsksEvenWhileOffAndTakesAConfirmForTheSettingOnly()
    {
        var off = new ConfirmSetting { Ask = false };
        var person = new Person(7, "s1");
        person.Answer("Apps", Start);
        using (var change = person.Change(off, Start.AddMinutes(1)))
        {
            Assert.True(change.CheckWeakening().NeedsConfirm);
        }

        person.Answer(ConfirmFor.Setting, Start.AddMinutes(1));
        using var again = person.Change(off, Start.AddMinutes(2));
        Assert.False(again.CheckWeakening().NeedsConfirm);
        again.Complete();
        Assert.True(person.Fresh!.IsUsed);
    }

    [Fact]
    public void FramedWithoutProvenVisibilityOnlyTheConfirmForThisOneSubmitCounts()
    {
        var setting = ConfirmSetting.Default();
        var person = new Person(7, "s1");
        ConfirmWindow.Record(person.Session, person.User, ConfirmWindow.ByCode, Start);
        using (var change = person.Change(setting, Start.AddMinutes(1), ConfirmFrame.FramedUnproven))
        {
            Assert.True(change.Check("Apps").NeedsConfirm);
        }

        // One given at the top level doesn't count in that frame.
        person.Answer(ConfirmFor.Admin("Apps"), Start.AddMinutes(1));
        using (var change = person.Change(setting, Start.AddMinutes(1), ConfirmFrame.FramedUnproven))
        {
            Assert.True(change.Check("Apps").NeedsConfirm);
        }

        // One given there counts for the one submit, and a refused submit doesn't get it back.
        person.Answer(ConfirmFor.Admin("Apps"), Start.AddMinutes(1), ConfirmFrame.FramedUnproven);
        using (var refused = person.Change(setting, Start.AddMinutes(2), ConfirmFrame.FramedUnproven))
        {
            Assert.False(refused.Check("Apps").NeedsConfirm);
        }

        Assert.True(person.Fresh!.IsUsed);
        using var retry = person.Change(setting, Start.AddMinutes(2), ConfirmFrame.FramedUnproven);
        Assert.True(retry.Check("Apps").NeedsConfirm);
    }
}
