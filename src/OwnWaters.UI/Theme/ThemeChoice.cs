using Microsoft.AspNetCore.Http;

namespace OwnWaters.UI.Theme;

/// <summary>
/// The light/dark choice (docs/glossary.md: System / Light / Dark), kept in a cookie each app names itself (for example
/// <c>homeport_theme</c>). Light or dark when the cookie says so; anything else, or no cookie, follows the system.
/// From HomePort's HeaderTheme.
/// </summary>
public static class ThemeChoice
{
    /// <summary>Follow the system setting. Written as no cookie at all.</summary>
    public const string System = "system";

    /// <summary>Always light.</summary>
    public const string Light = "light";

    /// <summary>Always dark.</summary>
    public const string Dark = "dark";

    /// <summary>The browser's chrome colour (<c>theme-color</c>) in light mode: the header's background.</summary>
    public const string LightColor = "#ffffff";

    /// <summary>The browser's chrome colour (<c>theme-color</c>) in dark mode: the header's background.</summary>
    public const string DarkColor = "#0b1220";

    /// <summary><see cref="Light"/> or <see cref="Dark"/> when <paramref name="cookieValue"/> is one of them, else <see cref="System"/>.</summary>
    public static string From(string? cookieValue) => cookieValue is Light or Dark ? cookieValue : System;

    /// <summary>The choice in <paramref name="request"/>'s cookie called <paramref name="cookieName"/>.</summary>
    public static string From(HttpRequest request, string cookieName)
    {
        ArgumentNullException.ThrowIfNull(request);
        return From(request.Cookies[cookieName]);
    }
}
