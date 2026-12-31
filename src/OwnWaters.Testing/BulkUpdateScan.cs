using System.Text.RegularExpressions;

namespace OwnWaters.Testing;

/// <summary>
/// Finds bulk updates and deletes (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>) on users, sessions, groups or links
/// that don't tell <c>AccessGeneration</c>. They skip EF Core's interceptor, so a missing <c>AccessChanged()</c> leaves
/// ended access cached. The library runs it over its own code, and each app over its own (design section 3, "Ending
/// access at once").
/// </summary>
public static partial class BulkUpdateScan
{
    /// <summary>How many lines after the bulk call may hold its <c>AccessChanged(</c>.</summary>
    public const int Window = 12;

    /// <summary>
    /// The places in the <c>.cs</c> files under <paramref name="root"/> (bin and obj left out) with a bulk change and no
    /// <c>AccessChanged(</c> within <see cref="Window"/> lines after it, as <c>path:line</c> relative to the root. A file
    /// named in <paramref name="exceptions"/> (by file name, such as <c>DonorTags.cs</c>) is skipped: say why next to the
    /// list.
    /// </summary>
    public static IReadOnlyList<string> Find(string root, IEnumerable<string>? exceptions = null)
    {
        var skip = new HashSet<string>(exceptions ?? [], StringComparer.OrdinalIgnoreCase);
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj") || skip.Contains(Path.GetFileName(file)))
            {
                continue;
            }

            found.AddRange(FindIn(File.ReadAllLines(file)).Select(line => $"{relative}:{line}"));
        }

        return found;
    }

    /// <summary>The line numbers (from 1) in <paramref name="lines"/> with a bulk change and no <c>AccessChanged(</c> after it.</summary>
    public static IReadOnlyList<int> FindIn(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var found = new List<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!BulkCall().IsMatch(lines[i]))
            {
                continue;
            }

            // The set it runs on is on this line or the lines of the same statement before it (a query split over lines).
            var start = i;
            while (start > 0 && i - start < 6 && !lines[start - 1].TrimEnd().EndsWith(';'))
            {
                start--;
            }

            var statement = string.Join('\n', lines.Skip(start).Take(i - start + 1));
            if (!AccessTable().IsMatch(statement))
            {
                continue;
            }

            if (!lines.Skip(i).Take(Window + 1).Any(line => line.Contains("AccessChanged(", StringComparison.Ordinal)))
            {
                found.Add(i + 1);
            }
        }

        return found;
    }

    [GeneratedRegex(@"\.Execute(Update|Delete)(Async)?\s*\(")]
    private static partial Regex BulkCall();

    [GeneratedRegex(@"\.(Users|Sessions|Groups|ExternalLogins)\b")]
    private static partial Regex AccessTable();
}
