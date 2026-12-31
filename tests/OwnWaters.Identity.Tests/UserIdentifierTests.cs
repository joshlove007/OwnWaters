using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Tests;

/// <summary>
/// <see cref="UserIdentifier"/> kept in step on every save and brought in line at startup. Ported from HomePort's
/// DatabaseTests.
/// </summary>
public sealed class UserIdentifierTests
{
    [Fact]
    public async Task Account_identifiers_are_indexed_as_they_change_and_filled_for_accounts_from_before()
    {
        var cancel = TestContext.Current.CancellationToken;
        using var temp = new TempDatabase();
        {
            var options = temp.Options;
            await using var db = await temp.CreateAsync(cancel);

            var user = new User { Username = "Élodie", Email = "ELODIE@Example.test", OtherEmails = "home@example.test\nwork@example.test" };
            db.Users.Add(user);
            await db.SaveChangesAsync(cancel);
            Assert.Equal(
                ["email:elodie@example.test", "other:home@example.test", "other:work@example.test", "username:élodie"],
                await KeysAsync(db, user.Id));

            user.Email = null;
            user.PrincipalName = "elodie@corp.example.test";
            user.OtherEmails = "home@example.test";
            await db.SaveChangesAsync(cancel);
            Assert.Equal(["other:home@example.test", "principal:elodie@corp.example.test", "username:élodie"], await KeysAsync(db, user.Id));

            db.Users.Remove(user);
            await db.SaveChangesAsync(cancel);
            Assert.False(await db.UserIdentifiers.AnyAsync(cancel));

            // Two pages hold the same account and each changes a different identifier: neither undoes the other's.
            var shared = new User { Username = "Carol", Email = "carol@example.test" };
            db.Users.Add(shared);
            await db.SaveChangesAsync(cancel);
            await using (var first = new TestDb(options))
            await using (var second = new TestDb(options))
            {
                var inFirst = await first.Users.SingleAsync(u => u.Id == shared.Id, cancel);
                var inSecond = await second.Users.SingleAsync(u => u.Id == shared.Id, cancel);
                inFirst.Email = "carol@new.example.test";
                await first.SaveChangesAsync(cancel);
                inSecond.PrincipalName = "carol@corp.example.test";
                await second.SaveChangesAsync(cancel);
            }

            Assert.Equal(["email:carol@new.example.test", "principal:carol@corp.example.test", "username:carol"], await KeysAsync(db, shared.Id));

            // A save that fails (a user name taken) leaves nothing behind for the retry with another name.
            db.Users.Add(new User { Username = "Dave" });
            await db.SaveChangesAsync(cancel);
            var renamed = await db.Users.SingleAsync(u => u.Id == shared.Id, cancel);
            renamed.Username = "dave";
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(cancel));
            renamed.Username = "Caroline";
            await db.SaveChangesAsync(cancel);
            Assert.Equal(["email:carol@new.example.test", "principal:carol@corp.example.test", "username:caroline"], await KeysAsync(db, shared.Id));
            db.Users.RemoveRange(await db.Users.ToListAsync(cancel));
            await db.SaveChangesAsync(cancel);

            // Accounts saved before the table existed (here: written around the model) get theirs at startup, once.
            await db.Database.OpenConnectionAsync(cancel);
            await InsertAsync(db.Database.GetDbConnection(), "Users", new() { ["Id"] = 7, ["Username"] = "Bob", ["Email"] = " BOB@example.test " }, cancel);
            Assert.Equal(2, await UserIdentifier.FillAsync(db, cancel));
            Assert.Equal(0, await UserIdentifier.FillAsync(db, cancel));
            Assert.Equal(["email:bob@example.test", "username:bob"], await KeysAsync(db, 7));

            // Keys an earlier version made are brought in line at startup, with the one it looks for kept; the accounts
            // don't change, also when two now have the same key.
            await InsertAsync(db.Database.GetDbConnection(), "Users", new() { ["Id"] = 8, ["Username"] = "Zoe\u0308" }, cancel);
            await InsertAsync(db.Database.GetDbConnection(), "Users", new() { ["Id"] = 9, ["Username"] = "Zo\u00eb" }, cancel);
            db.ChangeTracker.Clear();
            db.UserIdentifiers.AddRange(
                new UserIdentifier { UserId = 8, Kind = "username", Key = "zoe\u0308" },
                new UserIdentifier { UserId = 9, Kind = "username", Key = "zo\u00eb" },
                new UserIdentifier { UserId = 9, Kind = "email", Key = "gone@example.test" });
            await db.SaveChangesAsync(cancel);
            db.ChangeTracker.Clear();
            Assert.Equal(1, await UserIdentifier.FillAsync(db, cancel));
            Assert.Equal(0, await UserIdentifier.FillAsync(db, cancel));
            Assert.Equal(["username:zoe\u0308", "username:zo\u00eb"], await KeysAsync(db, 8));
            Assert.Equal(["username:zo\u00eb"], await KeysAsync(db, 9));
            Assert.Equal(["Zoe\u0308", "Zo\u00eb"], await db.Users.Where(u => u.Id > 7).OrderBy(u => u.Id).Select(u => u.Username).ToListAsync(cancel));

            // A save keeps both keys too.
            var chloe = new User { Username = "Chloe\u0308" };
            db.Users.Add(chloe);
            await db.SaveChangesAsync(cancel);
            Assert.Equal(["username:chloe\u0308", "username:chlo\u00eb"], await KeysAsync(db, chloe.Id));
        }

        static async Task<List<string>> KeysAsync(TestDb db, int userId) =>
            [.. (await db.UserIdentifiers.AsNoTracking().Where(row => row.UserId == userId).ToListAsync()).Select(row => $"{row.Kind}:{row.Key}").Order(StringComparer.Ordinal)];
    }

    /// <summary>Inserts a row as an older schema had it: the given values, and 0 in every other required column.</summary>
    internal static async Task InsertAsync(System.Data.Common.DbConnection connection, string table, Dictionary<string, object?> values, CancellationToken cancel)
    {
        var columns = new List<string>(values.Keys);
        await using (var info = connection.CreateCommand())
        {
            info.CommandText = $"SELECT name FROM pragma_table_info('{table}') WHERE \"notnull\" = 1 AND dflt_value IS NULL AND pk = 0";
            await using var reader = await info.ExecuteReaderAsync(cancel);
            while (await reader.ReadAsync(cancel))
            {
                if (!values.ContainsKey(reader.GetString(0)))
                {
                    columns.Add(reader.GetString(0));
                }
            }
        }

        await using var insert = connection.CreateCommand();
        insert.CommandText = $"INSERT INTO \"{table}\" ({string.Join(", ", columns.Select(c => $"\"{c}\""))}) VALUES ({string.Join(", ", columns.Select((_, i) => $"@p{i}"))})";
        for (var i = 0; i < columns.Count; i++)
        {
            var parameter = insert.CreateParameter();
            parameter.ParameterName = $"@p{i}";
            parameter.Value = values.TryGetValue(columns[i], out var value) ? value ?? DBNull.Value : 0;
            insert.Parameters.Add(parameter);
        }

        await insert.ExecuteNonQueryAsync(cancel);
    }
}
