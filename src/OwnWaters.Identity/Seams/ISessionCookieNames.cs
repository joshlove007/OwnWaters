using Microsoft.AspNetCore.Http;

namespace OwnWaters.Identity;

/// <summary>
/// The session cookie's names, asked on each request, never fixed at startup: the name depends on whether the public
/// address is https, and an Admin can change that address while the app runs, with both names in use for a while
/// (HomePort #285). HomePort's adapter returns what its <c>SessionCookie</c> decides (<c>homeport_session</c>, its
/// <c>__Host-</c> form over https, and both during a change). <see cref="HostOnlySessionCookieNames"/> is the plain rule
/// for an app without such changes.
/// </summary>
public interface ISessionCookieNames
{
    /// <summary>The name to write the session cookie under for this request.</summary>
    string NameFor(HttpContext http);

    /// <summary>
    /// The names a session cookie is read from for this request, the one to write first. A <c>__Host-</c> name counts only
    /// when the cookie is spelled exactly like that: ASP.NET's cookie collection ignores case, so the reader must check the
    /// raw <c>Cookie</c> header, as HomePort's cookie manager does, or a cookie set without the prefix's rules could pass.
    /// </summary>
    IReadOnlyList<string> AcceptedNames(HttpContext http);
}

/// <summary>
/// <c>__Host-&lt;name&gt;</c> (Secure, Path=/, no Domain, so a sibling subdomain can neither receive it nor plant one) over
/// https and for the https public address's own host (a proxy that doesn't pass the scheme on), else the plain name.
/// Host names are compared in ASCII (<see cref="HostNames"/>), as HomePort's <c>SessionCookie</c> does.
/// </summary>
/// <param name="name">The cookie's plain name, for example <c>rigging_session</c>.</param>
/// <param name="publicUrl">The app's public address now, read on each request, or null when it has none.</param>
public sealed class HostOnlySessionCookieNames(string name, Func<HttpContext, string?> publicUrl) : ISessionCookieNames
{
    /// <summary>The prefix browsers hold to host-only, Secure, Path=/ cookies.</summary>
    public const string SecurePrefix = "__Host-";

    /// <inheritdoc />
    public string NameFor(HttpContext http) => UsesSecureName(http) ? SecurePrefix + name : name;

    /// <inheritdoc />
    public IReadOnlyList<string> AcceptedNames(HttpContext http) => [NameFor(http)];

    private bool UsesSecureName(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (http.Request.IsHttps)
        {
            return true;
        }

        return Uri.TryCreate(publicUrl(http), UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps &&
            string.Equals(url.HostName(), HostNames.Ascii(http.Request.Host.Host), StringComparison.OrdinalIgnoreCase);
    }
}
