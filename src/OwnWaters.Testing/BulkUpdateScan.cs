using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace OwnWaters.Testing;

/// <summary>
/// Finds bulk writes (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, <c>ExecuteSql</c>, ADO.NET's <c>ExecuteNonQuery</c>,
/// <c>ExecuteScalar</c> and <c>ExecuteReader</c>, and their variants) that may leave ended access cached. They skip EF
/// Core's interceptor, so <c>AccessGeneration</c> only hears of them through <c>AccessChanged(...)</c>. The scan fails
/// closed. An <c>ExecuteUpdate</c> or <c>ExecuteDelete</c> on a table the app listed as harmless
/// (<see cref="BulkWriteTables.Harmless"/>) passes. Every other one (an access table, a table on neither list, or a
/// query the scan can't trace to a table, such as one through a local variable) and every raw SQL or ADO.NET call is
/// flagged, unless
/// <list type="bullet">
/// <item>a later statement in the same block is itself an <c>AccessChanged(...)</c> call (not one inside an <c>if</c>,
/// a lambda, a comment or a string), with no <c>return</c>, <c>throw</c>, <c>break</c>, <c>continue</c>, <c>goto</c>
/// or <c>yield</c> from the call up to it, or</item>
/// <item>its statement carries a comment <c>// access-checked: &lt;reason&gt;</c> saying why access can't change (a write
/// to a table that holds no access, say, or a read).</item>
/// </list>
/// It reads the code as C# syntax, so queries over many lines, block lambdas, aliases, <c>Set&lt;T&gt;()</c> and
/// static calls are all found. Code under <c>#if</c> is read with the file's symbols off, all on and each on alone, and
/// a bulk write in a branch none of those reach is flagged. A method group (a bulk write named but not called) isn't
/// found; that's left to review. The library runs it over its own code, and each app over its own (design section 3,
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
        "ExecuteNonQuery", "ExecuteNonQueryAsync", "ExecuteScalar", "ExecuteScalarAsync", "ExecuteReader", "ExecuteReaderAsync",
    };

    /// <summary>
    /// The places in the <c>.cs</c> files under <paramref name="root"/> (bin and obj left out) with a bulk write that
    /// doesn't pass, as <c>path:line</c> relative to the root.
    /// </summary>
    public static IReadOnlyList<string> Find(string root, BulkWriteTables? tables = null)
    {
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj"))
            {
                continue;
            }

            found.AddRange(FindIn(File.ReadAllText(file), tables).Select(line => $"{relative}:{line}"));
        }

        return found;
    }

    /// <summary>The line numbers (from 1) in <paramref name="code"/> with a bulk write that doesn't pass.</summary>
    public static IReadOnlyList<int> FindIn(string code, BulkWriteTables? tables = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        tables ??= BulkWriteTables.Default;
        tables.Validate();
        var plain = CSharpSyntaxTree.ParseText(code);
        var symbols = plain.GetRoot().DescendantNodes(descendIntoTrivia: true).OfType<ConditionalDirectiveTriviaSyntax>()
            .Select(directive => directive.Condition)
            .SelectMany(condition => condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            .Select(name => name.Identifier.ValueText)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        // With no #if, one read is enough. Otherwise every symbol off, all on, and each on alone.
        IEnumerable<IReadOnlyList<string>> sets = symbols.Count == 0
            ? [[]]
            : [[], symbols, .. symbols.Select(symbol => (IReadOnlyList<string>)[symbol])];
        var found = new SortedSet<int>();
        HashSet<int>? neverRead = null;
        foreach (var set in sets)
        {
            var root = set.Count == 0 ? plain.GetRoot()
                : CSharpSyntaxTree.ParseText(code, CSharpParseOptions.Default.WithPreprocessorSymbols(set)).GetRoot();
            found.UnionWith(root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(call => BulkWrites.Contains(NameOf(call) ?? string.Empty) && !Harmless(call, tables) && !Passes(call))
                .Select(call => call.GetLocation().GetLineSpan().StartLinePosition.Line + 1));

            // Lines with a bulk-write name that this read skipped; flagged if no read reaches them.
            var skipped = root.DescendantTrivia().Where(trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia))
                .SelectMany(DisabledBulkWriteLines);
            if (neverRead is null)
            {
                neverRead = [.. skipped];
            }
            else
            {
                neverRead.IntersectWith(skipped);
            }
        }

        found.UnionWith(neverRead ?? []);
        return [.. found];
    }

    private static IEnumerable<int> DisabledBulkWriteLines(SyntaxTrivia trivia)
    {
        var first = trivia.GetLocation().GetLineSpan().StartLinePosition.Line;
        var lines = trivia.ToString().Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (BulkWrites.Any(name => System.Text.RegularExpressions.Regex.IsMatch(lines[i], $@"\b{name}\b")))
            {
                yield return first + i + 1;
            }
        }
    }

    private static readonly HashSet<string> TableWrites = new(StringComparer.Ordinal)
    {
        "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync",
    };

    // Query steps the scan looks through to find the table: db.Sessions.Where(...).AsNoTracking().ExecuteDelete().
    private static readonly HashSet<string> QuerySteps = new(StringComparer.Ordinal)
    {
        "Where", "AsNoTracking", "AsTracking", "IgnoreQueryFilters", "IgnoreAutoIncludes", "OrderBy", "OrderByDescending",
        "ThenBy", "ThenByDescending", "Take", "Skip", "TagWith", "TagWithCallSite", "Include", "ThenInclude", "Distinct",
    };

    private static bool Harmless(InvocationExpressionSyntax call, BulkWriteTables tables) =>
        TableWrites.Contains(NameOf(call) ?? string.Empty)
        && TableOf(call) is { } table && tables.Harmless.ContainsKey(table) && !tables.AccessTables.Contains(table);

    /// <summary>The DbSet or <c>Set&lt;T&gt;()</c> a bulk write's query starts from, or null when it can't be traced.</summary>
    private static string? TableOf(InvocationExpressionSyntax call)
    {
        var query = call.Expression switch
        {
            MemberAccessExpressionSyntax member => member.Expression,
            // RelationalQueryableExtensions.ExecuteDelete(db.Sessions)
            _ => call.ArgumentList.Arguments.FirstOrDefault()?.Expression,
        };
        if (call.Expression is MemberAccessExpressionSyntax { Expression: var target } && IsStaticClass(target))
        {
            query = call.ArgumentList.Arguments.FirstOrDefault()?.Expression;
        }

        while (true)
        {
            switch (query)
            {
                case ParenthesizedExpressionSyntax parens:
                    query = parens.Expression;
                    continue;
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.ValueText: "Set" } set } }:
                    return set.TypeArgumentList.Arguments is [var type] ? Last(type) : null;
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax step } when QuerySteps.Contains(step.Name.Identifier.ValueText):
                    query = step.Expression;
                    continue;
                // db.Sessions or this.Sessions; a bare name could be a local alias, so it isn't traced.
                case MemberAccessExpressionSyntax { Name: IdentifierNameSyntax table }:
                    return table.Identifier.ValueText;
                default:
                    return null;
            }
        }
    }

    // RelationalQueryableExtensions.ExecuteDelete(...) or EntityFrameworkQueryableExtensions...: a type, not a query.
    private static bool IsStaticClass(ExpressionSyntax target) =>
        target is IdentifierNameSyntax { Identifier.ValueText: var name } && name.EndsWith("Extensions", StringComparison.Ordinal);

    private static string? Last(TypeSyntax type) => type switch
    {
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
        SimpleNameSyntax simple => simple.Identifier.ValueText,
        _ => null,
    };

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
        if (statement?.Parent is not BlockSyntax block || LeavesEarly(statement))
        {
            return false;
        }

        foreach (var later in block.Statements.SkipWhile(other => other != statement).Skip(1))
        {
            // Only a plain call counts: one under an if, in a lambda or after a way out may never run.
            if (later is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax next } && NameOf(next) == "AccessChanged")
            {
                return true;
            }

            if (LeavesEarly(later))
            {
                return false;
            }
        }

        return false;
    }

    // Any way out of the block, anywhere in the statement (even in a lambda, which fails closed).
    private static bool LeavesEarly(StatementSyntax statement) => statement.DescendantNodesAndSelf().Any(node =>
        node is ReturnStatementSyntax or ThrowStatementSyntax or ThrowExpressionSyntax or BreakStatementSyntax
            or ContinueStatementSyntax or GotoStatementSyntax or YieldStatementSyntax);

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
