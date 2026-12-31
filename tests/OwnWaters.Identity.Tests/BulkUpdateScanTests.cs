using OwnWaters.Testing;

namespace OwnWaters.Identity.Tests;

/// <summary>Every bulk write says so to <see cref="AccessGeneration"/>, or says why it needn't. The scan fails closed.</summary>
public sealed class BulkUpdateScanTests
{
    private static readonly BulkWriteTables Tabs = new()
    {
        Harmless = new Dictionary<string, string> { ["Tabs"] = "tabs hold no access", ["Tab"] = "tabs hold no access" },
    };

    private static List<int> Scan(string body, BulkWriteTables? tables = null) => BulkUpdateScan.FindIn($$"""
        class C
        {
            async Task M(Db db, CancellationToken ct)
            {
        {{body}}
            }
        }
        """, tables).Select(line => line - 4).ToList();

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

    [Fact]
    public void An_empty_marker_a_marker_in_a_string_and_a_block_comment_marker_do_not_count()
    {
        Assert.Single(Scan("await db.Tabs.ExecuteDeleteAsync(ct); // access-checked:    "));
        Assert.Single(Scan("await db.Database.ExecuteSqlRawAsync(\"DELETE FROM Tabs // access-checked: x\", ct);"));
        Assert.Single(Scan("var note = \"// access-checked: x\";\nawait db.Tabs.ExecuteDeleteAsync(ct);"));
        Assert.Single(Scan("await db.Tabs.ExecuteDeleteAsync(ct); /* access-checked: x */"));
    }

    [Fact]
    public void Access_changed_that_may_not_run_does_not_count()
    {
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nif (rarely) db.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nAction later = () => db.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nreturn;\ndb.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nif (done) { return; }\ndb.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\nvar x = y ?? throw new Exception();\ndb.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("if (await db.Users.ExecuteDeleteAsync(ct) == 0) return;\ndb.AccessHooks.AccessChanged(db);"));
        Assert.Single(Scan("while (true)\n{\n    await db.Users.ExecuteDeleteAsync(ct);\n    break;\n    db.AccessHooks.AccessChanged(db);\n}"));
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);\ngoto end;\ndb.AccessHooks.AccessChanged(db);\nend:;"));
    }

    [Fact]
    public void Bulk_writes_under_if_directives_are_found()
    {
        Assert.Equal([2], Scan("#if DEBUG\nawait db.Users.ExecuteDeleteAsync(ct);\n#endif"));
        Assert.Equal([2], Scan("#if !DEBUG\nawait db.Users.ExecuteDeleteAsync(ct);\n#endif"));
        Assert.Equal([4], Scan("#if DEBUG\nvar a = 1;\n#else\nawait db.Users.ExecuteDeleteAsync(ct);\n#endif"));
        Assert.Equal([2], Scan("#if A && B\nawait db.Users.ExecuteDeleteAsync(ct);\n#endif"));
        // No read with the symbols off, all on or each alone reaches this, so it's flagged without being parsed.
        Assert.Equal([2], Scan("#if A && !B && C\nawait db.Users.ExecuteDeleteAsync(ct);\ndb.AccessHooks.AccessChanged(db);\n#endif"));
        Assert.Empty(Scan("#if DEBUG\nawait db.Users.ExecuteDeleteAsync(ct);\ndb.AccessHooks.AccessChanged(db);\n#endif"));
    }

    [Fact]
    public void Ado_net_commands_are_found()
    {
        Assert.Single(Scan("using var command = db.Database.GetDbConnection().CreateCommand();\ncommand.ExecuteNonQuery();"));
        Assert.Single(Scan("await command.ExecuteNonQueryAsync(ct);"));
        Assert.Single(Scan("var id = command.ExecuteScalar();"));
        Assert.Single(Scan("var id = await command.ExecuteScalarAsync(ct);"));
        Assert.Single(Scan("using var reader = command.ExecuteReader();"));
        Assert.Empty(Scan("var n = await command.ExecuteScalarAsync(ct); // access-checked: counts rows, writes nothing"));
    }

    [Fact]
    public void Writes_to_a_table_listed_as_harmless_pass()
    {
        Assert.Empty(Scan("await db.Tabs.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Empty(Scan("await db.Tabs.Where(t => t.Id == 1).AsNoTracking().ExecuteUpdateAsync(s => s.SetProperty(t => t.Name, \"x\"), ct);", Tabs));
        Assert.Empty(Scan("await db.Set<Tab>().ExecuteDeleteAsync(ct);", Tabs));
        Assert.Empty(Scan("RelationalQueryableExtensions.ExecuteDelete(db.Tabs);", Tabs));
    }

    [Fact]
    public void Access_tables_unknown_tables_untraced_queries_and_raw_sql_still_fail()
    {
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Set<Session>().ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Donors.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("var tabs = db.Tabs;\nawait tabs.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Tabs.Join(db.Users, t => t.Id, u => u.Id, (t, u) => u).ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Database.ExecuteSqlRawAsync(\"DELETE FROM Tabs\", ct);", Tabs));
        Assert.Single(Scan("command.ExecuteNonQuery();", Tabs));
        Assert.Empty(Scan("await db.Donors.ExecuteDeleteAsync(ct);\ndb.AccessHooks.AccessChanged(db);", Tabs));
    }

    [Fact]
    public void A_harmless_table_needs_a_reason_and_cannot_hold_access()
    {
        Assert.Throws<ArgumentException>(() => Scan("", new BulkWriteTables { Harmless = new Dictionary<string, string> { ["Tabs"] = " " } }));
        Assert.Throws<ArgumentException>(() => Scan("", new BulkWriteTables { Harmless = new Dictionary<string, string> { ["Sessions"] = "no" } }));
        var more = Tabs with { AccessTables = new HashSet<string>(BulkWriteTables.IdentityAccessTables) { "Tabs" } };
        Assert.Throws<ArgumentException>(() => Scan("", more));
    }
}
