using Microsoft.EntityFrameworkCore;
using OwnWaters.Testing;

namespace OwnWaters.Identity.Tests;

/// <summary>Every bulk write says so to <see cref="AccessGeneration"/>, or says why it needn't. The scan fails closed.</summary>
public sealed class BulkUpdateScanTests
{
    private static readonly BulkWriteTables Tabs = new()
    {
        Harmless = new Dictionary<string, string> { ["Tab"] = "tabs hold no access" },
    };

    // A context the compiler can resolve, after the method so line numbers stay put.
    private const string Context = """
        class Db : DbContext
        {
            public DbSet<Tab> Tabs => Set<Tab>();
            public DbSet<Note> Notes => Set<Note>();
            public DbSet<User> Users => Set<User>();
            public DbSet<Session> Sessions => Set<Session>();
            public AccessChangeHooks AccessHooks { get; } = new();
        }

        class Tab
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
        }

        class Note
        {
            public int Id { get; set; }
            public string Text { get; set; } = "";
            public Tab? Tab { get; set; }
            public User? User { get; set; }
        }
        """;

    private static List<int> Scan(string body, BulkWriteTables? tables = null) => BulkUpdateScan.FindIn($$"""
        using Microsoft.EntityFrameworkCore;
        using OwnWaters.Identity;
        class C
        {
            async Task M(Db db, CancellationToken ct)
            {
        {{body}}
            }
        }
        {{Context}}
        """, tables).Select(line => line - 6).ToList();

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
        // The compiler follows a local to the real query, so this resolves too.
        Assert.Empty(Scan("var tabs = db.Tabs;\nawait tabs.ExecuteDeleteAsync(ct);", Tabs));
    }

    [Fact]
    public void Access_tables_unknown_tables_untraced_queries_and_raw_sql_still_fail()
    {
        Assert.Single(Scan("await db.Users.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Set<Session>().ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Donors.ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Tabs.Join(db.Users, t => t.Id, u => u.Id, (t, u) => u).ExecuteDeleteAsync(ct);", Tabs));
        Assert.Single(Scan("await db.Database.ExecuteSqlRawAsync(\"DELETE FROM Tabs\", ct);", Tabs));
        Assert.Single(Scan("command.ExecuteNonQuery();", Tabs));
        Assert.Empty(Scan("await db.Donors.ExecuteDeleteAsync(ct);\ndb.AccessHooks.AccessChanged(db);", Tabs));
    }

    [Fact]
    public void A_harmless_table_needs_a_reason_and_cannot_hold_access()
    {
        Assert.Throws<ArgumentException>(() => Scan("", new BulkWriteTables { Harmless = new Dictionary<string, string> { ["Tab"] = " " } }));
        Assert.Throws<ArgumentException>(() => Scan("", new BulkWriteTables { Harmless = new Dictionary<string, string> { [typeof(Session).FullName!] = "no" } }));
        var more = Tabs with { AccessEntities = new HashSet<string>(BulkWriteTables.IdentityAccessEntities) { "Tab" } };
        Assert.Throws<ArgumentException>(() => Scan("", more));
    }

    [Fact]
    public void An_alias_or_a_qualified_name_cannot_pass_an_access_entity_off_as_harmless()
    {
        var alias = BulkUpdateScan.FindIn($$"""
            using Microsoft.EntityFrameworkCore;
            using Tab = OwnWaters.Identity.User;
            class C
            {
                async Task M(Db db, CancellationToken ct)
                {
                    await db.Set<Tab>().ExecuteDeleteAsync(ct);
                }
            }
            class Db : DbContext
            {
            }
            """, Tabs);
        Assert.Equal([7], alias);

        var qualified = BulkUpdateScan.FindIn($$"""
            using Microsoft.EntityFrameworkCore;
            using OwnWaters.Identity;
            namespace Other
            {
                using Tab = OwnWaters.Identity.User;
            }
            class C
            {
                async Task M(Db db, CancellationToken ct)
                {
                    await db.Set<Other.Tab>().ExecuteDeleteAsync(ct);
                    await db.Set<global::Tab>().ExecuteDeleteAsync(ct);
                }
            }
            {{Context}}
            """, Tabs);
        Assert.Equal([11], qualified);
    }

    [Fact]
    public void A_dbset_named_like_a_harmless_table_resolves_to_its_real_entity()
    {
        var found = BulkUpdateScan.FindIn("""
            using Microsoft.EntityFrameworkCore;
            using OwnWaters.Identity;
            class C
            {
                async Task M(Db db, CancellationToken ct) => await db.Tabs.ExecuteDeleteAsync(ct);
                async Task N(Db db, CancellationToken ct)
                {
                    await db.Tabs.ExecuteDeleteAsync(ct);
                }
            }
            class Db : DbContext
            {
                public DbSet<User> Tabs => Set<User>();
            }
            """, Tabs);
        Assert.Equal([5, 8], found);
    }

    private sealed class Tab
    {
        public int Id { get; set; }
    }

    private sealed class Grant
    {
        public int Id { get; set; }

        public int TabId { get; set; }
    }

    private sealed class CascadeDb(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Tab>();
            modelBuilder.Entity<Grant>().HasOne<Tab>().WithMany().HasForeignKey(g => g.TabId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    [Fact]
    public void A_harmless_entity_may_not_cascade_into_one_that_is_not()
    {
        using var temp = new TempDatabase();
        using var db = new CascadeDb(new DbContextOptionsBuilder<CascadeDb>().UseSqlite($"Data Source={temp.Path}").Options);
        string tab = typeof(Tab).FullName!, grant = typeof(Grant).FullName!;

        var problems = new BulkWriteTables { Harmless = new Dictionary<string, string> { [tab] = "x", ["Gone.Table"] = "x" } }.HarmlessProblems(db.Model);
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.Contains("Gone.Table", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains(grant, StringComparison.Ordinal) && p.Contains("Cascade", StringComparison.Ordinal));

        Assert.Empty(new BulkWriteTables { Harmless = new Dictionary<string, string> { [tab] = "x", [grant] = "x" } }.HarmlessProblems(db.Model));
    }

    private class Shape
    {
        public int Id { get; set; }
    }

    private sealed class Circle : Shape
    {
        public int Radius { get; set; }
    }

    private sealed class ShapeNote
    {
        public int Id { get; set; }

        public string? Text { get; set; }
    }

    private sealed class Colour
    {
        public string? Name { get; set; }
    }

    private sealed class Paint
    {
        public int Id { get; set; }

        public Colour Colour { get; set; } = new();
    }

    private sealed class SharedDb(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Shape>().ToTable("Shapes");
            modelBuilder.Entity<Circle>();
            // Table splitting: one row, two entities.
            modelBuilder.Entity<ShapeNote>().ToTable("Shapes").HasOne<Shape>().WithOne().HasForeignKey<ShapeNote>(n => n.Id);
            modelBuilder.Entity<Paint>().OwnsOne(p => p.Colour);
        }
    }

    private static IReadOnlyList<string> Problems(params Type[] harmless)
    {
        using var db = new SharedDb(new DbContextOptionsBuilder<SharedDb>().UseSqlite("Data Source=:memory:").Options);
        return new BulkWriteTables { Harmless = harmless.ToDictionary(t => t.FullName!, _ => "x") }.HarmlessProblems(db.Model);
    }

    [Fact]
    public void A_harmless_entity_must_share_its_hierarchy_only_with_harmless_ones()
    {
        Assert.Contains(Problems(typeof(Circle), typeof(ShapeNote)), p => p.Contains("inheritance", StringComparison.Ordinal) && p.Contains(typeof(Shape).FullName!, StringComparison.Ordinal));
        Assert.Contains(Problems(typeof(Shape), typeof(ShapeNote)), p => p.Contains("inheritance", StringComparison.Ordinal) && p.Contains(typeof(Circle).FullName!, StringComparison.Ordinal));
        Assert.Empty(Problems(typeof(Shape), typeof(Circle), typeof(ShapeNote)));
    }

    [Fact]
    public void A_harmless_entity_must_share_its_table_only_with_harmless_ones()
    {
        // Table splitting.
        Assert.Contains(Problems(typeof(Shape), typeof(Circle)), p => p.Contains("shares its table Shapes", StringComparison.Ordinal) && p.Contains(typeof(ShapeNote).FullName!, StringComparison.Ordinal));
        // An owned type lives in its owner's table.
        Assert.Contains(Problems(typeof(Paint)), p => p.Contains("shares its table", StringComparison.Ordinal) && p.Contains(typeof(Colour).FullName!, StringComparison.Ordinal));
        Assert.Contains(Problems(typeof(Colour)), p => p.Contains("shares its table", StringComparison.Ordinal) && p.Contains(typeof(Paint).FullName!, StringComparison.Ordinal));
        Assert.Empty(Problems(typeof(Paint), typeof(Colour)));
    }

    [Fact]
    public void One_line_in_a_test_checks_the_whole_list()
    {
        using var db = new SharedDb(new DbContextOptionsBuilder<SharedDb>().UseSqlite("Data Source=:memory:").Options);
        var bad = new BulkWriteTables { Harmless = new Dictionary<string, string> { [typeof(Paint).FullName!] = "paint holds no access" } };
        var error = Assert.Throws<InvalidOperationException>(() => bad.ThrowIfHarmlessProblems(db.Model));
        Assert.Contains(typeof(Colour).FullName!, error.Message, StringComparison.Ordinal);

        new BulkWriteTables { Harmless = new Dictionary<string, string> { [typeof(Paint).FullName!] = "x", [typeof(Colour).FullName!] = "x" } }
            .ThrowIfHarmlessProblems(db.Model);
    }

    private static readonly BulkWriteTables Notes = new()
    {
        Harmless = new Dictionary<string, string> { ["Tab"] = "tabs hold no access", ["Note"] = "notes hold no access" },
    };

    [Fact]
    public void An_update_through_a_navigation_writes_the_navigations_table()
    {
        Assert.Empty(Scan("await db.Notes.ExecuteUpdateAsync(s => s.SetProperty(n => n.Text, \"x\"), ct);", Notes));
        Assert.Empty(Scan("await db.Notes.ExecuteUpdateAsync(s =>\n{\n    s.SetProperty(n => n.Text, \"x\");\n    s.SetProperty(n => n.Tab!.Name, \"y\");\n}, ct);", Notes));
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s => s.SetProperty(n => n.User!.IsLocalAccount, true), ct);", Notes));
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s => s.SetProperty(n => n.Text, \"x\").SetProperty(n => ((User)n.User!).IsLocalAccount, true), ct);", Notes));
        // Setters the scan can't see aren't harmless.
        Assert.Single(Scan("Action<UpdateSettersBuilder<Note>> setters = s => s.SetProperty(n => n.Text, \"x\");\nawait db.Notes.ExecuteUpdateAsync(setters, ct);", Notes));
        // A delete or a filter through a navigation only removes rows of the query's own entity.
        Assert.Empty(Scan("await db.Notes.Where(n => n.User!.IsLocalAccount).ExecuteDeleteAsync(ct);", Notes));
    }

    [Fact]
    public void Raw_sql_queries_count_as_raw_sql()
    {
        Assert.Single(Scan("var rows = await db.Tabs.FromSqlRaw(\"UPDATE Users SET Disabled = 1 RETURNING *\").ToListAsync(ct);", Tabs));
        Assert.Single(Scan("var rows = await db.Tabs.FromSql($\"SELECT * FROM Tabs\").ToListAsync(ct);", Tabs));
        Assert.Single(Scan("var rows = await db.Tabs.FromSqlInterpolated($\"SELECT * FROM Tabs\").ToListAsync(ct);", Tabs));
        Assert.Single(Scan("var ids = await db.Database.SqlQueryRaw<int>(\"UPDATE Users SET Disabled = 1 RETURNING Id\").ToListAsync(ct);", Tabs));
        Assert.Single(Scan("var ids = await db.Database.SqlQuery<int>($\"SELECT Id FROM Tabs\").ToListAsync(ct);", Tabs));
        Assert.Empty(Scan("var rows = await db.Tabs.FromSqlRaw(\"SELECT * FROM Tabs\").ToListAsync(ct); // access-checked: reads only", Tabs));
    }

    [Fact]
    public void Razor_files_are_read_as_text_and_fail_closed()
    {
        Assert.Equal([3, 6, 7, 9], BulkUpdateScan.FindInMarkup("""
            @code {
                async Task Clear() {
                    await Db.Sessions.ExecuteDeleteAsync();
                    // access-checked: tabs hold no access
                    await Db.Tabs.ExecuteDeleteAsync();
                    await Db.Tabs.ExecuteDeleteAsync(); // access-checked:
                    await Db.Notes.ExecuteDeleteAsync(); // access-checked: a marker after code never counts
                    var link = "https://x//access-checked: y";
                    await Db.Users.ExecuteDeleteAsync();
                    @* access-checked: notes hold no access *@
                    var t = "x"; await Db.Notes.ExecuteDeleteAsync(); var u = "// access-checked: no";
                    @* access-checked: notes hold no access *@
                    await Db.Notes.ExecuteDeleteAsync();
                }
            }
            """));
        // A marker line above with code on it doesn't count either.
        Assert.Equal([2], BulkUpdateScan.FindInMarkup("var a = 1; // access-checked: x\nawait Db.Users.ExecuteDeleteAsync();"));
        Assert.Equal([1, 2], BulkUpdateScan.FindInMarkup("var s = \"https://x//access-checked: y\"; db.Users.ExecuteDelete();\ndb.Users.ExecuteDelete();"));

        var folder = Directory.CreateTempSubdirectory("ownwaters-scan-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "Page.razor"), "@code {\n    void M() => Db.Users.ExecuteDelete();\n}\n");
            File.WriteAllText(Path.Combine(folder, "View.cshtml"), "@{ Db.Database.ExecuteSqlRaw(\"DELETE FROM Users\"); }\n");
            Assert.Equal(["Page.razor:2", "View.cshtml:1"], BulkUpdateScan.Find(folder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void A_setter_builder_used_for_anything_but_set_property_is_not_harmless()
    {
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s => Apply(s), ct);", Notes));
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s =>\n{\n    s.SetProperty(n => n.Text, \"x\");\n    Apply(s);\n}, ct);", Notes));
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s => Apply(s.SetProperty(n => n.Text, \"x\")), ct);", Notes));
        Assert.Single(Scan("await db.Notes.ExecuteUpdateAsync(s => { var b = s; b.SetProperty(n => n.Text, \"x\"); }, ct);", Notes));
        Assert.Empty(Scan("await db.Notes.ExecuteUpdateAsync(s => s.SetProperty(n => n.Text, \"x\").SetProperty(n => n.Tab!.Name, \"y\"), ct);", Notes));
    }
}
