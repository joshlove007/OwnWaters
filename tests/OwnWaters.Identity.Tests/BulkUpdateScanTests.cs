using OwnWaters.Testing;

namespace OwnWaters.Identity.Tests;

/// <summary>Bulk changes to access tables always say so to <see cref="AccessGeneration"/>.</summary>
public sealed class BulkUpdateScanTests
{
    [Fact]
    public void The_library_has_no_bulk_change_that_leaves_access_cached()
    {
        var src = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src"));
        Assert.True(Directory.Exists(Path.Combine(src, "OwnWaters.Identity")), src);

        Assert.Empty(BulkUpdateScan.Find(src));
    }

    [Fact]
    public void The_scan_finds_a_bulk_change_without_access_changed_and_passes_one_with_it()
    {
        string[] code =
        [
            "await db.Sessions.Where(s => s.UserId == id)",
            "    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Revoked, true), ct);",
            "db.AccessHooks.AccessChanged(db.Database);",
            "await db.Users",
            "    .Where(u => u.Id == id)",
            "    .ExecuteDeleteAsync(ct);",
            "await db.Tabs.ExecuteDeleteAsync(ct);",
        ];

        Assert.Equal([6], BulkUpdateScan.FindIn(code[3..]).Select(line => line + 3));
        Assert.Empty(BulkUpdateScan.FindIn(code[..3]));
        Assert.Empty(BulkUpdateScan.FindIn([code[6]]));
    }
}
