namespace OwnWaters.Identity;

/// <summary>
/// Every Data Protection purpose string and secret name the library's code uses. They're the app's, never the
/// library's: renaming one would make stored secrets unreadable (the Entra certificate, so Entra sign-in breaks) and
/// fail sign-ins and two-factor setups in progress. HomePort passes <see cref="HomePort"/>, today's exact values;
/// Rigging passes its own.
/// </summary>
public sealed class IdentityProtectionNames
{
    /// <summary>The start of a user's secret names, before the user's id: <c>users.</c> gives <c>users.7.totpSecret</c>.</summary>
    public required string UserSecretPrefix { get; init; }

    /// <summary>The end of a user's two-factor secret name, after <see cref="UserSecretPrefix"/> and the id.</summary>
    public required string TotpSecretSuffix { get; init; }

    /// <summary>The secret name of the LDAP bind password.</summary>
    public required string LdapBindPasswordSecret { get; init; }

    /// <summary>The end of a single sign-on provider's client secret name, after its settings section and a dot.</summary>
    public required string ClientSecretSuffix { get; init; }

    /// <summary>The file in the app's <c>keys</c> folder that holds the Entra certificate (not in the secret store).</summary>
    public required string EntraCertificateFileName { get; init; }

    /// <summary>The purpose the Entra certificate file is protected with.</summary>
    public required string EntraCertificatePurpose { get; init; }

    /// <summary>The purpose of the sign-in state during single sign-on.</summary>
    public required string OidcStatePurpose { get; init; }

    /// <summary>The purpose of the ID token hint kept for sign-out.</summary>
    public required string IdTokenHintPurpose { get; init; }

    /// <summary>The purpose of the two-factor step between the password and the code.</summary>
    public required string TwoFactorPendingPurpose { get; init; }

    /// <summary>The purpose of a two-factor setup in progress (time-limited).</summary>
    public required string TotpEnrollPurpose { get; init; }

    /// <summary>The fresh-code name for single sign-on settings.</summary>
    public required string SsoSettingsCodePurpose { get; init; }

    /// <summary>The fresh-code name for linking an account.</summary>
    public required string LinkCodePurpose { get; init; }

    /// <summary>HomePort's values today, unchanged. Checked against HomePort's code by its switch PR.</summary>
    public static IdentityProtectionNames HomePort { get; } = new()
    {
        UserSecretPrefix = "users.",
        TotpSecretSuffix = "totpSecret",
        LdapBindPasswordSecret = "ldap.bindPassword",
        ClientSecretSuffix = "clientSecret",
        EntraCertificateFileName = "oidc-entra-client.pfx.protected",
        EntraCertificatePurpose = "HomePort.Oidc.EntraCertificate",
        OidcStatePurpose = "HomePort.Oidc.State",
        IdTokenHintPurpose = "HomePort.Oidc.IdTokenHint",
        TwoFactorPendingPurpose = "HomePort.SignIn.TwoFactorPending",
        TotpEnrollPurpose = "HomePort.Totp.Enroll.v2",
        SsoSettingsCodePurpose = "sso-settings-code",
        LinkCodePurpose = "link-code",
    };

    /// <summary>Every secret of a user starts with this, for example to clear them all: <c>users.7.</c>.</summary>
    public string UserSecrets(int userId) => $"{UserSecretPrefix}{userId.ToString(System.Globalization.CultureInfo.InvariantCulture)}.";

    /// <summary>A user's two-factor secret name: <c>users.7.totpSecret</c>.</summary>
    public string TotpSecret(int userId) => UserSecrets(userId) + TotpSecretSuffix;

    /// <summary>A single sign-on provider's client secret name: <c>&lt;section&gt;.clientSecret</c>.</summary>
    public string ClientSecret(string section)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        return $"{section}.{ClientSecretSuffix}";
    }

    /// <summary>What's wrong with these names, or null: none may be blank, and no two purposes may be the same.</summary>
    public string? Problem()
    {
        (string Name, string Value)[] all =
        [
            (nameof(UserSecretPrefix), UserSecretPrefix), (nameof(TotpSecretSuffix), TotpSecretSuffix),
            (nameof(LdapBindPasswordSecret), LdapBindPasswordSecret), (nameof(ClientSecretSuffix), ClientSecretSuffix),
            (nameof(EntraCertificateFileName), EntraCertificateFileName), (nameof(EntraCertificatePurpose), EntraCertificatePurpose),
            (nameof(OidcStatePurpose), OidcStatePurpose), (nameof(IdTokenHintPurpose), IdTokenHintPurpose),
            (nameof(TwoFactorPendingPurpose), TwoFactorPendingPurpose), (nameof(TotpEnrollPurpose), TotpEnrollPurpose),
            (nameof(SsoSettingsCodePurpose), SsoSettingsCodePurpose), (nameof(LinkCodePurpose), LinkCodePurpose),
        ];
        if (all.FirstOrDefault(entry => string.IsNullOrWhiteSpace(entry.Value)) is { Name: { } blank })
        {
            return $"{blank} is blank.";
        }

        string[] purposes = [EntraCertificatePurpose, OidcStatePurpose, IdTokenHintPurpose, TwoFactorPendingPurpose, TotpEnrollPurpose, SsoSettingsCodePurpose, LinkCodePurpose];
        return purposes.Distinct(StringComparer.Ordinal).Count() == purposes.Length ? null : "Two purposes are the same.";
    }
}
