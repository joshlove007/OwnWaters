using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace OwnWaters.Testing;

/// <summary>
/// Finds bulk writes (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, <c>ExecuteSql</c> and their variants) that may leave
/// ended access cached. They skip EF Core's interceptor, so <c>AccessGeneration</c> only hears of them through
/// <c>AccessChanged(...)</c>. The scan fails closed: every such call on any context is flagged, whatever table it
/// reaches, unless
/// <list type="bullet">
/// <item>an <c>AccessChanged(</c> call follows it in the same block (code, not a comment or a string), or</item>
/// <item>its statement carries a comment <c>// access-checked: &lt;reason&gt;</c> saying why access can't change (a write
/// to a table that holds no access, say).</item>
/// </list>
/// It reads the code as C# syntax, so queries over many lines, block lambdas, aliases, <c>Set&lt;T&gt;()</c> and
/// static calls are all found. The library runs it over its own code, and each app over its own (design section 3,
/// "Ending access at once").
/// </summary>
public static class BulkUpdateScan
{
    /// <summary>The comment that passes a bulk write on purpose, followed by the reason.</summary>
    public const string Marker = "access-checked:";

    private static readonly HashSet<string> BulkWrites = new(StringComparer.Ordinal)
    {
        "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync",
        "ExecuteSql", "ExecuteSqlAsync", "ExecuteSqlRaw", "ExecuteSqlRawAsync", "ExecuteSqlInterpolated", "ExecuteSqlInterpolatedAsync",
    };

    /// <summary>
    /// The places in the <c>.cs</c> files under <paramref name="root"/> (bin and obj left out) with a bulk write that
    /// doesn't pass, as <c>path:line</c> relative to the root.
    /// </summary>
    public static IReadOnlyList<string> Find(string root)
    {
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj"))
            {
                continue;
            }

            found.AddRange(FindIn(File.ReadAllText(file)).Select(line => $"{relative}:{line}"));
        }

        return found;
    }

    /// <summary>The line numbers (from 1) in <paramref name="code"/> with a bulk write that doesn't pass.</summary>
    public static IReadOnlyList<int> FindIn(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var root = CSharpSyntaxTree.ParseText(code).GetRoot();
        return [.. root.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => BulkWrites.Contains(NameOf(call) ?? string.Empty) && !Passes(call))
            .Select(call => call.GetLocation().GetLineSpan().StartLinePosition.Line + 1)
            .Distinct()];
    }

    private static string? NameOf(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => null,
    };

    private static bool Passes(InvocationExpressionSyntax call)
    {
        var statement = call.FirstAncestorOrSelf<StatementSyntax>();
        if (HasMarker(call, statement))
        {
            return true;
        }

        // An expression-bodied member or lambda has nowhere for AccessChanged to follow.
        return statement?.Parent is BlockSyntax block && block.Statements
            .SkipWhile(other => other != statement)
            .Skip(1)
            .Any(later => later.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(other => NameOf(other) == "AccessChanged"));
    }

    // The marker counts on the call's own lines, or in the comment lines just above its statement.
    private static bool HasMarker(InvocationExpressionSyntax call, StatementSyntax? statement)
    {
        var lines = call.SyntaxTree.GetLineSpan(call.Span);
        var first = lines.StartLinePosition.Line;
        var last = lines.EndLinePosition.Line;
        var onTheLines = call.SyntaxTree.GetRoot().DescendantTrivia()
            .Where(trivia => trivia.GetLocation().GetLineSpan().StartLinePosition.Line is var line && line >= first && line <= last);
        var above = statement?.GetLeadingTrivia() ?? default;
        return onTheLines.Concat(above)
            .Where(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
            .Select(trivia => trivia.ToString().TrimStart('/').Trim())
            .Any(text => text.StartsWith(Marker, StringComparison.Ordinal) && text[Marker.Length..].Trim().Length > 0);
    }
}
