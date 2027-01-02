using OwnWaters.Identity.Confirm;

namespace OwnWaters.Identity.Tests;

/// <summary>When the gate asks (docs/suite/confirm-its-you.md "The setting", "Docked" and "What stays").</summary>
public sealed class ConfirmGateTests
{
    private static readonly ConfirmGroups Groups = ConfirmSettingTests.Groups;

    private static readonly DateTime SignedIn = new(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);

    private static readonly ConfirmTrust Trust = new();

    private static User NewUser() => new() { Id = 7, Username = "admin", GroupId = GroupLevels.Admin };

    private static Session NewSession(User user) => new() { Id = "s1", UserId = user.Id, Created = SignedIn, Expires = SignedIn.AddDays(7), LastSeen = SignedIn };

    private static (User User, Session Session) Confirmed(DateTime at, string how = ConfirmWindow.ByCode)
    {
        var user = NewUser();
        var session = NewSession(user);
        ConfirmWindow.Record(session, user, how, at);
        return (user, session);
    }

    private static ConfirmGateVerdict Gate(ConfirmSetting setting, string group, User user, Session session, DateTime now, ConfirmFrame frame = ConfirmFrame.TopLevel) =>
        ConfirmGate.Check(setting, Groups, group, session, user, now, frame, Trust).Verdict;

