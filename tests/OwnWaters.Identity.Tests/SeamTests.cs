using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace OwnWaters.Identity.Tests;

/// <summary>The seams each app provides: settings, secrets, protection names, cookie names, host names and audit.</summary>
public sealed class SeamTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly string DataFolder = Path.Combine(Path.GetTempPath(), "ownwaters-data");

    // Settings

    private sealed class SigninSettings
    {
        public bool AllowRegistration { get; set; }

        public int RememberDays { get; set; } = 30;
    }

    private sealed class MemorySettings : IIdentitySettingsStore
    {
        private int _version;

        public Dictionary<string, StoredSettings> Rows { get; } = [];

        /// <summary>Runs once before the next write, as another save getting in between.</summary>
        public Action? BeforeNextWrite { get; set; }

        public Task<StoredSettings?> ReadAsync(string section, CancellationToken cancellationToken = default) =>
            Task.FromResult(Rows.GetValueOrDefault(section));

        public Task<bool> WriteAsync(string section, string json, string? expectedVersion, CancellationToken cancellationToken = default)
        {
            var before = BeforeNextWrite;
            BeforeNextWrite = null;
            before?.Invoke();
            if (Rows.GetValueOrDefault(section)?.Version != expectedVersion)
            {
                return Task.FromResult(false);
            }

            Put(section, json);
            return Task.FromResult(true);
        }

        public void Put(string section, string json) => Rows[section] = new(json, $"v{++_version}");
    }

    [Fact]
    public async Task Settings_never_saved_read_as_defaults_and_save_as_web_json()
    {
        var store = new MemorySettings();

        var read = await IdentitySettings.GetAsync<SigninSettings>(store, "signin", Cancel);
        Assert.Equal((30, null), (read.Value.RememberDays, read.Version));

        Assert.True(await IdentitySettings.SaveAsync(store, "signin", new SigninSettings { AllowRegistration = true }, read.Version, cancellationToken: Cancel));
        Assert.Equal("""{"allowRegistration":true,"rememberDays":30}""", store.Rows["signin"].Json);
    }

    [Fact]
    public async Task A_save_keeps_the_fields_the_library_does_not_know()
    {
        var store = new MemorySettings();
        store.Put("signin", """{"AllowRegistration":false,"rememberDays":7,"organizrCookie":{"domain":"example.com"},"note":null}""");
        var read = await IdentitySettings.GetAsync<SigninSettings>(store, "signin", Cancel);
        Assert.Equal(7, read.Value.RememberDays);

        read.Value.AllowRegistration = true;
        Assert.True(await IdentitySettings.SaveAsync(store, "signin", read.Value, read.Version, cancellationToken: Cancel));

        Assert.Equal("""{"allowRegistration":true,"rememberDays":7,"organizrCookie":{"domain":"example.com"},"note":null}""", store.Rows["signin"].Json);
    }

    [Fact]
    public async Task A_save_from_an_old_read_is_refused_and_changes_nothing()
    {
        var store = new MemorySettings();
        store.Put("signin", """{"rememberDays":7}""");
        var read = await IdentitySettings.GetAsync<SigninSettings>(store, "signin", Cancel);
        store.Put("signin", """{"rememberDays":14}""");

        Assert.False(await IdentitySettings.SaveAsync(store, "signin", read.Value, read.Version, cancellationToken: Cancel));
        Assert.Equal("""{"rememberDays":14}""", store.Rows["signin"].Json);

        // Another save between the read and the write is caught by the store's own check.
        read = await IdentitySettings.GetAsync<SigninSettings>(store, "signin", Cancel);
        store.BeforeNextWrite = () => store.Put("signin", """{"rememberDays":21}""");
        Assert.False(await IdentitySettings.SaveAsync(store, "signin", read.Value, read.Version, cancellationToken: Cancel));
        Assert.Equal("""{"rememberDays":21}""", store.Rows["signin"].Json);
    }

    [Fact]
    public async Task A_save_anyway_tries_again_and_still_keeps_unknown_fields()
    {
        var store = new MemorySettings();
        store.Put("signin", """{"rememberDays":7}""");
        store.BeforeNextWrite = () => store.Put("signin", """{"rememberDays":7,"extra":1}""");

        await IdentitySettings.SaveAnywayAsync(store, "signin", new SigninSettings { RememberDays = 1 }, cancellationToken: Cancel);

        Assert.Equal("""{"allowRegistration":false,"rememberDays":1,"extra":1}""", store.Rows["signin"].Json);
    }

    [Fact]
    public async Task A_field_stored_twice_reads_and_saves_as_the_last_one_with_a_warning()
    {
        var store = new MemorySettings();
        store.Put("signin", """{"rememberDays":7,"rememberDays":8,"organizrCookie":"a","organizrCookie":"b"}""");
        var logger = new ListLogger();

        var read = await IdentitySettings.GetAsync<SigninSettings>(store, "signin", Cancel);
        Assert.Equal(8, read.Value.RememberDays);
        Assert.True(await IdentitySettings.SaveAsync(store, "signin", read.Value, read.Version, logger, Cancel));

        Assert.Equal("""{"allowRegistration":false,"rememberDays":8,"organizrCookie":"b"}""", store.Rows["signin"].Json);
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Contains("organizrCookie", warning.Message, StringComparison.Ordinal);
    }

    private sealed class PictureSettings
    {
        public string Folder { get; set; } = "pictures";
    }

    [Fact]
    public async Task The_checked_read_refuses_a_null_where_the_class_has_none_as_in_homeport()
    {
        var store = new MemorySettings();
        store.Put("pictures", """{"folder":null}""");

        Assert.Null((await IdentitySettings.GetAsync<PictureSettings>(store, "pictures", Cancel)).Value.Folder);
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => IdentitySettings.GetCheckedAsync<PictureSettings>(store, "pictures", Cancel));
        store.Put("pictures", """{"folder":"faces"}""");
        Assert.Equal("faces", (await IdentitySettings.GetCheckedAsync<PictureSettings>(store, "pictures", Cancel)).Value.Folder);
    }

    // Secrets

    private sealed class MemorySecrets : IIdentitySecretStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public Task<string?> GetAsync(string name, CancellationToken cancellationToken = default) => Task.FromResult(Values.GetValueOrDefault(name));

        public Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default) => Task.FromResult(Values.ContainsKey(name));

        public Task SetAsync(string name, string plaintext, CancellationToken cancellationToken = default)
        {
            Values[name] = plaintext;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string name, CancellationToken cancellationToken = default)
        {
            Values.Remove(name);
            return Task.CompletedTask;
        }

        public Task<string?> ResolveAsync(string name, string? settingValue, CancellationToken cancellationToken = default) =>
            IdentitySecrets.ResolveAsync(this, name, settingValue, Rules, Logger, "Rigging", cancellationToken);

        public ListLogger Logger { get; } = new();

        public SecretFileRules Rules { get; set; } = new();
    }

    /// <summary>A secrets folder with a refused folder in it, a data folder and a folder outside both, removed afterwards.</summary>
    private sealed class SecretFolders : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("ownwaters-secrets-").FullName;

        public string Private => Path.Combine(Root, "private");

        public string Data { get; } = Directory.CreateTempSubdirectory("ownwaters-data-").FullName;

        public string Outside { get; } = Directory.CreateTempSubdirectory("ownwaters-outside-").FullName;

        public SecretFileRules Rules => new() { Roots = [Root], Refused = [Private], DataFolder = Data };

        public SecretFolders()
        {
            Directory.CreateDirectory(Private);
            File.WriteAllText(Path.Combine(Root, "client"), "from-file \n");
            File.WriteAllText(Path.Combine(Private, "note"), "private");
            File.WriteAllText(Path.Combine(Data, "key.xml"), "key");
            File.WriteAllText(Path.Combine(Outside, "other"), "other");
        }

        public void Dispose()
        {
            Directory.Delete(Root, recursive: true);
            Directory.Delete(Data, recursive: true);
            Directory.Delete(Outside, recursive: true);
        }
    }

    [Fact]
    public async Task A_client_secret_can_come_from_a_file_under_the_secret_folders()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };
        store.Values["oidc.entra.clientSecret"] = "stored";

        Assert.Equal("stored", await store.ResolveAsync("oidc.entra.clientSecret", null, Cancel));
        Assert.Equal("stored", await store.ResolveAsync("oidc.entra.clientSecret", "", Cancel));
        Assert.Equal("from-file", await store.ResolveAsync("oidc.entra.clientSecret", "file:" + Path.Combine(folders.Root, "client"), Cancel));
        Assert.Empty(store.Logger.Entries);
    }

    [Fact]
    public async Task A_file_secret_outside_the_folders_is_refused_like_a_missing_one()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };
        string[] refused =
        [
            Path.Combine(folders.Outside, "other"),
            Path.Combine(folders.Data, "key.xml"),
            Path.Combine(folders.Private, "note"),
            folders.Root + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar + Path.GetFileName(folders.Outside) + Path.DirectorySeparatorChar + "other",
            Path.Combine(folders.Root, "missing"),
            folders.Root,
            "relative/client",
            @"\\server\share\client",
            @"\\?\C:\secrets\client",
            @"\\.\pipe\client",
            "//server/share/client",
        ];
        foreach (var path in refused)
        {
            Assert.Null(await store.ResolveAsync("oidc.entra.clientSecret", "file:" + path, Cancel));
        }

        // One message for all of them, so the setting can't tell a refused file from a missing one.
        Assert.Equal(refused.Length, store.Logger.Entries.Count);
        Assert.Single(store.Logger.Entries.Zip(refused, (entry, path) => entry.Message.Replace(path, "<path>", StringComparison.Ordinal)).Distinct());
    }

    [Fact]
    public async Task The_default_folder_is_run_secrets_only()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets();

        Assert.Equal(["/run/secrets"], store.Rules.Roots);
        Assert.Null(await store.ResolveAsync("oidc.entra.clientSecret", "file:" + Path.Combine(folders.Root, "client"), Cancel));
    }

    [Fact]
    public async Task A_link_in_the_secret_folder_is_checked_where_it_really_leads()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };
        var outward = Path.Combine(folders.Root, "outward");
        var inward = Path.Combine(folders.Root, "inward");
        var toData = Path.Combine(folders.Root, "folder");
        try
        {
            File.CreateSymbolicLink(outward, Path.Combine(folders.Outside, "other"));
            File.CreateSymbolicLink(inward, Path.Combine(folders.Root, "client"));
            Directory.CreateSymbolicLink(toData, folders.Data);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Skip("This machine can't create links.");
        }

        Assert.Null(await store.ResolveAsync("s", "file:" + outward, Cancel));
        Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(toData, "key.xml"), Cancel));
        Assert.Equal("from-file", await store.ResolveAsync("s", "file:" + inward, Cancel));
    }

    [Fact]
    public async Task A_pasted_client_secret_is_trimmed_and_a_password_is_kept_as_typed()
    {
        var store = new MemorySecrets();

        await IdentitySecrets.ApplyAsync(store, "oidc.entra.clientSecret", "  abc123\n", Cancel);
        await IdentitySecrets.ApplyAsync(store, "ldap.bindPassword", " pass word ", Cancel);
        await IdentitySecrets.ApplyAsync(store, "unmapped.clientSecret", " x ", Cancel);

        Assert.Equal("abc123", store.Values["oidc.entra.clientSecret"]);
        Assert.Equal(" pass word ", store.Values["ldap.bindPassword"]);
        Assert.Equal(" x ", store.Values["unmapped.clientSecret"]);
    }

    [Theory]
    [InlineData(null, "kept")]
    [InlineData("***Secure***", "kept")]
    [InlineData("  ***Secure***\n", "kept")]
    [InlineData("", null)]
    [InlineData(" \n", null)]
    [InlineData("new", "new")]
    public async Task The_mask_keeps_a_secret_and_an_empty_value_removes_it(string? submitted, string? after)
    {
        var store = new MemorySecrets();
        store.Values["oidc.ship.clientSecret"] = "kept";

        await IdentitySecrets.ApplyAsync(store, "oidc.ship.clientSecret", submitted, Cancel);

        Assert.Equal(after, store.Values.GetValueOrDefault("oidc.ship.clientSecret"));
    }

    // Protection names

    [Fact]
    public void HomePorts_names_are_the_ones_it_uses_today()
    {
        var names = IdentityProtectionNames.HomePort;

        Assert.Null(names.Problem());
        Assert.Equal("users.7.", names.UserSecrets(7));
        Assert.Equal("users.7.totpSecret", names.TotpSecret(7));
        Assert.Equal("oidc.entra.clientSecret", names.ClientSecret("oidc.entra"));
        Assert.Equal(
            ["ldap.bindPassword", "oidc-entra-client.pfx.protected", "HomePort.Oidc.EntraCertificate", "HomePort.Oidc.State", "HomePort.Oidc.IdTokenHint",
             "HomePort.SignIn.TwoFactorPending", "HomePort.Totp.Enroll.v2", "sso-settings-code", "link-code"],
            [names.LdapBindPasswordSecret, names.EntraCertificateFileName, names.EntraCertificatePurpose, names.OidcStatePurpose, names.IdTokenHintPurpose,
             names.TwoFactorPendingPurpose, names.TotpEnrollPurpose, names.SsoSettingsCodePurpose, names.LinkCodePurpose]);
    }

    [Fact]
    public void Blank_names_and_a_purpose_used_twice_are_refused()
    {
        var home = IdentityProtectionNames.HomePort;
        Assert.Contains("LdapBindPasswordSecret", Copy(home, ldap: " ").Problem(), StringComparison.Ordinal);
        Assert.NotNull(Copy(home, enroll: home.OidcStatePurpose).Problem());

        static IdentityProtectionNames Copy(IdentityProtectionNames from, string? ldap = null, string? enroll = null) => new()
        {
            UserSecretPrefix = from.UserSecretPrefix,
            TotpSecretSuffix = from.TotpSecretSuffix,
            LdapBindPasswordSecret = ldap ?? from.LdapBindPasswordSecret,
            ClientSecretSuffix = from.ClientSecretSuffix,
            EntraCertificateFileName = from.EntraCertificateFileName,
            EntraCertificatePurpose = from.EntraCertificatePurpose,
            OidcStatePurpose = from.OidcStatePurpose,
            IdTokenHintPurpose = from.IdTokenHintPurpose,
            TwoFactorPendingPurpose = from.TwoFactorPendingPurpose,
            TotpEnrollPurpose = enroll ?? from.TotpEnrollPurpose,
            SsoSettingsCodePurpose = from.SsoSettingsCodePurpose,
            LinkCodePurpose = from.LinkCodePurpose,
        };
    }

    // Host names (ported from HomePort's HostNameTests)

    [Theory]
    [InlineData("https://app.example.com/", "app.example.com", true)]
    [InlineData("https://bücher.example/", "xn--bcher-kva.example", true)]
    [InlineData("https://xn--bcher-kva.example/", "xn--bcher-kva.example", true)]
    [InlineData("http://my_nas:8080/", "my_nas", true)]
    [InlineData("https://app-.example.com/", "app-.example.com", true)]
    [InlineData("http://192.168.1.10/", "192.168.1.10", true)]
    [InlineData("http://[fe80::1]/", "fe80::1", true)]
    [InlineData("https://xn--ü.example/", "xn--ü.example", false)]
    [InlineData("https://-bücher.example/", "-bücher.example", false)]
    public void A_host_name_is_read_without_an_exception(string address, string name, bool valid)
    {
        var uri = new Uri(address);

        Assert.Equal((name, valid), (uri.HostName(), uri.HasValidHost()));
    }

    [Theory]
    [InlineData("example.com", "example.com")]
    [InlineData("bücher.example", "xn--bcher-kva.example")]
    [InlineData("ｅｘａｍｐｌｅ.com", "ｅｘａｍｐｌｅ.com")]
    [InlineData("", "")]
    public void A_request_host_is_compared_in_ascii_and_a_lookalike_stays_itself(string name, string ascii) =>
        Assert.Equal(ascii, HostNames.Ascii(name));

    [Theory]
    [InlineData("xn--bcher-kva.example", "bücher.example")]
    [InlineData("example.com", "example.com")]
    [InlineData("xn--ü.example", null)]
    public void An_ascii_name_reads_back_only_when_it_is_written_the_right_way(string ascii, string? readable) =>
        Assert.Equal(readable, HostNames.Readable(ascii));

    // Cookie names

    [Theory]
    [InlineData(true, "app.example.com", null, "__Host-rigging_session")]
    [InlineData(false, "app.example.com", "https://app.example.com/", "__Host-rigging_session")]
    [InlineData(false, "bücher.example", "https://xn--bcher-kva.example/", "__Host-rigging_session")]
    [InlineData(false, "10.0.0.5", "https://app.example.com/", "rigging_session")]
    [InlineData(false, "app.example.com", "http://app.example.com/", "rigging_session")]
    [InlineData(false, "app.example.com", null, "rigging_session")]
    public void The_session_cookie_is_host_only_over_https_and_for_the_https_public_host(bool https, string host, string? publicUrl, string expected)
    {
        var http = new DefaultHttpContext();
        http.Request.IsHttps = https;
        http.Request.Host = new HostString(host);
        var names = new HostOnlySessionCookieNames("rigging_session", _ => publicUrl);

        Assert.Equal(expected, names.NameFor(http));
        Assert.Equal([expected], names.AcceptedNames(http));
    }

    // Audit

    private sealed class AuditRow
    {
        public long Id { get; set; }

        public required string Action { get; set; }

        public string? Detail { get; set; }

        public DateTime Time { get; set; }
    }

    private sealed class AuditDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<AuditRow>();
        }
    }

    private sealed class RowAudit : IIdentityAudit
    {
        public void Add(IIdentityDb db, IdentityAuditEntry entry) =>
            ((DbContext)db).Set<AuditRow>().Add(new AuditRow { Action = entry.Action, Detail = entry.Detail, Time = entry.Time });
    }

    [Fact]
    public async Task The_reserved_guest_email_is_cleared_with_an_audit_entry_in_the_same_save()
    {
        using var temp = new TempDatabase();
        await using var db = new AuditDb(temp.Options);
        await db.Database.EnsureCreatedAsync(Cancel);
        db.Users.AddRange(new User { Username = "ann", Email = " GUEST@guest.com " }, new User { Username = "bob", Email = "bob@example.test" });
        await db.SaveChangesAsync(Cancel);

        Assert.Equal(1, await IdentityStartup.ClearReservedEmailsAsync(db, new RowAudit(), TimeProvider.System, NullLogger.Instance, Cancel));
        Assert.Equal(0, await IdentityStartup.ClearReservedEmailsAsync(db, new RowAudit(), TimeProvider.System, NullLogger.Instance, Cancel));

        Assert.Null((await db.Users.AsNoTracking().SingleAsync(u => u.Username == "ann", Cancel)).Email);
        var row = await db.Set<AuditRow>().SingleAsync(Cancel);
        Assert.Equal("user.update", row.Action);
        Assert.StartsWith("user 1 (ann): email guest@guest.com cleared", row.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task When_the_save_fails_neither_the_change_nor_its_audit_entry_is_written()
    {
        using var temp = new TempDatabase();
        await using (var setup = new AuditDb(temp.Options))
        {
            await setup.Database.EnsureCreatedAsync(Cancel);
            setup.Users.Add(new User { Username = "ann", Email = "guest@guest.com" });
            await setup.SaveChangesAsync(Cancel);
            await setup.Database.ExecuteSqlRawAsync("CREATE TRIGGER no_audit BEFORE INSERT ON AuditRow BEGIN SELECT RAISE(ABORT, 'full'); END", Cancel);
        }

        await using var db = new AuditDb(temp.Options);
        await Assert.ThrowsAsync<DbUpdateException>(() => IdentityStartup.ClearReservedEmailsAsync(db, new RowAudit(), TimeProvider.System, NullLogger.Instance, Cancel));

        SqliteConnection.ClearAllPools();
        await using var after = new AuditDb(temp.Options);
        Assert.Equal("guest@guest.com", (await after.Users.AsNoTracking().SingleAsync(Cancel)).Email);
        Assert.False(await after.Set<AuditRow>().AnyAsync(Cancel));
    }

    // Registration

    [Fact]
    public void Startup_names_every_seam_the_app_left_out()
    {
        var services = new ServiceCollection();
        services.AddOwnWatersIdentity(DataFolder, o =>
        {
            o.AppName = "Rigging";
            o.ProtectionNames = IdentityProtectionNames.HomePort;
        });
        services.AddSingleton<IIdentitySecretStore, MemorySecrets>();
        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => IdentityServices.CheckSeams(provider));

        Assert.Equal("The app must register IIdentityDb, IAccessGenerationStore, ISessionCookieNames, IIdentitySettingsStore, IIdentityAudit for OwnWaters.Identity.", error.Message);
    }

    [Fact]
    public void Startup_refuses_options_without_an_app_name_or_protection_names()
    {
        var services = new ServiceCollection();
        services.AddOwnWatersIdentity(DataFolder, _ => { });
        foreach (var seam in IdentityServices.RequiredSeams)
        {
            services.AddSingleton(seam, _ => null!);
        }

        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(() => IdentityServices.CheckSeams(provider));
        Assert.Equal(2, error.Failures.Count());
    }

    private static ServiceCollection Registered(TempDatabase temp, Func<DbContextOptions, TestDb> context, bool fill, SecretFileRules? secretFiles = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOwnWatersIdentity(DataFolder, o =>
        {
            o.AppName = "Rigging";
            o.ProtectionNames = IdentityProtectionNames.HomePort;
            o.FillIdentifiersAtStart = fill;
            o.SecretFiles = secretFiles ?? new();
        });
        services.AddScoped<IIdentityDb>(_ => context(temp.Options));
        services.AddSingleton<IAccessGenerationStore>(_ => null!);
        services.AddSingleton<ISessionCookieNames>(_ => null!);
        services.AddSingleton<IIdentitySettingsStore, MemorySettings>();
        services.AddSingleton<IIdentitySecretStore, MemorySecrets>();
        services.AddSingleton<IIdentityAudit, RowAudit>();
        return services;
    }

    private static Task StartAsync(ServiceProvider provider) =>
        Assert.Single(provider.GetServices<IHostedService>()).StartAsync(Cancel);

    [Fact]
    public async Task The_host_runs_the_startup_checks_and_with_the_option_the_fill()
    {
        using var temp = new TempDatabase();
        await using (var setup = new AuditDb(temp.Options))
        {
            await setup.Database.EnsureCreatedAsync(Cancel);
            setup.Users.Add(new User { Username = "ann", Email = "guest@guest.com" });
            await setup.SaveChangesAsync(Cancel);
            await setup.UserIdentifiers.ExecuteDeleteAsync(Cancel); // access-checked: a test emptying the index to refill
        }

        await using (var provider = Registered(temp, options => new AuditDb(options), fill: false).BuildServiceProvider())
        {
            await StartAsync(provider);
        }

        await using (var db = new AuditDb(temp.Options))
        {
            Assert.False(await db.UserIdentifiers.AnyAsync(Cancel));
        }

        await using (var provider = Registered(temp, options => new AuditDb(options), fill: true).BuildServiceProvider())
        {
            await StartAsync(provider);
        }

        await using (var db = new AuditDb(temp.Options))
        {
            Assert.True(await db.UserIdentifiers.AnyAsync(Cancel));
            Assert.Null((await db.Users.SingleAsync(Cancel)).Email);
        }
    }

    private sealed class NoInterceptorDb(DbContextOptions options) : TestDb(options)
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }
    }

    [Fact]
    public async Task The_host_does_not_start_when_a_startup_check_fails()
    {
        using var temp = new TempDatabase();
        await using (var provider = Registered(temp, options => new NoInterceptorDb(options), fill: false).BuildServiceProvider())
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(provider));
            Assert.Contains("AccessGeneration.Interceptor", error.Message, StringComparison.Ordinal);
        }

        var services = Registered(temp, options => new TestDb(options), fill: false);
        services.RemoveAll<IIdentityAudit>();
        await using (var provider = services.BuildServiceProvider())
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(provider));
            Assert.Contains("IIdentityAudit", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Bad_secret_roots_are_listed_with_why()
    {
        var data = Path.GetFullPath(DataFolder);
        var parent = Path.GetDirectoryName(data)!;
        var good = Path.Combine(parent, "ownwaters-secret-root");
        var rules = new SecretFileRules
        {
            DataFolder = data,
            Roots = [good, "/", @"C:\", data, parent, Path.Combine(data, "inner"), "relative", @"\\server\share", @"\\?\C:\x", @"\\.\pipe\x", good + "/../x"],
        };

        var problems = rules.Check();

        Assert.DoesNotContain(problems, p => p.Root == good);
        Assert.Equal(rules.Roots.Count - 1, problems.Count);
        Assert.Contains(problems, p => p.Root == data && p.Reason == "contains the app's data folder");
        Assert.Contains(problems, p => p.Root == parent && p.Reason == "contains the app's data folder");
        Assert.Contains(problems, p => p.Root == Path.Combine(data, "inner") && p.Reason == "is inside the app's data folder");
        Assert.Contains(problems, p => p.Root == @"\\server\share" && p.Reason == "is a network or device path");
        Assert.Contains(problems, p => p.Root == "relative" && p.Reason == "is not a full path");
        Assert.Contains(problems, p => p.Root == (OperatingSystem.IsWindows() ? @"C:\" : "/") && p.Reason == "is a filesystem root");
    }

    [Fact]
    public async Task A_file_under_a_dropped_root_is_refused_and_good_roots_still_work()
    {
        using var folders = new SecretFolders();
        var holder = Directory.CreateTempSubdirectory("ownwaters-holder-").FullName;
        try
        {
            // A root that contains the data folder is dropped, so a file next to the data folder isn't read.
            var data = Directory.CreateDirectory(Path.Combine(holder, "data")).FullName;
            File.WriteAllText(Path.Combine(holder, "near"), "near");
            var store = new MemorySecrets { Rules = new() { Roots = [holder, folders.Root], DataFolder = data } };

            Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(holder, "near"), Cancel));
            Assert.Equal("from-file", await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, "client"), Cancel));

            // Without a data folder, nothing is read.
            store.Rules = new() { Roots = [folders.Root] };
            Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, "client"), Cancel));
        }
        finally
        {
            Directory.Delete(holder, recursive: true);
        }
    }

    [Fact]
    public async Task The_data_folder_is_required_and_always_refused()
    {
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddOwnWatersIdentity("relative", _ => { }));

        using var folders = new SecretFolders();
        var services = new ServiceCollection();
        services.AddOwnWatersIdentity(folders.Data, o =>
        {
            o.AppName = "Rigging";
            o.ProtectionNames = IdentityProtectionNames.HomePort;
            o.SecretFiles = new() { Roots = [folders.Root], DataFolder = folders.Outside };
        });
        using var provider = services.BuildServiceProvider();
        var rules = provider.GetRequiredService<IOptions<OwnWatersIdentityOptions>>().Value.SecretFiles;

        Assert.Equal(folders.Data, rules.DataFolder);
        var store = new MemorySecrets { Rules = rules };
        Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(folders.Data, "key.xml"), Cancel));
    }

    [Fact]
    public async Task A_bad_secret_root_is_reported_and_only_stops_the_host_when_asked()
    {
        using var temp = new TempDatabase();
        await using (var setup = new AuditDb(temp.Options))
        {
            await setup.Database.EnsureCreatedAsync(Cancel);
        }

        var ignore = Registered(temp, options => new AuditDb(options), fill: false, new() { Roots = ["/run/secrets", "relative"] });
        await using (var provider = ignore.BuildServiceProvider())
        {
            await StartAsync(provider);
            var problem = Assert.Single(provider.GetRequiredService<IdentityStartupReport>().SecretRootProblems);
            Assert.Equal(("relative", "is not a full path"), (problem.Root, problem.Reason));
        }

        var stop = Registered(temp, options => new AuditDb(options), fill: false, new() { Roots = ["relative"], OnBadRoot = BadSecretRoot.Stop });
        await using (var provider = stop.BuildServiceProvider())
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(provider));
            Assert.Contains("relative", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_link_that_leaves_the_root_is_refused_even_if_it_comes_back()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };
        var back = Path.Combine(folders.Outside, "back");
        var hop = Path.Combine(folders.Root, "hop");
        var round = Path.Combine(folders.Root, "round");
        var near = Path.Combine(folders.Root, "near");
        try
        {
            // Out to a link outside that points back in.
            File.CreateSymbolicLink(back, Path.Combine(folders.Root, "client"));
            File.CreateSymbolicLink(hop, back);
            // Relative, up out of the root and down into it again.
            File.CreateSymbolicLink(round, Path.Combine("..", Path.GetFileName(folders.Root), "client"));
            File.CreateSymbolicLink(near, "client");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Skip("This machine can't create links.");
        }

        Assert.Null(await store.ResolveAsync("s", "file:" + hop, Cancel));
        Assert.Null(await store.ResolveAsync("s", "file:" + round, Cancel));
        Assert.Equal("from-file", await store.ResolveAsync("s", "file:" + near, Cancel));
    }

    [Fact]
    public async Task Only_a_small_non_empty_regular_file_is_read()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };
        File.WriteAllText(Path.Combine(folders.Root, "empty"), "");
        File.WriteAllText(Path.Combine(folders.Root, "blank"), "  \n\t\n");
        File.WriteAllText(Path.Combine(folders.Root, "largest"), new string('a', 64 * 1024));
        File.WriteAllText(Path.Combine(folders.Root, "large"), new string('a', (64 * 1024) + 1));
        Directory.CreateDirectory(Path.Combine(folders.Root, "folder"));

        foreach (var name in new[] { "empty", "blank", "large", "folder" })
        {
            Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, name), Cancel));
        }

        Assert.Equal(4, store.Logger.Entries.Count);
        Assert.Equal(64 * 1024, (await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, "largest"), Cancel))!.Length);
    }

    [Fact]
    public async Task A_named_pipe_is_never_opened()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Skip("Named pipes in a folder are a Linux test.");
        }

        using var folders = new SecretFolders();
        var fifo = Path.Combine(folders.Root, "pipe");
        using (var mkfifo = System.Diagnostics.Process.Start("mkfifo", fifo))
        {
            await mkfifo.WaitForExitAsync(Cancel);
        }

        var store = new MemorySecrets { Rules = folders.Rules };
        var read = store.ResolveAsync("s", "file:" + fifo, Cancel);
        Assert.Same(read, await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(10), Cancel)));
        Assert.Null(await read);
    }

    [Fact]
    public void The_default_root_is_skipped_quietly_where_it_does_not_apply()
    {
        var rules = new SecretFileRules { DataFolder = Path.GetFullPath(DataFolder) };

        Assert.Empty(rules.Check());
    }

    [Fact]
    public async Task A_path_is_logged_safely()
    {
        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };

        Assert.Null(await store.ResolveAsync("s", "file:" + folders.Root + "/x\nwarn: forged line\r", Cancel));

        var message = Assert.Single(store.Logger.Entries).Message;
        Assert.DoesNotContain('\n', message);
        Assert.DoesNotContain('\r', message);
        Assert.Contains(@"\u000a", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_windows_stream_name_is_refused()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Alternate data streams are a Windows test.");
        }

        using var folders = new SecretFolders();
        var store = new MemorySecrets { Rules = folders.Rules };

        Assert.Null(SecretPaths.FullPath(Path.Combine(folders.Root, "client:alt")));
        Assert.Null(SecretPaths.FullPath(@"C:relative"));
        Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, "client:alt"), Cancel));
        Assert.Null(await store.ResolveAsync("s", "file:" + Path.Combine(folders.Root, "client::$DATA"), Cancel));
    }

    [Fact]
    public void The_open_handle_says_where_it_really_leads()
    {
        using var folders = new SecretFolders();
        var file = Path.Combine(folders.Root, "client");

        using var handle = SecretHandle.Open(file);
        Assert.NotNull(handle);
        var real = SecretHandle.RealPathOf(handle);
        Assert.Equal(SecretPaths.RealFolder(file), real, ignoreCase: OperatingSystem.IsWindows());
    }

    [Fact]
    public void A_folder_is_not_opened_as_a_secret()
    {
        using var folders = new SecretFolders();

        if (OperatingSystem.IsWindows())
        {
            Assert.ThrowsAny<Exception>(() => SecretHandle.Open(folders.Private)?.Dispose());
        }
        else
        {
            Assert.Null(SecretHandle.Open(folders.Private));
        }
    }
}
