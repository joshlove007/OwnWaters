using OwnWaters.Testing;

namespace OwnWaters.Identity.Tests;

/// <summary>Every bulk write says so to <see cref="AccessGeneration"/>, or says why it needn't. The scan fails closed.</summary>
public sealed class BulkUpdateScanTests
{
    private static List<int> Scan(string body) => BulkUpdateScan.FindIn($$"""
        class C
        {
            async Task M(Db db, CancellationToken ct)
            {
        {{body}}
            }
        }
        """).Select(line => line - 4).ToList();

    [Fact]
    public void The_library_has_no_bulk_write_that_leaves_access_cached()
    {
        var src = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src"));
        Assert.True(Directory.Exists(Path.Combine(src, "OwnWaters.Identity")), src);

        Assert.Empty(BulkUpdateScan.Find(src));
    }

    [Fact]
    public void A_bulk_write_followed_by_access_changed_in_the_same_block_passes() =>
        Assert.Empty(Scan("""
            await db.Sessions.Where(s => s.UserId == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.Revoked, true), ct);
            var count = 1;
            db.AccessHooks.AccessChanged(db);
            """));

    [Fact]
    public void A_query_over_many_lines_is_still_found() =>
        Assert.Equal([1], Scan("await db\n    .Users\n    .Where(u => true)\n    .Where(u => true)\n    .Where(u => true)\n    .Where(u => true)\n    .Where(u => true)\n    .Where(u => true)\n    .Where(u => true)\n    .ExecuteDeleteAsync(ct);"));

    [Fact]
    public void Any_table_any_alias_and_set_of_t_is_found()
    {
        Assert.Single(Scan("var people = db.Users;\nawait people.ExecuteDeleteAsync(ct);"));
        Assert.Single(Scan("await db.Set<User>().ExecuteDeleteAsync(ct);"));
        Assert.Single(Scan("await db.Tabs.ExecuteDeleteAsync(ct);"));
    }

    [Fact]
    public void Static_calls_and_raw_sql_are_found()
    {
        Assert.Single(Scan("RelationalQueryableExtensions.ExecuteDelete(db.Sessions);"));
        Assert.Single(Scan("await db.Database.ExecuteSqlRawAsync(\"DELETE FROM Sessions\", ct);"));
        Assert.Single(Scan("await db.Database.ExecuteSqlAsync($\"UPDATE Users SET Disabled = 1\", ct);"));
        Assert.Single(Scan("db.Database.ExecuteSqlInterpolated($\"UPDATE Users SET Disabled = 1\");"));
    }

    [Fact]
    public void A_bulk_write_in_a_block_lambda_needs_access_changed_inside_that_lambda()
    {
        Assert.Single(Scan("""
            await Task.Run(async () =>
            {
                await db.Users.ExecuteDeleteAsync(ct);
            });
            db.AccessHooks.AccessChanged(db);
            """));
        Assert.Empty(Scan("""
            await Task.Run(async () =>
            {
                await db.Users.ExecuteDeleteAsync(ct);
                db.AccessHooks.AccessChanged(db);
            });
            """));
    }

    [Fact]
    public void Access_changed_in_a_comment_a_string_or_another_block_does_not_count()
    {
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\n// db.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nvar text = \"AccessChanged(db)\";"));
        Assert.Single(Scan("db.AccessHooks.AccessChanged(db);\nawait db.Users.ExecuteDeleteAsync(ct);"));
        Assert.Single(Scan("if (true)\n{\n    await db.Users.ExecuteDeleteAsync(ct);\n}\ndb.AccessHooks.AccessChanged(db);"));
    }

    [Fact]
    public void An_expression_bodied_member_has_nowhere_for_access_changed_to_follow() =>
        Assert.Single(BulkUpdateScan.FindIn("class C { Task M(Db db) => db.Users.ExecuteDeleteAsync(); }"));

    [Fact]
    public void A_marker_with_a_reason_passes_on_purpose_and_one_without_a_reason_does_not()
    {
        Assert.Empty(Scan("await db.Tabs.ExecuteDeleteAsync(ct); // access-checked: tabs hold no access"));
        Assert.Empty(Scan("// access-checked: donor tags don't change access\nawait db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.DonorId, (string?)null), ct);"));
        Assert.Single(Scan("await db.Tabs.ExecuteDeleteAsync(ct); // access-checked:"));
        Assert.Single(Scan("await db.Tabs.ExecuteDeleteAsync(ct); // checked"));
    }
}