    [Fact]
    public void AConfirmLastsTheSettingsHoursFromWhenItWasGiven()
    {
        var (user, session) = Confirmed(SignedIn);
        var setting = ConfirmSetting.Default();
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(setting, "People", user, session, SignedIn.AddHours(8).AddSeconds(-1)));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(setting, "People", user, session, SignedIn.AddHours(8)));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(new ConfirmSetting { Hours = 1 }, "People", user, session, SignedIn.AddHours(1)));
    }

    [Fact]
    public void ActivityDoesntMoveTheWindow()
    {
        var (user, session) = Confirmed(SignedIn);
        session.LastSeen = SignedIn.AddHours(7);
        ConfirmWindow.Record(new Session { Id = "other", UserId = user.Id }, user, ConfirmWindow.ByCode, SignedIn.AddHours(7));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn.AddHours(9)));
    }

    [Fact]
    public void NoConfirmYetAsks()
    {
        var user = NewUser();
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, NewSession(user), SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void EveryTimeAsksInsideTheWindow()
    {
        var (user, session) = Confirmed(SignedIn);
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "StrongTokens", user, session, SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void DontAskAndOffNeverAskAtTheTopLevel()
    {
        var user = NewUser();
        var session = NewSession(user);
        var setting = ConfirmSetting.Default();
        setting.Choose(Groups, "People", ConfirmChoice.Never);
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(setting, "People", user, session, SignedIn));
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(new ConfirmSetting { Ask = false }, "StrongTokens", user, session, SignedIn));
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(new ConfirmSetting { Ask = false }, "StrongTokens", user, session, SignedIn, ConfirmFrame.FramedVisible));
    }

    [Fact]
    public void WeakeningAsksEvenWhileOff()
    {
        var (user, session) = Confirmed(SignedIn);
        Assert.Equal(ConfirmGateVerdict.Ask, ConfirmGate.CheckWeakening(session, user, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust).Verdict);
        var fresh = ConfirmFresh.For(user, session, ConfirmFor.Setting, ConfirmWindow.ByCode, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel);
        Assert.Equal(ConfirmGateVerdict.Pass, ConfirmGate.CheckWeakening(session, user, SignedIn.AddMinutes(2), ConfirmFrame.TopLevel, Trust, fresh).Verdict);
    }

    [Fact]
    public void TheWindowNeverOutlivesTheSession()
    {
        var (user, session) = Confirmed(SignedIn);
        var setting = ConfirmSetting.Default();
        session.Expires = SignedIn.AddHours(2);
        Assert.Equal(ConfirmGateVerdict.SessionEnded, Gate(setting, "People", user, session, SignedIn.AddHours(2)));
        session.Expires = SignedIn.AddDays(1);
        session.Revoked = true;
        Assert.Equal(ConfirmGateVerdict.SessionEnded, Gate(setting, "People", user, session, SignedIn.AddHours(1)));
        session.Revoked = false;
        session.ScreenLocked = true;
        Assert.Equal(ConfirmGateVerdict.SessionEnded, Gate(setting, "People", user, session, SignedIn.AddHours(1)));
        session.ScreenLocked = false;
        user.Disabled = true;
        Assert.Equal(ConfirmGateVerdict.SessionEnded, Gate(setting, "People", user, session, SignedIn.AddHours(1)));
        // Even a group that never asks: nothing goes on in an ended session.
        Assert.Equal(ConfirmGateVerdict.SessionEnded, Gate(new ConfirmSetting { Ask = false }, "People", user, session, SignedIn.AddHours(1)));
        Assert.Equal(ConfirmGateVerdict.SessionEnded, ConfirmGate.Check(ConfirmSetting.Default(), Groups, "People", null, user, SignedIn, ConfirmFrame.TopLevel, Trust).Verdict);
    }

    [Fact]
    public void ANewSessionStartsOver()
    {
        var (user, _) = Confirmed(SignedIn);
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, NewSession(user), SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void ANewPasswordOrLevelEndsTheWindow()
    {
        var (user, session) = Confirmed(SignedIn);
        user.RotateSecurityStamp();
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn.AddMinutes(1)));

        (user, session) = Confirmed(SignedIn);
        user.GroupId = GroupLevels.CoAdmin;
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void AnotherAccountsConfirmDoesntCount()
    {
        var (user, session) = Confirmed(SignedIn);
        var other = NewUser();
        other.Id = 8;
        other.SecurityStamp = user.SecurityStamp;
        session.UserId = other.Id;
        Assert.Null(ConfirmWindow.Read(session, user));
    }

    [Theory]
    [InlineData(34)]
    [InlineData(50)]
    [InlineData(200)]
    public void AnOverlongStoredMethodIsNoWindowAndAsks(int length)
    {
        var (user, session) = Confirmed(SignedIn);
        // A method stored before stamps, or imported, too long to stamp: read as no confirm, not an error.
        session.ConfirmedProvider = "sso:" + new string('a', length - 4);
        Assert.Null(ConfirmWindow.Read(session, user));
        session.ConfirmedProvider += "#0123456789abcdef";
        Assert.Null(ConfirmWindow.Read(session, user));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void AConfirmTimeFarAheadDoesntCount()
    {
        var (user, session) = Confirmed(SignedIn.AddHours(3));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn));
        (user, session) = Confirmed(SignedIn.AddMinutes(4));
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(ConfirmSetting.Default(), "People", user, session, SignedIn));
    }

    [Fact]
    public void AtSignInOnlyTheSecondFactorStartsTheWindow()
    {
        var user = NewUser();
        var now = SignedIn.AddMinutes(3);

        var password = NewSession(user);
        Assert.False(ConfirmWindow.BeginAtSignIn(password, user, now, ownFactorHow: null));
        Assert.Null(password.ConfirmedAt);

        var code = NewSession(user);
        Assert.True(ConfirmWindow.BeginAtSignIn(code, user, now, ConfirmWindow.ByCode));
        Assert.Equal(now, code.ConfirmedAt);

        var recovery = NewSession(user);
        Assert.True(ConfirmWindow.BeginAtSignIn(recovery, user, now, ConfirmWindow.ByRecoveryCode));
        Assert.Equal(ConfirmWindow.ByRecoveryCode, ConfirmWindow.Read(recovery, user)!.How);

        Assert.Throws<ArgumentException>(() => ConfirmWindow.BeginAtSignIn(NewSession(user), user, now, ConfirmWindow.ByPassword));
    }

    [Fact]
    public void AProviderSignInCountsOnlyWithMfaInAmrFromItsAuthTime()
    {
        var user = NewUser();
        var now = SignedIn.AddHours(1);
        var authTime = SignedIn.AddMinutes(-30);

        var mfa = ProviderSession(user, "pwd mfa", authTime);
        Assert.True(ConfirmWindow.BeginAtSignIn(mfa, user, now, null));
        Assert.Equal(authTime, mfa.ConfirmedAt);
        Assert.Equal("in:ship", ConfirmWindow.Read(mfa, user)!.How);
        // Counted from the real sign-in: it ends 8 hours after auth_time, not after the session came back.
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(ConfirmSetting.Default(), "People", user, mfa, authTime.AddHours(8)));

        // A password with another method, a remembered device say, isn't a second step.
        Assert.False(ConfirmWindow.BeginAtSignIn(ProviderSession(user, "pwd otp", authTime), user, now, null));
        Assert.False(ConfirmWindow.BeginAtSignIn(ProviderSession(user, null, authTime), user, now, null));

        // Not said by the provider, or no auth_time: nothing starts.
        var notByProvider = ProviderSession(user, "mfa", authTime);
        notByProvider.SecondFactor = null;
        Assert.False(ConfirmWindow.BeginAtSignIn(notByProvider, user, now, null));
        Assert.False(ConfirmWindow.BeginAtSignIn(ProviderSession(user, "mfa", null), user, now, null));

        // An auth_time up to 60 seconds ahead of the clock starts now; further ahead counts as no time.
        var ahead = ProviderSession(user, "mfa", now.AddSeconds(30));
        Assert.True(ConfirmWindow.BeginAtSignIn(ahead, user, now, null));
        Assert.Equal(now, ahead.ConfirmedAt);
        Assert.False(ConfirmWindow.BeginAtSignIn(ProviderSession(user, "mfa", now.AddSeconds(61)), user, now, null));
        Assert.False(ConfirmWindow.BeginAtSignIn(ProviderSession(user, "mfa", now.AddHours(1)), user, now, null));
    }

    [Fact]
    public void AnAcrCountsOnlyWhenAnAdminNamedIt()
    {
        var user = NewUser();
        var session = ProviderSession(user, "pwd", SignedIn);
        session.Acr = "urn:example:mfa";
        Assert.False(ConfirmWindow.BeginAtSignIn(session, user, SignedIn, null));
        Assert.False(ConfirmWindow.BeginAtSignIn(session, user, SignedIn, null, mfaAcr: " "));
        Assert.False(ConfirmWindow.BeginAtSignIn(session, user, SignedIn, null, mfaAcr: "urn:example:MFA"));
        Assert.True(ConfirmWindow.BeginAtSignIn(session, user, SignedIn, null, mfaAcr: " urn:example:mfa "));
    }

    [Fact]
    public void FramedAndVisibleFollowsTheSettingExactly()
    {
        var (user, session) = Confirmed(SignedIn);
        var setting = ConfirmSetting.Default();
        Assert.Equal(ConfirmGateVerdict.Pass, Gate(setting, "People", user, session, SignedIn.AddHours(1), ConfirmFrame.FramedVisible));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(setting, "People", user, session, SignedIn.AddHours(9), ConfirmFrame.FramedVisible));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(setting, "StrongTokens", user, session, SignedIn.AddHours(1), ConfirmFrame.FramedVisible));
    }

    [Fact]
    public void FramedWithoutProvenVisibilityAsksEveryTimeWhateverTheSetting()
    {
        var (user, session) = Confirmed(SignedIn);
        var setting = ConfirmSetting.Default();
        setting.Choose(Groups, "SignIn", ConfirmChoice.Never);
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(setting, "People", user, session, SignedIn.AddMinutes(1), ConfirmFrame.FramedUnproven));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(setting, "SignIn", user, session, SignedIn.AddMinutes(1), ConfirmFrame.FramedUnproven));
        Assert.Equal(ConfirmGateVerdict.Ask, Gate(new ConfirmSetting { Ask = false }, "People", user, session, SignedIn.AddMinutes(1), ConfirmFrame.FramedUnproven));

        // The confirm just given in the framed dialog counts for that one submit.
        var fresh = ConfirmFresh.For(user, session, ConfirmFor.Admin("People"), ConfirmWindow.ByCode, SignedIn.AddMinutes(1), ConfirmFrame.FramedUnproven);
        Assert.Equal(ConfirmGateVerdict.Pass, ConfirmGate.Check(setting, Groups, "People", session, user, SignedIn.AddMinutes(2), ConfirmFrame.FramedUnproven, Trust, fresh).Verdict);
        Assert.Equal(ConfirmGateVerdict.Ask, ConfirmGate.Check(setting, Groups, "People", session, user, SignedIn.AddMinutes(2), ConfirmFrame.FramedUnproven, Trust, fresh).Verdict);
    }

    [Fact]
    public void AFreshConfirmCountsOnceWithinTenMinutesUnderTheSameStamp()
    {
        var user = NewUser();
        var session = NewSession(user);
        var setting = ConfirmSetting.Default();
        ConfirmGateVerdict Check(ConfirmFresh fresh, DateTime now) =>
            ConfirmGate.Check(setting, Groups, "StrongTokens", session, user, now, ConfirmFrame.TopLevel, Trust, fresh).Verdict;

        var late = ConfirmFresh.For(user, session, ConfirmFor.Admin("StrongTokens"), ConfirmWindow.ByCode, SignedIn, ConfirmFrame.TopLevel);
        Assert.Equal(ConfirmGateVerdict.Ask, Check(late, SignedIn.AddMinutes(10)));

        var stale = ConfirmFresh.For(user, session, ConfirmFor.Admin("StrongTokens"), ConfirmWindow.ByCode, SignedIn, ConfirmFrame.TopLevel);
        user.RotateSecurityStamp();
        Assert.Equal(ConfirmGateVerdict.Ask, Check(stale, SignedIn.AddMinutes(1)));

        var once = ConfirmFresh.For(user, session, ConfirmFor.Admin("StrongTokens"), ConfirmWindow.ByCode, SignedIn, ConfirmFrame.TopLevel);
        var result = ConfirmGate.Check(setting, Groups, "StrongTokens", session, user, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust, once);
        Assert.Equal(new ConfirmGateResult(ConfirmGateVerdict.Pass, ConfirmChoice.EveryTime), result);
        Assert.Equal(ConfirmGateVerdict.Ask, Check(once, SignedIn.AddMinutes(1)));
    }

    [Fact]
    public void AnUnusedFreshConfirmIsLeftWhenTheWindowAlreadyCovers()
    {
        var (user, session) = Confirmed(SignedIn);
        var fresh = ConfirmFresh.For(user, session, ConfirmFor.Admin("People"), ConfirmWindow.ByCode, SignedIn, ConfirmFrame.TopLevel);
        Assert.Equal(ConfirmChoice.Follow, ConfirmGate.Check(ConfirmSetting.Default(), Groups, "People", session, user, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust, fresh).Covers);
        Assert.True(fresh.TryUse());
    }

    [Fact]
    public void TheAppDecidesWhichConfirmsAreEnough()
    {
        var (user, session) = Confirmed(SignedIn, ConfirmWindow.ByRecoveryCode);
        var result = ConfirmGate.Check(ConfirmSetting.Default(), Groups, "People", session, user, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel,
            Trust with { Need = ConfirmNeed.NoRecoveryCode });
        Assert.Equal(ConfirmGateVerdict.Ask, result.Verdict);
    }

    [Fact]
    public void AFreshRecoveryCodeConfirmNeverPassesLinkingOrNewCodes()
    {
        foreach (var asked in new[] { ConfirmFor.LinkSignIn, ConfirmFor.NewRecoveryCodes })
        {
            var (user, session) = Confirmed(SignedIn, ConfirmWindow.ByRecoveryCode);
            var fresh = ConfirmFresh.For(user, session, asked, ConfirmWindow.ByRecoveryCode, SignedIn, ConfirmFrame.TopLevel);
            // The app passes no NoRecoveryCode: the gate still asks, and the confirm isn't spent.
            Assert.Equal(ConfirmGateVerdict.Ask, ConfirmGate.CheckChoice(asked, ConfirmChoice.EveryTime, TimeSpan.Zero, session, user,
                SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust, fresh).Verdict);
            Assert.False(fresh.IsUsed);

            using var change = new ConfirmChange(ConfirmSetting.Default(), Groups, session, user, SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust,
                asked.Purpose, fresh);
            Assert.True(change.CheckOwnAccount().NeedsConfirm);

            var byCode = ConfirmFresh.For(user, session, asked, ConfirmWindow.ByCode, SignedIn, ConfirmFrame.TopLevel);
            Assert.Equal(ConfirmGateVerdict.Pass, ConfirmGate.CheckChoice(asked, ConfirmChoice.EveryTime, TimeSpan.Zero, session, user,
                SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust, byCode).Verdict);
        }

        // The person's own account in general still takes one where the need allows it.
        var (otherUser, otherSession) = Confirmed(SignedIn, ConfirmWindow.ByRecoveryCode);
        var own = ConfirmFresh.For(otherUser, otherSession, ConfirmFor.OwnAccount, ConfirmWindow.ByRecoveryCode, SignedIn, ConfirmFrame.TopLevel);
        Assert.Equal(ConfirmGateVerdict.Pass, ConfirmGate.CheckChoice(ConfirmFor.OwnAccount, ConfirmChoice.EveryTime, TimeSpan.Zero, otherSession, otherUser,
            SignedIn.AddMinutes(1), ConfirmFrame.TopLevel, Trust, own).Verdict);
    }

    [Fact]
    public void TheStoredValueIsHomePortsFormat()
    {
        var user = NewUser();
        user.SecurityStamp = "0123456789abcdef0123456789abcdef";
        var expected = "code#" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{user.SecurityStamp}|{GroupLevels.Admin}")))[..16];
        Assert.Equal(expected, ConfirmWindow.Stamp(ConfirmWindow.ByCode, user));
    }

    private static Session ProviderSession(User user, string? amr, DateTime? authTime)
    {
        var session = NewSession(user);
        session.Method = "oidc:ship";
        session.SecondFactor = ConfirmWindow.ByProvider;
        session.Amr = amr;
        session.AuthTime = authTime;
        return session;
    }
}
