using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace OwnWaters.Testing;

/// <summary>
/// Finds bulk writes (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, <c>ExecuteSql</c>, ADO.NET's <c>ExecuteNonQuery</c>,
/// <c>ExecuteScalar</c> and <c>ExecuteReader</c>, and their variants) that may leave ended access cached. They skip EF
/// Core's interceptor, so <c>AccessGeneration</c> only hears of them through <c>AccessChanged(...)</c>. The scan fails
/// closed. An <c>ExecuteUpdate</c> or <c>ExecuteDelete</c> whose query the compiler resolves to an entity the app listed
/// as harmless (<see cref="BulkWriteTables.Harmless"/>) passes; aliases and qualified names resolve to the real type.
/// Every other one (an access entity, an entity on neither list, a query that can't be resolved) and every raw SQL or
/// ADO.NET call is flagged, unless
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
        tables ??= BulkWriteTables.Default;
        tables.Validate();
        var files = new List<(string Relative, string Code, SyntaxTree Tree)>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj"))
            {
                continue;
            }

            var code = File.ReadAllText(file);
            files.Add((relative, code, CSharpSyntaxTree.ParseText(code, path: relative)));
        }

        // One compilation over every file, so db.X and Set<T>() resolve to the entity types the app declares.
        var compilation = new Lazy<CSharpCompilation>(() => Compile(files.Select(f => f.Tree)));
        return [.. files.SelectMany(f => Analyze(f.Code, f.Tree, tables, () => compilation.Value.GetSemanticModel(f.Tree))
            .Select(line => $"{f.Relative}:{line}"))];
    }

    /// <summary>The line numbers (from 1) in <paramref name="code"/> with a bulk write that doesn't pass.</summary>
    public static IReadOnlyList<int> FindIn(string code, BulkWriteTables? tables = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        tables ??= BulkWriteTables.Default;
        tables.Validate();
        var plain = CSharpSyntaxTree.ParseText(code);
        var compilation = new Lazy<CSharpCompilation>(() => Compile([plain]));
        return Analyze(code, plain, tables, () => compilation.Value.GetSemanticModel(plain));
    }

    private static List<int> Analyze(string code, SyntaxTree plain, BulkWriteTables tables, Func<SemanticModel> model)
    {
        var symbols = plain.GetRoot().DescendantNodes(descendIntoTrivia: true).OfType<ConditionalDirectiveTriviaSyntax>()
            .Select(directive => directive.Condition)
            .SelectMany(condition => condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            .Select(name => name.Identifier.ValueText)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        // The plain read (no symbols) decides every line it reaches, harmless tables included. Reads with symbols only
        // add the lines the plain read skipped, and never treat them as harmless (no semantic model for them).
        var found = new SortedSet<int>(Calls(plain.GetRoot())
            .Where(call => !Harmless(call, tables, model) && !Passes(call))
            .Select(LineOf));
        var plainSkipped = SkippedLines(plain.GetRoot()).ToHashSet();
        HashSet<int> neverRead = [.. plainSkipped];
        IEnumerable<IReadOnlyList<string>> sets = symbols.Count == 0
            ? []
            : [symbols, .. symbols.Select(symbol => (IReadOnlyList<string>)[symbol])];
        foreach (var set in sets)
        {
            var root = CSharpSyntaxTree.ParseText(code, CSharpParseOptions.Default.WithPreprocessorSymbols(set)).GetRoot();
            found.UnionWith(Calls(root).Where(call => plainSkipped.Contains(LineOf(call)) && !Passes(call)).Select(LineOf));
            neverRead.IntersectWith(SkippedLines(root));
        }

        found.UnionWith(neverRead);
        return [.. found];
    }

    private static IEnumerable<InvocationExpressionSyntax> Calls(SyntaxNode root) =>
        root.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(call => BulkWrites.Contains(NameOf(call) ?? string.Empty));

    private static int LineOf(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

    // Lines with a bulk-write name that this read skipped; flagged if no read reaches them.
    private static IEnumerable<int> SkippedLines(SyntaxNode root) =>
        root.DescendantTrivia().Where(trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia)).SelectMany(DisabledBulkWriteLines);

    // The SDK's implicit usings, which live in obj and so aren't scanned.
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    // Everything this process has loaded (the framework, EF Core, the app's own assemblies), to resolve types against.
    private static readonly Lazy<MetadataReference[]> References = new(() =>
    {
        var paths = ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Concat(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0).Select(a => a.Location));
        return [.. paths.Distinct(StringComparer.OrdinalIgnoreCase).Where(File.Exists).Select(path => MetadataReference.CreateFromFile(path))];
    });

    private static CSharpCompilation Compile(IEnumerable<SyntaxTree> trees) => CSharpCompilation.Create(
        "BulkUpdateScan",
        [.. trees, CSharpSyntaxTree.ParseText(ImplicitUsings)],
        References.Value,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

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

    private static bool Harmless(InvocationExpressionSyntax call, BulkWriteTables tables, Func<SemanticModel> model) =>
        tables.Harmless.Count > 0 && TableWrites.Contains(NameOf(call) ?? string.Empty)
        && EntityOf(call, model()) is { } entity && tables.Harmless.ContainsKey(entity) && !tables.AccessEntities.Contains(entity);

    /// <summary>
    /// The full name of the entity type a bulk write's query is over, from the compiler's view of the code: aliases,
    /// qualified names, locals and joins all resolve to the real type. Null when it can't be resolved.
    /// </summary>
    private static string? EntityOf(InvocationExpressionSyntax call, SemanticModel model)
    {
        var query = call.Expression switch
        {
            MemberAccessExpressionSyntax member when model.GetSymbolInfo(member.Expression).Symbol is not INamedTypeSymbol => member.Expression,
            // RelationalQueryableExtensions.ExecuteDelete(db.Tabs), or a using static.
            _ => call.ArgumentList.Arguments.FirstOrDefault()?.Expression,
        };
        if (query is null || model.GetTypeInfo(query).Type is not { } type)
        {
            return null;
        }

        var queryable = new[] { type }.Concat(type.AllInterfaces).OfType<INamedTypeSymbol>()
            .FirstOrDefault(t => t.IsGenericType && t.OriginalDefinition.ToDisplayString() == "System.Linq.IQueryable<T>");
        return queryable?.TypeArguments[0] is INamedTypeSymbol { TypeKind: not TypeKind.Error } entity ? FullName(entity) : null;
    }

    // As Type.FullName: the namespace, then nested types joined by '+'.
    private static string FullName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
        {
            name = outer.MetadataName + "+" + name;
        }

        return type.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() + "." + name : name;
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
