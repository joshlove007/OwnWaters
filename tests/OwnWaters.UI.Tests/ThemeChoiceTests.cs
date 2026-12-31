using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using OwnWaters.UI.Theme;

namespace OwnWaters.UI.Tests;

/// <summary>System / Light / Dark from the app's own cookie, and the browser colour that follows it.</summary>
public sealed class ThemeChoiceTests
{
    [Theory]
    [InlineData("light", "light")]
    [InlineData("dark", "dark")]
    [InlineData("system", "system")]
    [InlineData("", "system")]
    [InlineData("Dark", "system")]
    [InlineData("<script>", "system")]
    [InlineData(null, "system")]
    public void Only_light_and_dark_are_choices_and_anything_else_follows_the_system(string? cookie, string expected) =>
        Assert.Equal(expected, ThemeChoice.From(cookie));

    [Fact]
    public void Each_app_reads_its_own_cookie()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = "homeport_theme=dark; rigging_theme=light";

        Assert.Equal("dark", ThemeChoice.From(http.Request, "homeport_theme"));
        Assert.Equal("light", ThemeChoice.From(http.Request, "rigging_theme"));
        Assert.Equal("system", ThemeChoice.From(http.Request, "other_theme"));
    }

    [Fact]
    public async Task System_writes_one_browser_colour_per_scheme()
    {
        var html = await Render.HtmlAsync<ThemeColor>(new Dictionary<string, object?> { ["CookieName"] = "homeport_theme" });

        Assert.Equal(
            "<meta name=\"theme-color\" content=\"#ffffff\" media=\"(prefers-color-scheme: light)\" />" +
            "<meta name=\"theme-color\" content=\"#0b1220\" media=\"(prefers-color-scheme: dark)\" />",
            Squash(html));
    }

    [Theory]
    [InlineData("dark", "#0b1220")]
    [InlineData("light", "#ffffff")]
    public async Task A_choice_writes_one_browser_colour(string theme, string colour)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = $"homeport_theme={theme}";

        var html = await Render.HtmlAsync<CascadingValue<HttpContext>>(new Dictionary<string, object?>
        {
            ["Value"] = http,
            ["ChildContent"] = (RenderFragment)(builder =>
            {
                builder.OpenComponent<ThemeColor>(0);
                builder.AddComponentParameter(1, nameof(ThemeColor.CookieName), "homeport_theme");
                builder.CloseComponent();
            }),
        });

        Assert.Equal($"<meta name=\"theme-color\" content=\"{colour}\" />", Squash(html));
    }

    private static string Squash(string html) => string.Concat(html.Split('\n').Select(line => line.Trim()));
}
