using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Tests;

/// <summary>Finding accounts by name or address, and the ones that share a key.</summary>
public sealed class AccountLookupTests
{
    private static async Task<TestDb> SeedAsync(TempDatabase temp, CancellationToken cancel)
    {
        var db = await temp.CreateAsync(cancel);
        db.Users.AddRange(
            new User { Id = 1, Username = "ann", Email = "ann@example.test", PrincipalName = "ann@corp.example.test" },
            new User { Id = 2, Username = "bob", Email = "shared@example.test", OtherEmails = "ann@example.test" },
            new User { Id = 3, Username = "carl", Email = "Shared@Example.test" },
            // The same name written two ways: é as one character, and e with a combining accent.
            new User { Id = 4, Username = "Ren\u00e9e" },
            new User { Id = 5, Username = "jo", Email = "Rene\u0301e" });
        await db.SaveChangesAsync(cancel);
        return db;
    }

    [Fact]
    public async Task A_sign_in_name_is_a_user_name_principal_name_or_primary_email_never_another_address()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await SeedAsync(temp, cancel);

        Assert.Equal(1, (await AccountLookup.FindForSignInAsync(db, "ANN", cancel))?.Id);
        Assert.Equal(1, (await AccountLookup.FindForSignInAsync(db, "ann@corp.example.test", cancel))?.Id);
        Assert.Equal(1, (await AccountLookup.FindForSignInAsync(db, "ann@example.test", cancel))?.Id);
        Assert.Null(await AccountLookup.FindForSignInAsync(db, "", cancel));
    }

    [Fact]
    public async Task Two_accounts_with_one_key_mean_none_for_sign_in_and_both_are_kept()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await SeedAsync(temp, cancel);

        Assert.Null(await AccountLookup.FindForSignInAsync(db, "shared@example.test", cancel));
        Assert.Equal([2, 3], await AccountLookup.HoldersAsync(db, " SHARED@example.test ", 10, cancel));
        Assert.Equal(5, await db.Users.CountAsync(cancel));
    }

    [Fact]
    public async Task An_accent_written_two_ways_is_one_key_and_the_spelling_typed_picks_the_account()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await SeedAsync(temp, cancel);

        Assert.Equal(4, (await AccountLookup.FindForSignInAsync(db, "Ren\u00e9e", cancel))?.Id);
        Assert.Equal(5, (await AccountLookup.FindForSignInAsync(db, "Rene\u0301e", cancel))?.Id);
        Assert.Equal(4, await AccountLookup.TakenByAsync(db, "RENE\u0301E", exceptUserId: 5, cancel));
    }

    [Fact]
    public async Task Admins_see_the_accounts_that_share_a_key_written_differently()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await SeedAsync(temp, cancel);

        var sets = await AccountLookup.WrittenDifferentlyAsync(db, cancel);

        // Bob and Carl write theirs the same way apart from ASCII case, which isn't a different spelling.
        var set = Assert.Single(sets);
        Assert.Equal([(4, "Ren\u00e9e"), (5, "jo")], set);
    }

    [Fact]
    public async Task Other_addresses_never_take_a_name_but_say_whom_to_email()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        await using var db = await SeedAsync(temp, cancel);

        Assert.Equal(1, await AccountLookup.TakenByAsync(db, "ann@example.test", exceptUserId: 0, cancel));
        Assert.Null(await AccountLookup.TakenByAsync(db, "ann@example.test", exceptUserId: 1, cancel));
        Assert.Equal([2], await AccountLookup.ListingAsync(db, "ANN@example.test", [], 10, cancel));
        Assert.Empty(await AccountLookup.ListingAsync(db, "ann@example.test", [2], 10, cancel));
    }
}
