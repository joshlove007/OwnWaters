using Microsoft.EntityFrameworkCore;

namespace OwnWaters.Identity.Tests;

/// <summary>
/// The SQL the mapping makes, compared with <c>identity-schema.sql</c>, which was checked against HomePort's tables. A
/// change here changes HomePort's and Rigging's databases, so it needs a migration in each app (and the file updated on
/// purpose).
/// </summary>
public sealed class SchemaTests
{
    [Fact]
    public async Task The_mapping_makes_exactly_the_checked_in_schema()
    {
        using var temp = new TempDatabase();
        await using var db = temp.Open();
        var actual = db.Database.GenerateCreateScript().ReplaceLineEndings("\n");
        var expectedPath = Path.Combine(AppContext.BaseDirectory, "identity-schema.sql");
        // To accept a change on purpose: run once with this set, then review the diff of identity-schema.sql.
        if (Environment.GetEnvironmentVariable("OWNWATERS_UPDATE_SCHEMA") is { Length: > 0 } source)
        {
            await File.WriteAllTextAsync(Path.Combine(source, "identity-schema.sql"), actual, TestContext.Current.CancellationToken);
        }

        var expected = (await File.ReadAllTextAsync(expectedPath, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n");

        Assert.Equal(expected, actual);
    }
}
