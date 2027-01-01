using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Confirm;

/// <summary>
/// Two-factor recovery codes: ten random codes like <c>k3m9q-7xw2p</c>, shown once, stored as SHA-256 hashes in
/// <see cref="User.TotpRecoveryCodes"/>, each used once. Copied from HomePort's <c>Totp</c> and <c>PasswordSignIn</c>
/// (HomePort #355), in the format HomePort stores today.
/// </summary>
public static class RecoveryCodes
{
    public const int Count = 10;

    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>Ten new codes. Only their hashes are stored (<see cref="Hash"/>), so what's returned is the only chance to show them.</summary>
    public static IReadOnlyList<string> New() =>
        [.. Enumerable.Range(0, Count).Select(_ => RandomNumberGenerator.GetString(Alphabet, 5) + "-" + RandomNumberGenerator.GetString(Alphabet, 5))];

    /// <summary>What's stored for a set of codes: their SHA-256 hashes, space separated. The codes are random, so no salt is needed.</summary>
    public static string Hash(IEnumerable<string> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        return string.Join(' ', codes.Select(code => HashOne(Normalize(code) ?? throw new ArgumentException("Not a recovery code.", nameof(codes)))));
    }

    /// <summary>
    /// Replaces <paramref name="user"/>'s codes with ten new ones; the old ones stop working once the app saves. The app
    /// audits it and tells the owner.
    /// </summary>
    public static IReadOnlyList<string> Renew(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        var codes = New();
        user.TotpRecoveryCodes = Hash(codes);
        return codes;
    }

    /// <summary>Whether <paramref name="code"/> can only be a recovery code: one from an authenticator app is digits.</summary>
    public static bool LooksLike(string? code) => code is not null && code.Any(char.IsAsciiLetter);

    /// <summary>How many codes are left in what's stored.</summary>
    public static int Left(string? stored) => stored?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length ?? 0;

    /// <summary>If <paramref name="code"/> is one of the stored codes, the stored list without it; otherwise null.</summary>
    public static string? Use(string? stored, string? code)
    {
        if (string.IsNullOrEmpty(stored) || Normalize(code) is not { } normalized)
        {
            return null;
        }

        var hash = Encoding.ASCII.GetBytes(HashOne(normalized));
        var remaining = stored.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var index = remaining.FindIndex(h => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(h), hash));
        if (index < 0)
        {
            return null;
        }

        remaining.RemoveAt(index);
        return string.Join(' ', remaining);
    }

    /// <summary>
    /// Uses <paramref name="code"/> up in the database, once: two requests with the same code can't both succeed. Only
    /// while the account's security stamp is still <paramref name="expectedStamp"/>. The app limits wrong tries, together
    /// with its own second factor's.
    /// </summary>
    public static async Task<bool> ConsumeAsync(IIdentityDb db, User user, string? code, string expectedStamp, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(user);
        var stored = user.TotpRecoveryCodes;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (Use(stored, code) is not { } remaining)
            {
                return false;
            }

            // access-checked: only removes a used recovery code; nobody's access grows or ends.
            var changed = await db.Users
                .Where(u => u.Id == user.Id && u.SecurityStamp == expectedStamp && u.TotpRecoveryCodes == stored)
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.TotpRecoveryCodes, remaining), cancellationToken);
            if (changed == 1)
            {
                Sync(db, user, remaining);
                return true;
            }

            // Another request changed them meanwhile: read again, and the same code is then gone.
            stored = await db.Users.AsNoTracking().Where(u => u.Id == user.Id && u.SecurityStamp == expectedStamp)
                .Select(u => u.TotpRecoveryCodes).FirstOrDefaultAsync(cancellationToken);
            Sync(db, user, stored);
        }

        return false;
    }

    // ExecuteUpdate bypasses the change tracker: tell it the database has this value already.
    private static void Sync(IIdentityDb db, User user, string? value)
    {
        var entry = db.ChangeTracker.Entries<User>().FirstOrDefault(e => ReferenceEquals(e.Entity, user));
        if (entry is null)
        {
            user.TotpRecoveryCodes = value;
            return;
        }

        var property = entry.Property(u => u.TotpRecoveryCodes);
        property.CurrentValue = value;
        property.OriginalValue = value;
        property.IsModified = false;
    }

    // Trimmed and lower case, five characters, a dash and five more; null for anything else.
    private static string? Normalize(string? code) =>
        code?.Trim().ToLowerInvariant() is { Length: 11 } normalized && normalized[5] == '-' ? normalized : null;

    private static string HashOne(string normalized) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
}
