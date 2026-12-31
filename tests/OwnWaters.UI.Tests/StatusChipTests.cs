using OwnWaters.UI.Status;

namespace OwnWaters.UI.Tests;

/// <summary>The four status words (docs/glossary.md), each with its own class for its colour and dot.</summary>
public sealed class StatusChipTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(SuiteStatus.Off, "off", "Off")]
    [InlineData(SuiteStatus.NeedsSetup, "setup", "Needs setup")]
    [InlineData(SuiteStatus.Ok, "ok", "OK")]
    [InlineData(SuiteStatus.Problem, "problem", "Problem")]
    public async Task Each_status_has_its_glossary_word_and_class(SuiteStatus status, string css, string word)
    {
        var html = await Render.HtmlAsync<StatusChip>(new Dictionary<string, object?> { ["Status"] = status });

        Assert.Equal($"<span class=\"ow-status ow-status-{css}\">{word}</span>", html);
        Assert.Equal(word, StatusChip.Words(status));
    }

    [Fact]
    public async Task A_detail_follows_after_a_dot_and_a_label_keeps_the_colour()
    {
        var html = await Render.HtmlAsync<StatusChip>(new Dictionary<string, object?>
        {
            ["Status"] = SuiteStatus.NeedsSetup,
            ["Label"] = "Reconnecting",
            ["Detail"] = "2 min",
            ["Title"] = "The agent dropped its connection",
        });

        Assert.Equal(
            "<span class=\"ow-status ow-status-setup\" title=\"The agent dropped its connection\">Reconnecting<span class=\"ow-status-detail\"> · 2 min</span></span>",
            html);
    }

    [Fact]
    public void There_are_exactly_four_words()
    {
        // The glossary allows no fifth word such as "Unknown": a state nobody knows yet shows a dash instead.
        Assert.Equal(4, Enum.GetValues<SuiteStatus>().Length);
        Assert.Equal(["Off", "Needs setup", "OK", "Problem"], Enum.GetValues<SuiteStatus>().Select(StatusChip.Words));
        _ = Cancel;
    }
}
