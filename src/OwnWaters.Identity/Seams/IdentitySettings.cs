using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace OwnWaters.Identity;

/// <summary>
/// Reads and saves the library's settings through the app's <see cref="IIdentitySettingsStore"/>. Pages and the admin API
/// call the same save (HomePort #330), so they agree on every rule:
/// <list type="bullet">
/// <item>fields the library's class doesn't have (HomePort keeps its Organizr cookie options in the sign-in section) are
/// kept on every write, never dropped;</item>
/// <item>a save names the version it read (the ETag's), and is refused when someone else saved in between;</item>
/// <item>JSON as HomePort's <c>SettingsStore</c> writes it (web defaults: camel case);</item>
/// <item>a field stored twice (a row edited by hand) reads as the last one, as HomePort's does, and a save keeps that
/// one, with a warning, so the page can still repair the row.</item>
/// </list>
/// Known limit, kept for parity with HomePort for now: the version is whatever the app's store says, and HomePort's
/// adapter makes it from the row's <c>Updated</c> time, which doesn't promise a new version on every write (two writes in
/// the same tick, or a clock set back). See <see cref="IIdentitySettingsStore.WriteAsync"/>.
/// </summary>
public static partial class IdentitySettings
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions Checked = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true };

    /// <summary>How many times a save without a version tries again when another save got in between.</summary>
    private const int Attempts = 3;

    /// <summary>The saved settings and their version, or a new <typeparamref name="T"/> (its defaults) and null when never saved.</summary>
    public static async Task<VersionedSettings<T>> GetAsync<T>(IIdentitySettingsStore store, string section, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        var stored = await store.ReadAsync(section, cancellationToken);
        return stored is null
            ? new(new T(), null)
            : new(JsonSerializer.Deserialize<T>(stored.Json, Json) ?? new T(), stored.Version);
    }

    /// <summary>
    /// As <see cref="GetAsync{T}"/>, for code that hands the settings on (HomePort's settings API and profile pictures,
    /// <c>SettingsStore.GetCheckedAsync</c>): a <c>null</c> where the class has none (from an edit by hand, say) is a
    /// <see cref="JsonException"/> too.
    /// </summary>
    public static async Task<VersionedSettings<T>> GetCheckedAsync<T>(IIdentitySettingsStore store, string section, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        var stored = await store.ReadAsync(section, cancellationToken);
        return stored is null
            ? new(new T(), null)
            : new(JsonSerializer.Deserialize<T>(stored.Json, Checked) ?? new T(), stored.Version);
    }

    /// <summary>
    /// Saves <paramref name="value"/> when the section is still at <paramref name="expectedVersion"/> (from
    /// <see cref="GetAsync{T}"/>), keeping the stored fields <typeparamref name="T"/> doesn't have. Returns false when
    /// someone else saved it since: the caller says so and shows what's there now.
    /// </summary>
    public static async Task<bool> SaveAsync<T>(IIdentitySettingsStore store, string section, T value, string? expectedVersion, ILogger? logger = null, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(value);
        var stored = await store.ReadAsync(section, cancellationToken);
        if (stored?.Version != expectedVersion)
        {
            return false;
        }

        return await store.WriteAsync(section, Merged(section, stored?.Json, value, logger), expectedVersion, cancellationToken);
    }

    /// <summary>
    /// Saves <paramref name="value"/> whatever was saved before (for code with nothing to compare, such as a startup fix),
    /// still keeping the stored fields <typeparamref name="T"/> doesn't have. Tries again when another save got in between.
    /// </summary>
    public static async Task SaveAnywayAsync<T>(IIdentitySettingsStore store, string section, T value, ILogger? logger = null, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(value);
        for (var attempt = 1; ; attempt++)
        {
            var stored = await store.ReadAsync(section, cancellationToken);
            if (await store.WriteAsync(section, Merged(section, stored?.Json, value, logger), stored?.Version, cancellationToken))
            {
                return;
            }

            if (attempt == Attempts)
            {
                throw new InvalidOperationException($"The {section} settings kept changing while they were saved. Try again.");
            }
        }
    }

    private static string Merged<T>(string section, string? storedJson, T value, ILogger? logger)
        where T : class
    {
        var json = Merge(storedJson, value, out var twice);
        if (twice.Count > 0 && logger is not null)
        {
            LogFieldTwice(logger, section, string.Join(", ", twice));
        }

        return json;
    }

    /// <summary>
    /// <paramref name="value"/> as JSON, with every top-level field of <paramref name="storedJson"/> that it doesn't have
    /// added back. Stored JSON that isn't an object is replaced. A field stored more than once keeps its last value, as
    /// reading does, and is named in <paramref name="twice"/>.
    /// </summary>
    internal static string Merge<T>(string? storedJson, T value, out IReadOnlyList<string> twice)
        where T : class
    {
        var next = JsonSerializer.SerializeToNode(value, Json) as JsonObject ?? throw new ArgumentException("Settings must be an object.", nameof(value));
        var repeated = new List<string>();
        twice = repeated;
        if (string.IsNullOrEmpty(storedJson))
        {
            return next.ToJsonString(Json);
        }

        // JsonDocument keeps every copy of a field (JsonObject would throw), so the last one wins as in reading.
        var stored = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(storedJson);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in document.RootElement.EnumerateObject())
                {
                    if (stored.ContainsKey(field.Name) && !repeated.Contains(field.Name))
                    {
                        repeated.Add(field.Name);
                    }

                    stored[field.Name] = field.Value.Clone();
                }
            }
        }
        catch (JsonException)
        {
            // Not JSON: nothing to keep.
        }

        var known = Json.GetTypeInfo<T>().Properties.Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, field) in stored)
        {
            if (!known.Contains(name) && !next.ContainsKey(name))
            {
                next[name] = JsonNode.Parse(field.GetRawText());
            }
        }

        return next.ToJsonString(Json);
    }

    [LoggerMessage(EventId = 108, Level = LogLevel.Warning, Message = "The {Section} settings had {Fields} more than once (edited by hand?). The last value was kept, as reading does, and saved once")]
    private static partial void LogFieldTwice(ILogger logger, string section, string fields);
}
