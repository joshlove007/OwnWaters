using Microsoft.EntityFrameworkCore;
using OwnWaters.Identity.Confirm;

namespace OwnWaters.Identity.Tests;

/// <summary>The ways to confirm, their order, the fallback and recovery codes (docs/suite/confirm-its-you.md "When it asks").</summary>
public sealed class ConfirmMethodsTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    private sealed class Fake(ConfirmMethodKind kind, bool available, string right = "123456") : IConfirmMethod
    {
        public bool Available { get; set; } = available;

        public int Checks { get; private set; }

        public ConfirmMethodKind Kind => kind;

        public Task<bool> IsAvailableAsync(ConfirmContext context, CancellationToken cancellationToken) => Task.FromResult(Available);

        public Task<ConfirmAnswer> CheckAsync(ConfirmContext context, string answer, CancellationToken cancellationToken)
        {
            Checks++;
            return Task.FromResult(new ConfirmAnswer(answer == right ? ConfirmAnswerResult.Ok : ConfirmAnswerResult.Wrong));
        }
    }

    // SHIP's second step counts in this session; Entra's plain sign-in counts where no second step is needed.
    private static readonly ConfirmTrust Providers = new() { SecondStepProviders = ["ship"], SignInProviders = ["ship", "entra"] };

    private static ConfirmContext Context(ConfirmFrame frame = ConfirmFrame.TopLevel, TimeSpan? signedInAgo = null, ConfirmTrust? trust = null)
    {
        var user = new User { Id = 7, Username = "admin", GroupId = GroupLevels.Admin };
        var created = Now - (signedInAgo ?? TimeSpan.FromHours(2));
        return new ConfirmContext(user, new Session { Id = "s1", UserId = 7, Created = created, Expires = Now.AddDays(1), LastSeen = Now }, frame, Now,
            ConfirmFor.Admin("People"), trust ?? new ConfirmTrust());
    }

    private static Task<ConfirmOffer> Offer(ConfirmContext context, params IConfirmMethod[] methods) => ConfirmMethods.OfferAsync(methods, context, Cancel);

    private static Task<ConfirmAnswer> Complete(IConfirmMethod[] methods, ConfirmContext context, string provider, bool secondStep, DateTime authTime) =>
        ConfirmMethods.CompleteProviderAsync(methods, context, provider, secondStep, authTime, Cancel);

    [Fact]
    public async Task TheAppsOwnFactorComesFirstAndThePasswordIsntOfferedBesideIt()
    {
        IConfirmMethod[] all =
        [
            new Fake(ConfirmMethodKind.Provider, true), new Fake(ConfirmMethodKind.Password, true),
            new Fake(ConfirmMethodKind.RecoveryCode, true), new Fake(ConfirmMethodKind.OwnFactor, true),
        ];

        // A provider stands in for the own factor only with a second step the app trusts (HomePort's rule).
        var offer = await Offer(Context(trust: Providers), all);
        Assert.Equal([ConfirmMethodKind.OwnFactor, ConfirmMethodKind.RecoveryCode, ConfirmMethodKind.Provider], offer.Ways);
        Assert.True(offer.ProviderNeedsSecondStep);
        Assert.False(offer.RecentSignInCounts);

        var plainSignInOnly = await Offer(Context(trust: Providers with { SecondStepProviders = [] }), all);
        Assert.Equal([ConfirmMethodKind.OwnFactor, ConfirmMethodKind.RecoveryCode], plainSignInOnly.Ways);
    }

    [Fact]
    public async Task WithTheirOwnFactorAProviderConfirmCountsOnlyWithItsTrustedSecondStep()
    {
        var context = Context(trust: Providers);
        IConfirmMethod[] methods = [new Fake(ConfirmMethodKind.OwnFactor, true), new Fake(ConfirmMethodKind.Provider, true)];
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete(methods, context, "entra", secondStep: true, Now)).Result);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete(methods, context, "ship", secondStep: false, Now)).Result);
        Assert.Null(context.Session.ConfirmedAt);
        Assert.Equal(ConfirmAnswerResult.Ok, (await Complete(methods, context, "ship", secondStep: true, Now)).Result);
    }

    [Fact]
    public async Task AnOwnFactorSetUpWhileTheProviderWindowWasOpenIsLookedAtWhenItCompletes()
    {
        var context = Context(trust: Providers);
        var own = new Fake(ConfirmMethodKind.OwnFactor, false);
        IConfirmMethod[] methods = [own, new Fake(ConfirmMethodKind.Provider, true)];
        Assert.False((await Offer(context, methods)).ProviderNeedsSecondStep);

        // Meanwhile, in another tab, they set up two-factor sign-in: a plain sign-in no longer does.
        own.Available = true;
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete(methods, context, "entra", secondStep: false, Now)).Result);
        Assert.Null(context.Session.ConfirmedAt);
        Assert.Equal(ConfirmAnswerResult.Ok, (await Complete(methods, context, "ship", secondStep: true, Now)).Result);
    }

    [Fact]
    public async Task AProviderConfirmNeedsAProviderOnOffer()
    {
        var context = Context(trust: Providers);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete([new Fake(ConfirmMethodKind.Password, true)], context, "ship", secondStep: true, Now)).Result);
    }

    [Fact]
    public async Task WhereASecondStepIsNeededOnlyWaysThatCountAreOffered()
    {
        var strong = Context(signedInAgo: TimeSpan.FromMinutes(1), trust: Providers with { Need = ConfirmNeed.SecondStep });
        var offer = await Offer(strong, new Fake(ConfirmMethodKind.Password, true), new Fake(ConfirmMethodKind.Provider, true));
        Assert.Equal([ConfirmMethodKind.Provider], offer.Ways);
        Assert.True(offer.ProviderNeedsSecondStep);
        Assert.Equal(ConfirmAnswerResult.Unavailable,
            (await Complete([new Fake(ConfirmMethodKind.Password, true), new Fake(ConfirmMethodKind.Provider, true)], strong, "entra", secondStep: false, Now)).Result);

        // Nothing that counts: refused, and a sign-in just now doesn't do either.
        var nothing = await Offer(strong with { Trust = new ConfirmTrust { Need = ConfirmNeed.SecondStep } },
            new Fake(ConfirmMethodKind.Password, true), new Fake(ConfirmMethodKind.Provider, true));
        Assert.Empty(nothing.Ways);
        Assert.False(nothing.RecentSignInCounts);
        Assert.True(nothing.Refused);
    }

    [Fact]
    public async Task WhereARecoveryCodeIsntAllowedItIsntOfferedAndDoesntPass()
    {
        var context = Context(trust: new ConfirmTrust { Need = ConfirmNeed.NoRecoveryCode });
        var recovery = new Fake(ConfirmMethodKind.RecoveryCode, true, right: "abcde-fghjk");
        var offer = await Offer(context, new Fake(ConfirmMethodKind.OwnFactor, true), recovery);
        Assert.Equal([ConfirmMethodKind.OwnFactor], offer.Ways);
        var forged = new ConfirmOffer([ConfirmMethodKind.RecoveryCode], false, false);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([recovery], forged, ConfirmMethodKind.RecoveryCode, context, "abcde-fghjk", Cancel)).Result);
        Assert.Equal(0, recovery.Checks);
    }

    [Fact]
    public async Task LinkingAndNewCodesNeverTakeARecoveryCodeEvenWhenTheAppLeavesOutNoRecoveryCode()
    {
        foreach (var asked in new[] { ConfirmFor.LinkSignIn, ConfirmFor.NewRecoveryCodes })
        {
            foreach (var need in new[] { ConfirmNeed.Any, ConfirmNeed.SecondStep })
            {
                var context = Context(trust: new ConfirmTrust { Need = need }) with { Asked = asked };
                var recovery = new Fake(ConfirmMethodKind.RecoveryCode, true, right: "abcde-fghjk");
                IConfirmMethod[] methods = [new Fake(ConfirmMethodKind.OwnFactor, true), recovery];

                // Not offered, and refused when asked for anyway, before the code is checked or used up.
                Assert.Equal([ConfirmMethodKind.OwnFactor], (await Offer(context, methods)).Ways);
                var forged = new ConfirmOffer([ConfirmMethodKind.RecoveryCode], false, false);
                Assert.Equal(ConfirmAnswerResult.Unavailable,
                    (await ConfirmMethods.AnswerAsync(methods, forged, ConfirmMethodKind.RecoveryCode, context, "abcde-fghjk", Cancel)).Result);
                Assert.Equal(0, recovery.Checks);

                // A method that says "recovery code" doesn't pass either.
                var saysRecovery = new SaysRecovery();
                var offer = await Offer(context, saysRecovery);
                Assert.Equal(ConfirmAnswerResult.Unavailable,
                    (await ConfirmMethods.AnswerAsync([saysRecovery], offer, ConfirmMethodKind.OwnFactor, context, "123456", Cancel)).Result);
                Assert.Null(context.Session.ConfirmedAt);

                // The app's own factor still does.
                var own = await ConfirmMethods.AnswerAsync(methods, await Offer(context, methods), ConfirmMethodKind.OwnFactor, context, "123456", Cancel);
                Assert.Equal(ConfirmAnswerResult.Ok, own.Result);
                Assert.Equal(asked, own.Fresh!.Asked);
            }
        }
    }

    [Fact]
    public async Task OtherPurposesStillTakeARecoveryCodeWhereTheNeedAllowsIt()
    {
        foreach (var asked in new[] { ConfirmFor.OwnAccount, ConfirmFor.Admin("People"), new ConfirmFor("app-own", null) })
        {
            var context = Context() with { Asked = asked };
            var recovery = new Fake(ConfirmMethodKind.RecoveryCode, true, right: "abcde-fghjk");
            IConfirmMethod[] methods = [new Fake(ConfirmMethodKind.OwnFactor, true), recovery];
            var offer = await Offer(context, methods);
            Assert.Equal([ConfirmMethodKind.OwnFactor, ConfirmMethodKind.RecoveryCode], offer.Ways);
            var answer = await ConfirmMethods.AnswerAsync(methods, offer, ConfirmMethodKind.RecoveryCode, context, "abcde-fghjk", Cancel);
            Assert.Equal(ConfirmAnswerResult.Ok, answer.Result);
            Assert.Equal(ConfirmWindow.ByRecoveryCode, answer.How);
        }
    }

    private sealed class SaysRecovery : IConfirmMethod
    {
        public ConfirmMethodKind Kind => ConfirmMethodKind.OwnFactor;

        public Task<bool> IsAvailableAsync(ConfirmContext context, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<ConfirmAnswer> CheckAsync(ConfirmContext context, string answer, CancellationToken cancellationToken) =>
            Task.FromResult(new ConfirmAnswer(ConfirmAnswerResult.Ok, ConfirmWindow.ByRecoveryCode));
    }

    [Fact]
    public async Task NewRecoveryCodesAndLinkingOfferWhatHomePortOffers()
    {
        var own = Context(trust: Providers) with { Asked = ConfirmFor.OwnAccount };
        IConfirmMethod[] all =
        [
            new Fake(ConfirmMethodKind.OwnFactor, true), new Fake(ConfirmMethodKind.RecoveryCode, true), new Fake(ConfirmMethodKind.Provider, true),
        ];

        // New recovery codes: no recovery code, and a trusted provider's second step still renews them.
        var renew = own with { Asked = ConfirmFor.NewRecoveryCodes };
        Assert.Equal([ConfirmMethodKind.OwnFactor, ConfirmMethodKind.Provider], (await Offer(renew, all)).Ways);
        Assert.Equal(ConfirmAnswerResult.Ok, (await Complete(all, renew, "ship", secondStep: true, Now)).Result);

        // Linking needs no recovery code too. A local account without a second factor links with its password, a SHIP or
        // Entra one at its provider.
        var link = own with { Asked = ConfirmFor.LinkSignIn };
        Assert.Equal([ConfirmMethodKind.Password], (await Offer(link, new Fake(ConfirmMethodKind.OwnFactor, false), new Fake(ConfirmMethodKind.Password, true),
            new Fake(ConfirmMethodKind.RecoveryCode, true))).Ways);
        Assert.Equal([ConfirmMethodKind.Provider], (await Offer(link, new Fake(ConfirmMethodKind.Provider, true))).Ways);
        Assert.Equal(ConfirmAnswerResult.Ok, (await Complete([new Fake(ConfirmMethodKind.Provider, true)], link, "entra", secondStep: false, Now)).Result);
    }

    [Fact]
    public async Task AWayTheMethodGetsWrongStillDoesntPass()
    {
        // A method that says "password" where a second step is needed.
        var context = Context(trust: new ConfirmTrust { Need = ConfirmNeed.SecondStep });
        var own = new WrongHow();
        var offer = await Offer(context, own);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.OwnFactor, context, "123456", Cancel)).Result);
        Assert.Null(context.Session.ConfirmedAt);
    }

    private sealed class WrongHow : IConfirmMethod
    {
        public ConfirmMethodKind Kind => ConfirmMethodKind.OwnFactor;

        public Task<bool> IsAvailableAsync(ConfirmContext context, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<ConfirmAnswer> CheckAsync(ConfirmContext context, string answer, CancellationToken cancellationToken) =>
            Task.FromResult(new ConfirmAnswer(ConfirmAnswerResult.Ok, ConfirmWindow.ByPassword));
    }

    [Fact]
    public async Task ALocalAccountWithNoFactorConfirmsWithItsPassword()
    {
        var offer = await Offer(Context(), new Fake(ConfirmMethodKind.OwnFactor, false), new Fake(ConfirmMethodKind.Password, true));
        Assert.Equal([ConfirmMethodKind.Password], offer.Ways);
    }

    [Fact]
    public async Task RecoveryCodesWorkWithoutAnyOtherFactorAtHand()
    {
        var offer = await Offer(Context(), new Fake(ConfirmMethodKind.OwnFactor, false), new Fake(ConfirmMethodKind.RecoveryCode, true));
        Assert.Equal([ConfirmMethodKind.RecoveryCode], offer.Ways);
    }

    [Fact]
    public async Task AProviderAccountConfirmsAtTheProvider()
    {
        var offer = await Offer(Context(signedInAgo: TimeSpan.FromMinutes(1), trust: Providers), new Fake(ConfirmMethodKind.Provider, true));
        Assert.Equal([ConfirmMethodKind.Provider], offer.Ways);
        // A provider that can force a fresh sign-in leaves no room for the fallback.
        Assert.False(offer.RecentSignInCounts);
    }

    [Fact]
    public async Task WithNothingElseASignInInTheLast10MinutesCountsAtTheTopLevel()
    {
        Assert.True((await Offer(Context(signedInAgo: TimeSpan.FromMinutes(9)))).RecentSignInCounts);
        var late = await Offer(Context(signedInAgo: TimeSpan.FromMinutes(10)));
        Assert.False(late.RecentSignInCounts);
        Assert.True(late.Refused);
        // A session "created" far ahead of the clock isn't recent.
        Assert.False((await Offer(Context(signedInAgo: TimeSpan.FromMinutes(-30)))).RecentSignInCounts);
    }

    [Theory]
    [InlineData(ConfirmFrame.FramedUnproven)]
    [InlineData(ConfirmFrame.FramedVisible)]
    public async Task FramedTheFallbackNeverCountsAndTheAppOpensAtTheTopLevel(ConfirmFrame frame)
    {
        var offer = await Offer(Context(frame, TimeSpan.FromMinutes(1)));
        Assert.False(offer.RecentSignInCounts);
        Assert.True(offer.OpenAtTopLevel);
        Assert.False(offer.Refused);
    }

    [Fact]
    public async Task FramedTheAppsOwnFactorWorksAsUsual()
    {
        var offer = await Offer(Context(ConfirmFrame.FramedUnproven), new Fake(ConfirmMethodKind.OwnFactor, true));
        Assert.Equal([ConfirmMethodKind.OwnFactor], offer.Ways);
        Assert.False(offer.OpenAtTopLevel);
    }

    [Fact]
    public async Task ARightAnswerStartsTheWindowAndCountsOnceForTheAction()
    {
        var context = Context();
        var own = new Fake(ConfirmMethodKind.OwnFactor, true);
        var offer = await Offer(context, own);

        Assert.Equal(ConfirmAnswerResult.Wrong, (await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.OwnFactor, context, "000000", Cancel)).Result);
        Assert.Null(context.Session.ConfirmedAt);

        var answer = await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.OwnFactor, context, "123456", Cancel);
        Assert.Equal(ConfirmAnswerResult.Ok, answer.Result);
        Assert.Equal(ConfirmWindow.ByCode, answer.How);
        Assert.Equal(new ConfirmWindowState(ConfirmWindow.ByCode, Now), ConfirmWindow.Read(context.Session, context.User));
        Assert.True(answer.Fresh!.HoldsFor(context.User, context.Session, ConfirmFor.Admin("People"), Now, ConfirmFrame.TopLevel));
    }

    [Fact]
    public async Task OnlyAWayOnOfferIsChecked()
    {
        var context = Context();
        var own = new Fake(ConfirmMethodKind.OwnFactor, true);
        var password = new Fake(ConfirmMethodKind.Password, true, right: "secret");
        var offer = await Offer(context, own, password);

        // The password is the weaker way: with a factor set up, it's never checked.
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own, password], offer, ConfirmMethodKind.Password, context, "secret", Cancel)).Result);
        var forged = new ConfirmOffer([ConfirmMethodKind.Password], false, false);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own, password], forged, ConfirmMethodKind.Password, context, "secret", Cancel)).Result);
        Assert.Equal(0, password.Checks);

        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.Provider, context, "x", Cancel)).Result);
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.OwnFactor, context, " ", Cancel)).Result);
    }

    [Fact]
    public async Task AWayThatWentAwaySinceTheOfferIsntChecked()
    {
        var context = Context();
        var own = new Fake(ConfirmMethodKind.OwnFactor, true);
        var offer = await Offer(context, own);
        own.Available = false;
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await ConfirmMethods.AnswerAsync([own], offer, ConfirmMethodKind.OwnFactor, context, "123456", Cancel)).Result);
        Assert.Equal(0, own.Checks);
    }

    [Fact]
    public void AProviderSignInCountsOnlyForTheAccountsOwnIdentityAndAfterTheConfirmStarted()
    {
        var started = Now.AddMinutes(-1);
        Assert.True(ProviderConfirm.Accepts("sub-1", "sub-1", Now, started, Now));
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-2", Now, started, Now));
        Assert.False(ProviderConfirm.Accepts("sub-1", "SUB-1", Now, started, Now));
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-1", started, started, Now));
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-1", null, started, Now));
        Assert.False(ProviderConfirm.Accepts("", "", Now, started, Now));
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    [InlineData(3600, false)]
    public void AnAuthTimeMoreThan60SecondsAheadCountsAsNoTime(int secondsAhead, bool accepted)
    {
        var started = Now.AddMinutes(-1);
        Assert.Equal(accepted, ProviderConfirm.Accepts("sub-1", "sub-1", Now.AddSeconds(secondsAhead), started, Now));
    }

    [Fact]
    public void TheSkewNeverGoesPast60Seconds()
    {
        var started = Now.AddMinutes(-1);
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-1", Now.AddSeconds(61), started, Now, TimeSpan.FromHours(1)));
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-1", Now.AddSeconds(61), started, Now, TimeSpan.FromSeconds(-5)));
        Assert.False(ProviderConfirm.Accepts("sub-1", "sub-1", Now.AddSeconds(11), started, Now, TimeSpan.FromSeconds(10)));
        Assert.True(ProviderConfirm.Accepts("sub-1", "sub-1", Now.AddSeconds(10), started, Now, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task AProviderConfirmStartsTheWindowAtItsAuthTime()
    {
        var context = Context(trust: Providers);
        IConfirmMethod[] offer = [new Fake(ConfirmMethodKind.Provider, true)];
        var answer = await Complete(offer, context, "ship", secondStep: true, Now.AddSeconds(-20));
        Assert.Equal("mfa:ship", answer.How);
        Assert.Equal(Now.AddSeconds(-20), context.Session.ConfirmedAt);
        Assert.Equal(ConfirmFor.Admin("People"), answer.Fresh!.Asked);
        Assert.Equal("sso:entra", (await Complete(offer, Context(trust: Providers), "entra", secondStep: false, Now)).How);
        // An auth_time far ahead is no time.
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete(offer, Context(trust: Providers), "ship", secondStep: true, Now.AddSeconds(61))).Result);
        // A provider the app doesn't list counts for nothing.
        Assert.Equal(ConfirmAnswerResult.Unavailable, (await Complete(offer, Context(trust: Providers), "google", secondStep: true, Now)).Result);
    }

    [Fact]
    public void RecoveryCodesAreTenRandomCodesStoredHashed()
    {
        var codes = RecoveryCodes.New();
        Assert.Equal(10, codes.Count);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.All(codes, code => Assert.Matches("^[a-hj-km-np-z2-9]{5}-[a-hj-km-np-z2-9]{5}$", code));

        var stored = RecoveryCodes.Hash(codes);
        Assert.Equal(10, RecoveryCodes.Left(stored));
        Assert.All(codes, code => Assert.DoesNotContain(code, stored, StringComparison.Ordinal));
        Assert.Matches("^([0-9a-f]{64} ){9}[0-9a-f]{64}$", stored);
    }

    [Fact]
    public void ARecoveryCodeIsUsedOnce()
    {
        var codes = RecoveryCodes.New();
        var stored = RecoveryCodes.Hash(codes);
        var left = RecoveryCodes.Use(stored, " " + codes[3].ToUpperInvariant() + " ");
        Assert.Equal(9, RecoveryCodes.Left(left));
        Assert.Null(RecoveryCodes.Use(left, codes[3]));
        Assert.Null(RecoveryCodes.Use(stored, "aaaaa-aaaaa"));
        Assert.Null(RecoveryCodes.Use(stored, "123456"));
        Assert.Null(RecoveryCodes.Use(null, codes[0]));
        Assert.True(RecoveryCodes.LooksLike(codes[0]));
        Assert.False(RecoveryCodes.LooksLike("123456"));
    }

    [Fact]
    public void ARecoveryCodeHashIsHomePortsFormat()
    {
        var expected = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("k3m9q-7xw2p"u8));
        Assert.Equal(expected, RecoveryCodes.Hash(["k3m9q-7xw2p"]));
    }

    [Fact]
    public async Task ARecoveryCodeConfirmsOnceAgainstTheDatabase()
    {
        using var temp = new TempDatabase();
        await using (var seed = await temp.CreateAsync(Cancel))
        {
            var seeded = new User { Id = 7, Username = "admin", GroupId = GroupLevels.Admin };
            seed.Users.Add(seeded);
            await seed.SaveChangesAsync(Cancel);
        }

        await using var db = temp.Open();
        var user = await db.Users.SingleAsync(Cancel);
        var codes = RecoveryCodes.Renew(user);
        await db.SaveChangesAsync(Cancel);

        var context = Context() with { User = user };
        var method = new RecoveryCodeMethod(db);
        var offer = await ConfirmMethods.OfferAsync([method], context, Cancel);
        Assert.Equal([ConfirmMethodKind.RecoveryCode], offer.Ways);

        var answer = await ConfirmMethods.AnswerAsync([method], offer, ConfirmMethodKind.RecoveryCode, context, codes[0], Cancel);
        Assert.Equal(ConfirmAnswerResult.Ok, answer.Result);
        Assert.Equal(ConfirmWindow.ByRecoveryCode, answer.How);
        Assert.Equal(ConfirmAnswerResult.Wrong, (await ConfirmMethods.AnswerAsync([method], offer, ConfirmMethodKind.RecoveryCode, context, codes[0], Cancel)).Result);

        // The tracked account matches the database, so a later save doesn't put the used code back.
        await db.SaveChangesAsync(Cancel);
        await using var check = temp.Open();
        Assert.Equal(9, RecoveryCodes.Left(await check.Users.Select(u => u.TotpRecoveryCodes).SingleAsync(Cancel)));
    }

    [Fact]
    public async Task TwoRequestsCantBothUseTheSameRecoveryCode()
    {
        using var temp = new TempDatabase();
        IReadOnlyList<string> codes;
        await using (var seed = await temp.CreateAsync(Cancel))
        {
            var user = new User { Id = 7, Username = "admin" };
            codes = RecoveryCodes.Renew(user);
            seed.Users.Add(user);
            await seed.SaveChangesAsync(Cancel);
        }

        await using var first = temp.Open();
        await using var second = temp.Open();
        var one = await first.Users.SingleAsync(Cancel);
        var two = await second.Users.SingleAsync(Cancel);
        Assert.True(await RecoveryCodes.ConsumeAsync(first, one, codes[1], one.SecurityStamp, Cancel));
        Assert.False(await RecoveryCodes.ConsumeAsync(second, two, codes[1], two.SecurityStamp, Cancel));
        // The other codes still work for the second one, which read the new list.
        Assert.True(await RecoveryCodes.ConsumeAsync(second, two, codes[2], two.SecurityStamp, Cancel));
    }

    [Fact]
    public async Task ARecoveryCodeDoesntWorkAfterTheStampChanged()
    {
        using var temp = new TempDatabase();
        await using var db = await temp.CreateAsync(Cancel);
        var user = new User { Id = 7, Username = "admin" };
        var codes = RecoveryCodes.Renew(user);
        db.Users.Add(user);
        await db.SaveChangesAsync(Cancel);
        var before = user.SecurityStamp;
        user.RotateSecurityStamp();
        await db.SaveChangesAsync(Cancel);
        Assert.False(await RecoveryCodes.ConsumeAsync(db, user, codes[0], before, Cancel));
    }
}
