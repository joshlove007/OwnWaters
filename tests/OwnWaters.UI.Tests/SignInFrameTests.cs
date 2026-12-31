using Microsoft.AspNetCore.Components;
using OwnWaters.UI.SignIn;

namespace OwnWaters.UI.Tests;

/// <summary>The sign-in frame: the brand, the card and the System / Light / Dark row, on the gradient or a photo.</summary>
public sealed class SignInFrameTests
{
    private static Dictionary<string, object?> Frame(string theme = "system", string? background = null, double dim = .45) => new()
    {
        ["AppName"] = "HomePort",
        ["LogoUrl"] = "/homeport-logo.svg",
        ["ThemeCookie"] = "homeport_theme",
        ["Theme"] = theme,
        ["Tagline"] = "Every SHIP has a HomePort.",
        ["BackgroundUrl"] = background,
        ["Dim"] = dim,
        ["ChildContent"] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<section class=\"ow-signin-card\">Sign in</section>")),
    };

    [Fact]
    public async Task Without_a_photo_it_is_the_gradient_page_following_the_system()
    {
        var html = await Render.HtmlAsync<SignInFrame>(Frame());

        Assert.Contains("<div class=\"ow-signin-page\" data-ow-theme-cookie=\"homeport_theme\" data-enhance-nav=\"false\">", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-theme=", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ow-signin-backdrop", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"ow-signin-brand-name\">HomePort</span><span class=\"ow-signin-tagline\">Every SHIP has a HomePort.</span>", html, StringComparison.Ordinal);
        Assert.Contains("<section class=\"ow-signin-card\">Sign in</section>", html, StringComparison.Ordinal);
        Assert.Contains("data-ow-theme=\"system\" aria-pressed=\"true\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task A_choice_is_rendered_on_the_server_so_the_page_never_flashes(string theme)
    {
        var html = await Render.HtmlAsync<SignInFrame>(Frame(theme));

        Assert.Contains($"data-theme=\"{theme}\"", html, StringComparison.Ordinal);
        Assert.Contains($"data-ow-theme=\"{theme}\" aria-pressed=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-ow-theme=\"system\" aria-pressed=\"false\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(.3, "0.30")]
    [InlineData(2, "1.00")]
    [InlineData(-1, "0.00")]
    public async Task A_photo_is_dimmed_by_a_number_between_0_and_1(double dim, string written)
    {
        var html = await Render.HtmlAsync<SignInFrame>(Frame(background: "/signin/background.jpg", dim: dim));

        Assert.Contains("class=\"ow-signin-page ow-signin-photo\"", html, StringComparison.Ordinal);
        Assert.Contains($"style=\"--ow-signin-dim: {written};\"", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"ow-signin-backdrop\" style=\"background-image: url(&#x27;/signin/background.jpg&#x27;)\" aria-hidden=\"true\"></div>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/a.jpg') no-repeat; background: url('https://example.com/x")]
    [InlineData("/a.jpg\\')")]
    [InlineData("/a\".jpg")]
    [InlineData("/a.jpg\n")]
    [InlineData("")]
    public async Task An_address_that_could_leave_the_css_url_shows_the_gradient_instead(string background)
    {
        var html = await Render.HtmlAsync<SignInFrame>(Frame(background: background));

        Assert.DoesNotContain("ow-signin-backdrop", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ow-signin-photo", html, StringComparison.Ordinal);
        Assert.DoesNotContain("--ow-signin-dim", html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_brand_encodes_what_it_is_given()
    {
        var html = SignInChrome.Brand("/logo.svg?a=1&b=2", "R&D <app>");

        Assert.Equal(
            "<div class=\"ow-signin-brand\"><img src=\"/logo.svg?a=1&amp;b=2\" alt=\"\" width=\"44\" height=\"44\" /><div><span class=\"ow-signin-brand-name\">R&amp;D &lt;app&gt;</span></div></div>",
            html);
    }

    [Fact]
    public void The_theme_row_uses_the_glossary_words_in_order()
    {
        var html = SignInChrome.ThemeSwitcher(null);

        Assert.Matches("System</button>.*Light</button>.*Dark</button>", html);
        Assert.Contains("role=\"group\" aria-label=\"Theme\"", html, StringComparison.Ordinal);
    }
}
