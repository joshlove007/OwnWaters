using System.Text.RegularExpressions;
using MudBlazor;
using MudBlazor.Utilities;
using OwnWaters.UI.Theme;

namespace OwnWaters.UI.Tests;

/// <summary>The MudBlazor theme follows the shared tokens (docs/branding/tokens.md). Ported from HomePort's AdminShellTests.</summary>
public sealed partial class ThemeTests
{
    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public void Filled_primary_and_status_colours_have_readable_text_from_the_shared_tokens(string theme)
    {
        // docs/branding/tokens.md: primary and the four status colours, white on a fill in light and navy in dark.
        Palette palette = theme == "dark" ? OwnWatersTheme.Theme.PaletteDark : OwnWatersTheme.Theme.PaletteLight;
        var (primary, onFill) = theme == "dark" ? ("#60a5fa", "#0f172a") : ("#1d4ed8", "#ffffff");
        Assert.Equal(primary, palette.Primary.ToString(MudColorOutputFormats.Hex));
        foreach (var (name, fill, text) in new[]
                 {
                     ("primary", palette.Primary, palette.PrimaryContrastText),
                     ("success", palette.Success, palette.SuccessContrastText),
                     ("warning", palette.Warning, palette.WarningContrastText),
                     ("error", palette.Error, palette.ErrorContrastText),
                     ("info", palette.Info, palette.InfoContrastText),
                 })
        {
            Assert.Equal(onFill, text.ToString(MudColorOutputFormats.Hex));
            var contrast = Contrast(text, fill);
            Assert.True(contrast >= 4.5, $"{name}: {text} on {fill}: {contrast:0.00}");
        }
    }

    [Fact]
    public void The_font_stack_has_no_quotes_of_its_own()
    {
        // MudBlazor quotes names with a space; quoting them in the theme too made '"Segoe UI"', which matches no font.
        var families = OwnWatersTheme.Theme.Typography.Default.FontFamily!;
        Assert.Equal("Inter", families[0]);
        Assert.Contains("Segoe UI", families);
        Assert.DoesNotContain(families, name => name.Contains('"', StringComparison.Ordinal) || name.Contains('\'', StringComparison.Ordinal));
    }

    [Fact]
    public void The_system_dark_first_paint_has_the_dark_palette()
    {
        var dark = OwnWatersTheme.Theme.PaletteDark;
        var css = OwnWatersTheme.SystemDarkCss;

        Assert.StartsWith("@media (prefers-color-scheme: dark) { :root { color-scheme: dark; ", css, StringComparison.Ordinal);
        foreach (var (name, value) in new (string, object)[]
                 {
                     ("background", dark.Background), ("background-gray", dark.BackgroundGray), ("surface", dark.Surface),
                     ("primary", dark.Primary), ("primary-text", dark.PrimaryContrastText), ("error", dark.Error),
                     ("error-text", dark.ErrorContrastText), ("warning-darken", dark.WarningDarken),
                     ("text-primary", dark.TextPrimary), ("lines-default", dark.LinesDefault), ("lines-inputs", dark.LinesInputs),
                 })
        {
            Assert.Contains($"--mud-palette-{name}: {value};", css, StringComparison.Ordinal);
        }

        Assert.Contains($"--mud-palette-primary-rgb: {dark.Primary.ToString(MudColorOutputFormats.ColorElements)};", css, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("light", "bg", "Background")]
    [InlineData("light", "surface", "Surface")]
    [InlineData("light", "text", "TextPrimary")]
    [InlineData("light", "muted", "TextSecondary")]
    [InlineData("light", "border", "LinesDefault")]
    [InlineData("light", "input-border", "LinesInputs")]
    [InlineData("light", "ok", "Success")]
    [InlineData("light", "warn", "Warning")]
    [InlineData("light", "error", "Error")]
    [InlineData("light", "info", "Info")]
    [InlineData("dark", "bg", "Background")]
    [InlineData("dark", "surface", "Surface")]
    [InlineData("dark", "text", "TextPrimary")]
    [InlineData("dark", "muted", "TextSecondary")]
    [InlineData("dark", "border", "LinesDefault")]
    [InlineData("dark", "input-border", "LinesInputs")]
    [InlineData("dark", "ok", "Success")]
    [InlineData("dark", "warn", "Warning")]
    [InlineData("dark", "error", "Error")]
    [InlineData("dark", "info", "Info")]
    public void The_css_tokens_and_the_mudblazor_theme_agree(string theme, string token, string paletteProperty)
    {
        Palette palette = theme == "dark" ? OwnWatersTheme.Theme.PaletteDark : OwnWatersTheme.Theme.PaletteLight;
        var expected = ((MudColor)typeof(Palette).GetProperty(paletteProperty)!.GetValue(palette)!).ToString(MudColorOutputFormats.Hex);

        var block = ThemeBlock(theme);
        var match = Regex.Match(block, $@"--ow-{Regex.Escape(token)}:\s*(#[0-9a-f]{{6}});");

        Assert.True(match.Success, $"--ow-{token} is missing from the {theme} block");
        Assert.Equal(expected, match.Groups[1].Value);
    }

    [Fact]
    public void Every_theme_block_sets_the_same_tokens()
    {
        static string[] Names(string block) => [.. TokenName().Matches(block).Select(m => m.Groups[1].Value).Order(StringComparer.Ordinal)];

        var systemDark = Names(Block("@media (prefers-color-scheme: dark)"));
        Assert.Equal(systemDark, Names(ThemeBlock("dark")));
        Assert.Equal(systemDark, Names(ThemeBlock("light")));
    }

    private static string ThemeBlock(string theme) => Block($"[data-theme=\"{theme}\"] {{");

    private static string Block(string start)
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "wwwroot", "ownwaters.css"));
        var from = css.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, $"{start} is missing from ownwaters.css");
        var depth = 0;
        for (var i = css.IndexOf('{', from); i < css.Length; i++)
        {
            depth += css[i] switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth == 0)
            {
                return css[from..(i + 1)];
            }
        }

        throw new InvalidOperationException($"{start} isn't closed");
    }

    [GeneratedRegex(@"(--ow-[a-z-]+):")]
    private static partial Regex TokenName();

    private static double Contrast(MudColor a, MudColor b)
    {
        static double Luminance(MudColor color)
        {
            static double Channel(byte value)
            {
                var c = value / 255.0;
                return c <= .03928 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
            }

            return (.2126 * Channel(color.R)) + (.7152 * Channel(color.G)) + (.0722 * Channel(color.B));
        }

        var (first, second) = (Luminance(a), Luminance(b));
        return (Math.Max(first, second) + .05) / (Math.Min(first, second) + .05);
    }
}
