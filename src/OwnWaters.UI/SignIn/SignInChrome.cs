using System.Text.Encodings.Web;
using OwnWaters.UI.Theme;

namespace OwnWaters.UI.SignIn;

/// <summary>
/// Markup the sign-in frame (<see cref="SignInFrame"/>) and an app's own sign-in error pages share, so both look and
/// behave the same: the brand above the card and the System / Light / Dark row under it. Plain strings, so code outside
/// Razor can use them too. From HomePort's SignInChrome.
/// </summary>
public static class SignInChrome
{
    /// <summary>
    /// "System · Light · Dark", a small row of text buttons under the card, so the page stays the brand and one box with
    /// one primary action. ownwaters-signin.js writes the cookie (and deletes it for System).
    /// </summary>
    /// <param name="theme">The current choice: <see cref="ThemeChoice.Light"/>, <see cref="ThemeChoice.Dark"/> or anything else for System.</param>
    public static string ThemeSwitcher(string? theme) =>
        "<div class=\"ow-signin-theme\" role=\"group\" aria-label=\"Theme\">" +
        ThemeButton(ThemeChoice.System, "System", "Match the system", theme is not (ThemeChoice.Light or ThemeChoice.Dark)) + Dot +
        ThemeButton(ThemeChoice.Light, "Light", "Light", theme == ThemeChoice.Light) + Dot +
        ThemeButton(ThemeChoice.Dark, "Dark", "Dark", theme == ThemeChoice.Dark) +
        "</div>";

    /// <summary>The app's mark and name above the card, with an optional tagline under the name.</summary>
    public static string Brand(string logoUrl, string appName, string? tagline = null)
    {
        var encoder = HtmlEncoder.Default;
        var taglineHtml = string.IsNullOrEmpty(tagline) ? string.Empty : $"<span class=\"ow-signin-tagline\">{encoder.Encode(tagline)}</span>";
        return $"<div class=\"ow-signin-brand\"><img src=\"{encoder.Encode(logoUrl)}\" alt=\"\" width=\"44\" height=\"44\" />" +
               $"<div><span class=\"ow-signin-brand-name\">{encoder.Encode(appName)}</span>{taglineHtml}</div></div>";
    }

    private const string Dot = "<span aria-hidden=\"true\">·</span>";

    private static string ThemeButton(string value, string text, string title, bool pressed) =>
        $"<button type=\"button\" data-ow-theme=\"{value}\" aria-pressed=\"{(pressed ? "true" : "false")}\" title=\"{title}\">{text}</button>";
}
