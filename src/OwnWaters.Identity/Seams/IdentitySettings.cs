using System.Text.Json;
using System.Text.Json.Nodes;

namespace OwnWaters.Identity;

/// <summary>
/// Reads and saves the library's settings through the app's <see cref="IIdentitySettingsStore"/>. Pages and the admin API
/// call the same save (HomePort #330), so they agree on every rule:
/// <list type="bullet">
/// <item>fields the library's class doesn't have (HomePort keeps its Organizr cookie options in the sign-in section) are
/// kept on every write, never dropped;</item>
/// <item>a save names the version it read (the ETag's), and is refused when someone else saved in between;</item>
/// <item>JSON as HomePort's <c>SettingsStore</c> writes it (web defaults: camel case).</item>
/// </list>
/// </summary>
public static class IdentitySettings
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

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
    /// Saves <paramref name="value"/> when the section is still at <paramref name="expectedVersion"/> (from
    /// <see cref="GetAsync{T}"/>), keeping the stored fields <typeparamref name="T"/> doesn't have. Returns false when
    /// someone else saved it since: the caller says so and shows what's there now.
    /// </summary>
    public static async Task<bool> SaveAsync<T>(IIdentitySettingsStore store, string section, T value, string? expectedVersion, CancellationToken cancellationToken = default)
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

        return await store.WriteAsync(section, Merge(stored?.Json, value), expectedVersion, cancellationToken);
    }

    /// <summary>
    /// Saves <paramref name="value"/> whatever was saved before (for code with nothing to compare, such as a startup fix),
    /// still keeping the stored fields <typeparamref name="T"/> doesn't have. Tries again when another save got in between.
    /// </summary>
    public static async Task SaveAnywayAsync<T>(IIdentitySettingsStore store, string section, T value, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        ArgumentNullException.ThrowIfNull(value);
        for (var attempt = 1; ; attempt++)
        {
            var stored = await store.ReadAsync(section, cancellationToken);
            if (await store.WriteAsync(section, Merge(stored?.Json, value), stored?.Version, cancellationToken))
            {
                return;
            }

            if (attempt == Attempts)
            {
                throw new InvalidOperationException($"The {section} settings kept changing while they were saved. Try again.");
            }
        }
    }

    /// <summary>
    /// <paramref name="value"/> as JSON, with every top-level field of <paramref name="storedJson"/> that it doesn't have
    /// added back. Stored JSON that isn't an object is replaced.
    /// </summary>
    internal static string Merge<T>(string? storedJson, T value)
        where T : class
    {
        var next = JsonSerializer.SerializeToNode(value, Json) as JsonObject ?? throw new ArgumentException("Settings must be an object.", nameof(value));
        JsonObject? stored = null;
        if (!string.IsNullOrEmpty(storedJson))
        {
            try
            {
                stored = JsonNode.Parse(storedJson) as JsonObject;
            }
            catch (JsonException)
            {
                // Not JSON: nothing to keep.
            }
        }

        if (stored is not null)
        {
            var known = Json.GetTypeInfo<T>().Properties.Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, field) in stored)
            {
                if (!known.Contains(name) && !next.ContainsKey(name))
                {
                    next[name] = field?.DeepClone();
                }
            }
        }

        return next.ToJsonString(Json);
    }
}
