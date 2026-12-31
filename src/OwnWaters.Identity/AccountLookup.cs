using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity;

/// <summary>
/// Finding accounts by a name or address through <see cref="UserIdentifier"/>: for a password sign-in, for "this name is
/// taken", for whom to email, and the accounts an Admin should look at because they share a key. The lookups of HomePort's
/// <c>UserIdentity</c>; its managed-fields part moves with the identity sync later.
/// </summary>
public static class AccountLookup
{
    /// <summary>
    /// The account a password sign-in means by <paramref name="name"/> (already normalised): the one with that user
    /// name, else the only one with it as user name, principal name or primary email under <see cref="Key"/>.
    /// Several such accounts mean none, so the sign-in fails like an unknown name. Other email addresses are only where
    /// mail is delivered, never a sign-in name.
    /// </summary>
    public static async Task<User?> FindForSignInAsync(IIdentityDb db, string name, CancellationToken cancellationToken)
    {
        if (name.Length == 0)
        {
            return null;
        }

        // The user name column is unique (ignoring ASCII case), so this finds at most one account.
        if (await db.Users.FirstOrDefaultAsync(u => u.Username == name, cancellationToken) is { } byName)
        {
            return byName;
        }

        var ids = await HoldersAsync(db, name, 2, cancellationToken);
        if (ids.Count > 1)
        {
            // Accounts can have names or addresses that only differ in how an accent is written (é as one character, or
            // e and an accent; see WrittenDifferentlyAsync): the one written like this then.
            var written = UserIdentifier.AsWritten(name);
            var named = await NamesAsync(db, Key(name), cancellationToken);
            ids = [.. named.Where(account => account.Names.Any(other => UserIdentifier.AsWritten(other) == written)).Select(account => account.Id)];
        }

        return ids.Count == 1 ? await db.Users.FirstOrDefaultAsync(u => u.Id == ids[0], cancellationToken) : null;
    }

    /// <summary>
    /// The id of another account (not <paramref name="exceptUserId"/>) that already has <paramref name="value"/> as its
    /// user name, principal name or primary email, compared under <see cref="Key"/>, or null. Other email addresses
    /// don't count: any number of accounts may list one, and they never keep it from anyone.
    /// </summary>
    public static async Task<int?> TakenByAsync(IIdentityDb db, string value, int exceptUserId, CancellationToken cancellationToken)
    {
        var key = Key(value);
        return await db.UserIdentifiers.AsNoTracking()
            .Where(row => row.Key == key && row.Kind != UserIdentifier.OtherEmailKind && row.UserId != exceptUserId)
            .OrderBy(row => row.UserId)
            .Select(row => (int?)row.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// The ids (lowest first, at most <paramref name="max"/>) of every account with <paramref name="value"/> as its user
    /// name, principal name or primary email, compared under <see cref="Key"/>. Imports can repeat a value, so there may
    /// be several.
    /// </summary>
    public static async Task<List<int>> HoldersAsync(IIdentityDb db, string value, int max, CancellationToken cancellationToken)
    {
        var key = Key(value);
        return await db.UserIdentifiers.AsNoTracking()
            .Where(row => row.Key == key && row.Kind != UserIdentifier.OtherEmailKind)
            .Select(row => row.UserId)
            .Distinct()
            .OrderBy(id => id)
            .Take(max)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The accounts that share a name or address with another one under <see cref="Key"/> but don't write it the same way,
    /// a set for each. Accounts from an earlier version can, and imported ones, whose addresses an import doesn't compare
    /// with each other.
    /// </summary>
    public static async Task<List<List<(int Id, string Username)>>> WrittenDifferentlyAsync(IIdentityDb db, CancellationToken cancellationToken)
    {
        var shared = db.UserIdentifiers.AsNoTracking().Where(row => row.Kind != UserIdentifier.OtherEmailKind)
            .GroupBy(row => row.Key).Where(rows => rows.Select(row => row.UserId).Distinct().Count() > 1).Select(rows => rows.Key);
        var found = new List<List<(int Id, string Username)>>();
        foreach (var key in await shared.OrderBy(key => key).ToListAsync(cancellationToken))
        {
            var named = await NamesAsync(db, key, cancellationToken);
            if (named.SelectMany(account => account.Names.Where(name => Key(name) == key)).Select(UserIdentifier.AsWritten).Distinct(StringComparer.Ordinal).Count() > 1)
            {
                var users = named.Select(account => (account.Id, account.Names[0])).ToList();
                if (!found.Any(set => set.SequenceEqual(users)))
                {
                    found.Add(users);
                }
            }
        }

        return found;
    }

    /// <summary>The user name of every account with <paramref name="key"/>, then their principal name and primary email if they have them; lowest id first.</summary>
    private static async Task<List<(int Id, List<string> Names)>> NamesAsync(IIdentityDb db, string key, CancellationToken cancellationToken) =>
        [.. (await db.Users.AsNoTracking()
            .Where(u => db.UserIdentifiers.Any(row => row.UserId == u.Id && row.Key == key && row.Kind != UserIdentifier.OtherEmailKind))
            .OrderBy(u => u.Id).Select(u => new { u.Id, u.Username, u.PrincipalName, u.Email }).ToListAsync(cancellationToken))
            .Select(u => (u.Id, new[] { u.Username, u.PrincipalName, u.Email }.OfType<string>().ToList()))];

    /// <summary>
    /// The ids (lowest first, at most <paramref name="max"/>, none of <paramref name="except"/>) of accounts that list
    /// <paramref name="value"/> as an other email address. Only for finding whom to email, never for signing in or linking.
    /// </summary>
    public static async Task<List<int>> ListingAsync(IIdentityDb db, string value, IReadOnlyCollection<int> except, int max, CancellationToken cancellationToken)
    {
        var key = Key(value);
        return await db.UserIdentifiers.AsNoTracking()
            .Where(row => row.Key == key && row.Kind == UserIdentifier.OtherEmailKind && !except.Contains(row.UserId))
            .Select(row => row.UserId)
            .Distinct()
            .OrderBy(id => id)
            .Take(max)
            .ToListAsync(cancellationToken);
    }

    /// <summary>How identifiers compare (<see cref="UserIdentifier.KeyOf"/>): trimmed, Unicode NFC, lower-cased.</summary>
    public static string Key(string value) => UserIdentifier.KeyOf(value);
}
