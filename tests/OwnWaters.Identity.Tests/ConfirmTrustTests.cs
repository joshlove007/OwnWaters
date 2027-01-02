using OwnWaters.Identity.Confirm;

namespace OwnWaters.Identity.Tests;

/// <summary>Which recorded confirms count (HomePort's SignInProof.CountsAsync), and the stored value's length.</summary>
public sealed class ConfirmTrustTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);

    private static readonly ConfirmTrust Ship = new() { SecondStepProviders = ["ship"], SignInProviders = ["ship", "entra"] };

    [Fact]
    public void TheAppsOwnCodeAlwaysCounts()
    {
        foreach (var need in Enum.GetValues<ConfirmNeed>())
        {
            Assert.True(new ConfirmTrust { Need = need }.Counts(ConfirmWindow.ByCode));
        }
    }

    [Fact]
    public void APasswordDoesntCountWhereASecondStepIsNeeded()
    {
        Assert.True(new ConfirmTrust().Counts(ConfirmWindow.ByPassword));
        Assert.True(new ConfirmTrust { Need = ConfirmNeed.NoRecoveryCode }.Counts(ConfirmWindow.ByPassword));
        Assert.False(new ConfirmTrust { Need = ConfirmNeed.SecondStep }.Counts(ConfirmWindow.ByPassword));
        Assert.False(new ConfirmTrust { PasswordCounts = false }.Counts(ConfirmWindow.ByPassword));
    }

    [Fact]
    public void ARecoveryCodeDoesntCountWhereItIsntAllowed()
    {
        Assert.True(new ConfirmTrust().Counts(ConfirmWindow.ByRecoveryCode));
        Assert.True(new ConfirmTrust { Need = ConfirmNeed.SecondStep }.Counts(ConfirmWindow.ByRecoveryCode));
        Assert.False(new ConfirmTrust { Need = ConfirmNeed.NoRecoveryCode }.Counts(ConfirmWindow.ByRecoveryCode));
    }

    [Theory]
    [InlineData(ConfirmWindow.ByCode, true)]
    [InlineData(ConfirmWindow.ByRecoveryCode, false)]
    [InlineData(ConfirmWindow.ByPassword, true)]
    [InlineData("in:ship", true)]
    [InlineData("mfa:ship", true)]
    [InlineData("sso:entra", true)]
    public void NewRecoveryCodesAndLinkingTakeAnythingButARecoveryCode(string how, bool counts)
    {
        Assert.Equal(counts, (Ship with { Need = ConfirmNeed.NoRecoveryCode }).Counts(how));

        // The library decides it for these two purposes, whatever need the app passes.
        foreach (var asked in new[] { ConfirmFor.LinkSignIn, ConfirmFor.NewRecoveryCodes, new ConfirmFor(ConfirmFor.LinkSignInPurpose, "People") })
        {
            Assert.False(asked.RecoveryCodeCounts);
            Assert.Equal(counts, Ship.Counts(asked, how));
            Assert.Equal(counts, (Ship with { Need = ConfirmNeed.NoRecoveryCode }).Counts(asked, how));
        }

        // Other purposes are unchanged: they follow the need alone.
        foreach (var asked in new[] { ConfirmFor.OwnAccount, ConfirmFor.Admin("People"), ConfirmFor.Setting, new ConfirmFor("app-own", null) })
        {
            Assert.True(asked.RecoveryCodeCounts);
            Assert.Equal(Ship.Counts(how), Ship.Counts(asked, how));
        }
    }

    [Fact]
    public void ARecoveryCodeNeverCountsForLinkingOrNewCodesWhateverTheNeed()
    {
        foreach (var need in Enum.GetValues<ConfirmNeed>())
        {
            var trust = new ConfirmTrust { Need = need };
            Assert.False(trust.Counts(ConfirmFor.LinkSignIn, ConfirmWindow.ByRecoveryCode));
            Assert.False(trust.Counts(ConfirmFor.NewRecoveryCodes, ConfirmWindow.ByRecoveryCode));
            Assert.True(trust.Counts(ConfirmFor.LinkSignIn, ConfirmWindow.ByCode));
            Assert.Equal(need != ConfirmNeed.NoRecoveryCode, trust.Counts(ConfirmFor.OwnAccount, ConfirmWindow.ByRecoveryCode));
        }
    }

    [Theory]
    [InlineData("in:ship", true)]
    [InlineData("mfa:ship", true)]
    [InlineData("sso:ship", false)]
    [InlineData("in:entra", false)]
    [InlineData("mfa:entra", false)]
    public void WhereASecondStepIsNeededOnlyAProviderWhoseSecondStepCountsDoes(string how, bool counts) =>
        Assert.Equal(counts, (Ship with { Need = ConfirmNeed.SecondStep }).Counts(how));

    [Fact]
    public void AProviderUntrustedOrChangedSinceTheSessionBeganNoLongerCounts()
    {
        // The app leaves it out of SecondStepProviders then (HomePort: changed settings, no longer trusted, linked later).
        var untrusted = Ship with { SecondStepProviders = [] };
        Assert.False(untrusted.Counts("in:ship"));
        Assert.False((untrusted with { Need = ConfirmNeed.SecondStep }).Counts("mfa:ship"));
        // Where no second step is needed, a fresh sign-in there still shows who holds the session, as in HomePort.
        Assert.True(untrusted.Counts("mfa:ship"));
        Assert.True(untrusted.Counts("sso:entra"));
        Assert.False(untrusted.Counts("sso:google"));
        Assert.False((untrusted with { SignInProviders = [] }).Counts("sso:ship"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("magic")]
    [InlineData("unclear:ship")]
    [InlineData("code ")]
    [InlineData("CODE")]
    [InlineData("in:")]
    [InlineData("sso")]
    public void AnUnknownWayNeverCounts(string how)
    {
        Assert.False(Ship.Counts(how));
        Assert.False(new ConfirmTrust().Counts(how));
    }

    [Fact]
    public void TheWindowCountsOnlyWhenItsWayCountsForTheAction()
    {
        var groups = ConfirmSettingTests.Groups;
        var user = new User { Id = 7, Username = "admin" };
        var session = new Session { Id = "s1", UserId = 7, Created = Now, Expires = Now.AddDays(1), LastSeen = Now };
        ConfirmWindow.Record(session, user, ConfirmWindow.ByPassword, Now);
        var setting = ConfirmSetting.Default();
        Assert.False(ConfirmGate.Check(setting, groups, "People", session, user, Now.AddMinutes(1), ConfirmFrame.TopLevel, new ConfirmTrust()).NeedsConfirm);
        Assert.True(ConfirmGate.Check(setting, groups, "People", session, user, Now.AddMinutes(1), ConfirmFrame.TopLevel,
            new ConfirmTrust { Need = ConfirmNeed.SecondStep }).NeedsConfirm);

        ConfirmWindow.Record(session, user, "mfa:ship", Now);
        Assert.True(ConfirmGate.Check(setting, groups, "People", session, user, Now.AddMinutes(1), ConfirmFrame.TopLevel, new ConfirmTrust()).NeedsConfirm);
        Assert.False(ConfirmGate.Check(setting, groups, "People", session, user, Now.AddMinutes(1), ConfirmFrame.TopLevel, Ship).NeedsConfirm);
    }

    [Fact]
    public void AVeryLongProviderIdIsStoredInAFixedLengthFormThatStillFits()
    {
        var longId = new string('p', 200);
        var user = new User { Id = 7, Username = "admin" };
        var session = new Session { Id = "s1", UserId = 7, Created = Now, Expires = Now.AddDays(1), LastSeen = Now };

        foreach (var kind in new[] { ConfirmWindow.AtSignIn, ConfirmWindow.WithSecondStep, ConfirmWindow.WithSignIn })
        {
            var how = ConfirmWindow.ForProvider(kind, longId);
            Assert.Matches("^(in|mfa|sso):~[0-9a-f]{16}$", how);
            ConfirmWindow.Record(session, user, how, Now);
            Assert.True(session.ConfirmedProvider!.Length <= ConfirmWindow.MaxStoredLength);
            Assert.Equal(how, ConfirmWindow.Read(session, user)!.How);
            Assert.True(ConfirmWindow.IsProvider(how, kind, longId));
            Assert.False(ConfirmWindow.IsProvider(how, kind, longId + "x"));

            // As HomePort reads it today: the part before '#' is the way, and ':' splits it into exactly the kind and the provider.
            var stored = session.ConfirmedProvider!.Split('#');
            Assert.Equal(2, stored.Length);
            Assert.Equal([kind.TrimEnd(':'), how[kind.Length..]], stored[0].Split(':'));
        }

        Assert.True(new ConfirmTrust { SecondStepProviders = [longId] }.Counts(ConfirmWindow.ForProvider(ConfirmWindow.AtSignIn, longId)));
        Assert.False(new ConfirmTrust { SecondStepProviders = ["other"] }.Counts(ConfirmWindow.ForProvider(ConfirmWindow.AtSignIn, longId)));
    }

    [Fact]
    public void TheShortFormNeverPassesASecondStepNeedUnlessTheAppTrustsThatProvider()
    {
        var longId = new string('p', 200);
        var strong = new ConfirmTrust { Need = ConfirmNeed.SecondStep, SecondStepProviders = ["ship"], SignInProviders = ["ship", longId] };
        foreach (var kind in new[] { ConfirmWindow.AtSignIn, ConfirmWindow.WithSecondStep, ConfirmWindow.WithSignIn })
        {
            var how = ConfirmWindow.ForProvider(kind, longId);
            Assert.False(strong.Counts(how));
            // Nor a short form made up by hand, as HomePort's reader would see one.
            Assert.False(strong.Counts(kind + "~0123456789abcdef"));
        }

        // Where no second step is needed, the short form counts as a plain sign-in for a listed provider, as HomePort counts any.
        var plain = strong with { Need = ConfirmNeed.Any };
        Assert.True(plain.Counts(ConfirmWindow.ForProvider(ConfirmWindow.WithSignIn, longId)));
        Assert.True(plain.Counts(ConfirmWindow.ForProvider(ConfirmWindow.WithSecondStep, longId)));
        Assert.False(plain.Counts(ConfirmWindow.ForProvider(ConfirmWindow.AtSignIn, longId)));
    }

    [Fact]
    public void ALongProviderIdFromTheSignInMethodStaysShortToo()
    {
        var user = new User { Id = 7, Username = "admin" };
        var session = new Session
        {
            Id = "s1", UserId = 7, Created = Now, Expires = Now.AddDays(1), LastSeen = Now,
            Method = "oidc:" + new string('q', 45), SecondFactor = ConfirmWindow.ByProvider, Amr = "mfa", AuthTime = Now,
        };
        Assert.True(ConfirmWindow.BeginAtSignIn(session, user, Now, null));
        Assert.True(session.ConfirmedProvider!.Length <= ConfirmWindow.MaxStoredLength);
    }

    [Fact]
    public void ShortProviderIdsKeepHomePortsPlainForm()
    {
        Assert.Equal("mfa:ship", ConfirmWindow.ForProvider(ConfirmWindow.WithSecondStep, "ship"));
        // The longest id that still fits: 50 - "#" and 16 - "mfa:".
        var longest = new string('a', 29);
        Assert.Equal("mfa:" + longest, ConfirmWindow.ForProvider(ConfirmWindow.WithSecondStep, longest));
        Assert.StartsWith("mfa:~", ConfirmWindow.ForProvider(ConfirmWindow.WithSecondStep, longest + "a"), StringComparison.Ordinal);
        Assert.StartsWith("sso:~", ConfirmWindow.ForProvider(ConfirmWindow.WithSignIn, "a:b"), StringComparison.Ordinal);
        Assert.StartsWith("sso:~", ConfirmWindow.ForProvider(ConfirmWindow.WithSignIn, "a#b"), StringComparison.Ordinal);
    }

    [Fact]
    public void AnythingElseTooLongIsRefusedNotCutShort()
    {
        var user = new User { Id = 7, Username = "admin" };
        var error = Assert.Throws<ArgumentException>(() => ConfirmWindow.Stamp(new string('x', 34), user));
        Assert.Contains("at most 33 characters", error.Message, StringComparison.Ordinal);
        Assert.Equal(ConfirmWindow.MaxStoredLength, ConfirmWindow.Stamp(new string('x', 33), user).Length);
        Assert.Throws<ArgumentException>(() => ConfirmWindow.Stamp("a#b", user));
    }

    [Fact]
    public void TheLimitIsTheColumns()
    {
        using var temp = new TempDatabase();
        using var db = temp.Open();
        var column = db.Model.FindEntityType(typeof(Session))!.FindProperty(nameof(Session.ConfirmedProvider))!;
        Assert.Equal(ConfirmWindow.MaxStoredLength, column.GetMaxLength());
    }
}
