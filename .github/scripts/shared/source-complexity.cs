// source-complexity.cs — collector-independent cyclomatic complexity for the CRAP gate (#4692).
#pragma warning disable CA1305, CA1310, CA1852 // Globalization/sealed warnings not relevant for standalone scripts
//
// Shared by the file-based scripts under .github/scripts/ through `#:include shared/source-complexity.cs`
// (the entry script carries `#:package Microsoft.CodeAnalysis.CSharp`). Design: the #4692 spike; the
// rule is summarised here so the file stands on its own.
//
// 1. Counter (syntax only: no compilation, no references, no build). Each member starts at 1 and adds:
//      if, while, do, for, foreach, await foreach, ?:, &&, ||, ??, ??=, ?. / ?[] / null-conditional
//      assignment, each counted case label (constant or pattern; `default:` and `case var x:` add 0),
//      each switch expression arm (an arm whose pattern is `_` or `var x` adds 0, guarded or not: its
//      `when` is the decision), a catch filter `when (...)`.
//    The rows on which the references disagree (D3) are kept apart so they can be measured both ways:
//      `when` on a label or an arm, `and` / `or` patterns, `catch` clauses, and the labels stacked on
//      one switch section (NIST counts one per statement, this rule one per label).
//    Lambdas, anonymous methods and local functions are their own units (D2 "separate"); a profile
//    can fold them back into the member that holds them (D2 "folded").

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Encina.Scripts.SourceComplexity;

internal enum UnitKind
{
    Method,
    Accessor,
    Constructor,
    StaticConstructor,
    PrimaryConstructor,
    TypeInitializer,
    StaticTypeInitializer,
    Operator,
    Finalizer,
    TopLevel,
    Lambda,
    LocalFunction,
}

/// <summary>Decision counts of one unit, with the disputed (D3) rows kept apart.</summary>
internal sealed class DecisionCounts
{
    public int Core { get; set; }
    public int When { get; set; }
    public int AndOr { get; set; }
    public int Catch { get; set; }
    public int StackedLabels { get; set; }

    /// <summary>Pattern case labels (already in <see cref="Core"/>); Sonar counts constant labels only.</summary>
    public int PatternLabels { get; set; }

    /// <summary>Catch filters (already in <see cref="Core"/>); Sonar does not count them.</summary>
    public int CatchFilters { get; set; }

    /// <summary>Switch expression arms whose pattern is `_` or `var x` (not in <see cref="Core"/>); Sonar counts them.</summary>
    public int CatchAllArms { get; set; }

    /// <summary>Deconstructing `foreach (var (a, b) in x)` loops (already in <see cref="Core"/>); Sonar does not count them.</summary>
    public int DeconstructingForEach { get; set; }
}

/// <summary>One way of turning decision counts into a complexity number.</summary>
internal sealed record ComplexityProfile(string Name, bool CountWhen, bool CountAndOr, bool CountCatch, bool PerLabel, bool FoldNested, bool Sonar = false)
{
    /// <summary>D3 option U (every disputed row counts 1), D2 option S (lambdas separate).</summary>
    public static readonly ComplexityProfile Union = new("union", true, true, true, true, false);
    public static readonly ComplexityProfile UnionFolded = new("union-folded", true, true, true, true, true);
    public static readonly ComplexityProfile NoWhen = new("no-when", false, true, true, true, false);
    public static readonly ComplexityProfile NoAndOr = new("no-and-or", true, false, true, true, false);
    public static readonly ComplexityProfile NoCatch = new("no-catch", true, true, false, true, false);
    public static readonly ComplexityProfile PerStatement = new("per-statement", true, true, true, false, false);
    /// <summary>D3 option N: labels per statement, when 1, patterns 0, catch 0.</summary>
    public static readonly ComplexityProfile Nist = new("nist", true, false, false, false, false);

    /// <summary>D3 option P, Sonar parity: constant labels and every arm count, patterns 1, when 0,
    /// catch and catch filters 0 (approximation of sonar-dotnet's C# cyclomatic complexity metric).</summary>
    public static readonly ComplexityProfile SonarParity = new("sonar", false, true, false, true, false, Sonar: true);

    public int Increments(DecisionCounts c) => Sonar
        ? c.Core - c.PatternLabels - c.CatchFilters - c.DeconstructingForEach + c.CatchAllArms + c.AndOr
        : c.Core
        + (CountWhen ? c.When : 0)
        + (CountAndOr ? c.AndOr : 0)
        + (CountCatch ? c.Catch : 0)
        - (PerLabel ? 0 : c.StackedLabels);
}

/// <summary>A source member, accessor, initialiser, lambda or local function that the counter scores.</summary>
internal sealed class SourceUnit
{
    public required string File { get; init; }
    public required UnitKind Kind { get; init; }

    /// <summary>Metadata-style name: <c>Foo</c>, <c>get_X</c>, <c>.ctor</c>, <c>.cctor</c>, <c>Finalize</c>,
    /// <c>op_</c> (every operator), <c>&lt;Main&gt;$</c>, the local function name, or <c>lambda</c>.</summary>
    public required string Name { get; init; }

    /// <summary>Metadata-style name of the outermost member that holds the unit (its own name for a member).</summary>
    public required string TopLevelName { get; init; }

    /// <summary>Source type path without namespace (<c>Outer.Inner</c>); empty for top-level statements.</summary>
    public required string TypeName { get; init; }

    public required string Label { get; init; }
    public required int StartLine { get; init; }
    public required int EndLine { get; init; }
    public required int DeclarationLine { get; init; }
    public required bool HasBody { get; init; }
    public required bool Excluded { get; init; }
    public string? ExemptReason { get; init; }
    public SourceUnit? Parent { get; init; }
    public List<SourceUnit> Nested { get; } = [];
    public DecisionCounts Counts { get; } = new();
    public HashSet<int> OwnLines { get; } = [];

    public bool IsNestedUnit => Kind is UnitKind.Lambda or UnitKind.LocalFunction;

    public string Display => Parent is null ? (TypeName.Length == 0 ? Label : $"{TypeName}.{Label}") : $"{Parent.Display}/{Label}";

    public int Complexity(ComplexityProfile profile) =>
        1 + profile.Increments(Counts) + (profile.FoldNested ? Nested.Sum(n => n.FoldedIncrements(profile)) : 0);

    private int FoldedIncrements(ComplexityProfile profile) =>
        profile.Increments(Counts) + Nested.Sum(n => n.FoldedIncrements(profile));

    public IEnumerable<SourceUnit> SelfAndDescendants()
    {
        yield return this;
        foreach (var n in Nested)
            foreach (var d in n.SelfAndDescendants())
                yield return d;
    }
}

/// <summary>One parsed source file and its units.</summary>
internal sealed class SourceFile
{
    public required string Path { get; init; }

    /// <summary>Non-null when the file has a syntax error or a conditional directive (state UNPARSED).</summary>
    public string? UnparsedReason { get; init; }

    public List<SourceUnit> Units { get; } = [];

    public IEnumerable<SourceUnit> AllUnits => Units.SelectMany(u => u.SelfAndDescendants());

    /// <summary>True when the file holds no executable body (state NOT EXECUTABLE).</summary>
    public bool NotExecutable => UnparsedReason is null && !AllUnits.Any(u => u.HasBody);
}

/// <summary>Parses a C# file and scores its units.</summary>
internal static class SourceAnalyzer
{
    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    private static readonly Regex ExemptRegex = new(
        @"^//\s*crap-exempt:\s*single-question switch\s*—\s*(.+)$",
        RegexOptions.CultureInvariant);

    public static SourceFile Analyze(string path, string text)
    {
        var tree = CSharpSyntaxTree.ParseText(text, ParseOptions, path: path);
        var root = tree.GetCompilationUnitRoot();

        var error = root.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
        if (error is not null)
            return new SourceFile { Path = path, UnparsedReason = $"syntax error {error.Id} at line {error.Location.GetLineSpan().StartLinePosition.Line + 1}" };

        var directive = root.DescendantNodes(descendIntoTrivia: true)
            .OfType<DirectiveTriviaSyntax>()
            .FirstOrDefault(d => d.Kind() is SyntaxKind.IfDirectiveTrivia or SyntaxKind.ElifDirectiveTrivia or SyntaxKind.LineDirectiveTrivia or SyntaxKind.LineSpanDirectiveTrivia);
        if (directive is not null)
            return new SourceFile { Path = path, UnparsedReason = $"directive '{directive.ToString().Trim()}' at line {LineOf(directive.SpanStart, tree)}" };

        var file = new SourceFile { Path = path };
        var builder = new Builder(tree, path, file.Units);
        builder.VisitMembers(root.Members, "", excluded: false);
        builder.AddTopLevel(root);
        return file;
    }

    internal static int LineOf(int position, SyntaxTree tree) => tree.GetLineSpan(new Microsoft.CodeAnalysis.Text.TextSpan(position, 0)).StartLinePosition.Line + 1;

    private static bool IsNestedUnitNode(SyntaxNode n) =>
        n is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;

    private static bool HasExcludeAttribute(SyntaxList<AttributeListSyntax> lists) =>
        lists.SelectMany(l => l.Attributes).Any(a =>
        {
            var name = a.Name.ToString();
            var simple = name[(name.LastIndexOf('.') + 1)..];
            return simple is "ExcludeFromCodeCoverage" or "ExcludeFromCodeCoverageAttribute";
        });

    private static string? ExemptionIn(SyntaxNode node)
    {
        string? reason = null;
        foreach (var trivia in node.GetLeadingTrivia())
        {
            if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)) continue;
            var m = ExemptRegex.Match(trivia.ToString().Trim());
            reason = m.Success ? m.Groups[1].Value.Trim() : null;
        }

        return reason;
    }

    private static void CountNode(SyntaxNode n, DecisionCounts c)
    {
        switch (n)
        {
            case ForEachVariableStatementSyntax:
                c.Core++;
                c.DeconstructingForEach++;
                break;
            case IfStatementSyntax or WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax
                or CommonForEachStatementSyntax or ConditionalExpressionSyntax or ConditionalAccessExpressionSyntax:
                c.Core++;
                break;
            case CatchFilterClauseSyntax:
                c.Core++;
                c.CatchFilters++;
                break;
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.CoalesceExpression:
                c.Core++;
                break;
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression):
                c.Core++;
                break;
            case BinaryPatternSyntax:
                c.AndOr++;
                break;
            case CatchClauseSyntax:
                c.Catch++;
                break;
            case SwitchSectionSyntax section:
                CountSection(section, c);
                break;
            case SwitchExpressionArmSyntax arm:
                if (IsCatchAll(arm.Pattern)) c.CatchAllArms++;
                else c.Core++;
                if (arm.WhenClause is not null) c.When++;
                break;
        }
    }

    private static void CountSection(SwitchSectionSyntax section, DecisionCounts c)
    {
        var counted = 0;
        foreach (var label in section.Labels)
        {
            if (label is CaseSwitchLabelSyntax)
                counted++;
            else if (label is CasePatternSwitchLabelSyntax p)
            {
                if (!IsCatchAll(p.Pattern))
                {
                    counted++;
                    c.PatternLabels++;
                }

                if (p.WhenClause is not null) c.When++;
            }
        }

        c.Core += counted;
        c.StackedLabels += Math.Max(0, counted - 1);
    }

    private static bool IsCatchAll(PatternSyntax pattern) => pattern is DiscardPatternSyntax or VarPatternSyntax;

    private sealed class Builder(SyntaxTree tree, string path, List<SourceUnit> units)
    {
        public void VisitMembers(SyntaxList<MemberDeclarationSyntax> members, string typeName, bool excluded)
        {
            foreach (var member in members)
                VisitMember(member, typeName, excluded);
        }

        public void AddTopLevel(CompilationUnitSyntax root)
        {
            var statements = root.Members.OfType<GlobalStatementSyntax>().ToList();
            if (statements.Count == 0) return;
            Add(UnitKind.TopLevel, "<Main>$", "<Main>$", "", "<Main>$", [.. statements], statements[0].GetFirstToken(), null, excluded: false, hasBody: true, exempt: null);
        }

        private void VisitMember(MemberDeclarationSyntax member, string typeName, bool excluded)
        {
            var isExcluded = excluded || HasExcludeAttribute(member.AttributeLists);
            switch (member)
            {
                case BaseNamespaceDeclarationSyntax ns:
                    VisitMembers(ns.Members, typeName, isExcluded);
                    break;
                case TypeDeclarationSyntax t when t.IsKind(SyntaxKind.ExtensionBlockDeclaration):
                    // C# 14 extension block: its members compile into the enclosing static class.
                    VisitMembers(t.Members, typeName, isExcluded);
                    break;
                case TypeDeclarationSyntax t:
                    VisitType(t, typeName, isExcluded);
                    break;
                case MethodDeclarationSyntax m when m.Body is not null || m.ExpressionBody is not null:
                    Add(UnitKind.Method, m.Identifier.ValueText, m.Identifier.ValueText, typeName, m.Identifier.ValueText, [m], m.Identifier, null, isExcluded, true, ExemptionIn(m));
                    break;
                case ConstructorDeclarationSyntax c when c.Body is not null || c.ExpressionBody is not null:
                    var isStatic = c.Modifiers.Any(SyntaxKind.StaticKeyword);
                    var ctorName = isStatic ? ".cctor" : ".ctor";
                    Add(isStatic ? UnitKind.StaticConstructor : UnitKind.Constructor, ctorName, ctorName, typeName, ctorName, [c], c.Identifier, null, isExcluded, true, ExemptionIn(c));
                    break;
                case DestructorDeclarationSyntax d when d.Body is not null || d.ExpressionBody is not null:
                    Add(UnitKind.Finalizer, "Finalize", "Finalize", typeName, "Finalize", [d], d.Identifier, null, isExcluded, true, ExemptionIn(d));
                    break;
                case OperatorDeclarationSyntax o when o.Body is not null || o.ExpressionBody is not null:
                    Add(UnitKind.Operator, "op_", "op_", typeName, $"operator {o.OperatorToken.Text}", [o], o.OperatorToken, null, isExcluded, true, ExemptionIn(o));
                    break;
                case ConversionOperatorDeclarationSyntax o when o.Body is not null || o.ExpressionBody is not null:
                    Add(UnitKind.Operator, "op_", "op_", typeName, $"{o.ImplicitOrExplicitKeyword.Text} operator {o.Type}", [o], o.Type.GetFirstToken(), null, isExcluded, true, ExemptionIn(o));
                    break;
                case PropertyDeclarationSyntax p:
                    VisitProperty(p, p.Identifier.ValueText, typeName, isExcluded);
                    break;
                case IndexerDeclarationSyntax ix:
                    VisitProperty(ix, "Item", typeName, isExcluded);
                    break;
                case EventDeclarationSyntax e when e.AccessorList is not null:
                    foreach (var acc in e.AccessorList.Accessors)
                    {
                        var prefix = acc.IsKind(SyntaxKind.AddAccessorDeclaration) ? "add_" : "remove_";
                        var hasBody = acc.Body is not null || acc.ExpressionBody is not null;
                        if (!hasBody) continue;
                        var name = prefix + e.Identifier.ValueText;
                        Add(UnitKind.Accessor, name, name, typeName, name, [acc], acc.Keyword, null, isExcluded || HasExcludeAttribute(acc.AttributeLists), true, ExemptionIn(acc) ?? ExemptionIn(e));
                    }

                    break;
                case BaseFieldDeclarationSyntax f when !f.Modifiers.Any(SyntaxKind.ConstKeyword):
                    var fieldStatic = f.Modifiers.Any(SyntaxKind.StaticKeyword);
                    foreach (var v in f.Declaration.Variables)
                    {
                        if (v.Initializer is null) continue;
                        AddInitializer(fieldStatic, v.Identifier.ValueText, v.Initializer, v.Identifier, typeName, isExcluded);
                    }

                    break;
            }
        }

        private void VisitType(TypeDeclarationSyntax t, string outerType, bool excluded)
        {
            var typeName = outerType.Length == 0 ? t.Identifier.ValueText : $"{outerType}.{t.Identifier.ValueText}";
            if (t.ParameterList is not null && t is not InterfaceDeclarationSyntax)
            {
                List<SyntaxNode> roots = [t.ParameterList];
                var baseArgs = t.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>().FirstOrDefault();
                if (baseArgs is not null) roots.Add(baseArgs);
                var isRecord = t is RecordDeclarationSyntax;

                // A record's primary constructor only assigns its synthesized properties: coverlet records no
                // line for it unless it passes base arguments, so it has no body of its own.
                Add(UnitKind.PrimaryConstructor, ".ctor", ".ctor", typeName, "primary .ctor", roots, t.Identifier, null, excluded, !isRecord || baseArgs is not null, null);

                // A positional record parameter is an auto-property, unless the record declares the
                // property itself; coverlet records its accessors on the parameter.
                if (isRecord)
                {
                    // A parameter passed unchanged to the base record is the base's property: nothing is
                    // synthesized here, so its accessors get no body (they may still receive lines).
                    var declared = t.Members.OfType<PropertyDeclarationSyntax>().Select(p => p.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
                    var passedToBase = baseArgs?.ArgumentList.Arguments.Select(a => (a.Expression as IdentifierNameSyntax)?.Identifier.ValueText)
                        .OfType<string>().ToHashSet(StringComparer.Ordinal) ?? [];
                    foreach (var parameter in t.ParameterList.Parameters.Where(p => !declared.Contains(p.Identifier.ValueText)))
                    {
                        var name = parameter.Identifier.ValueText;
                        foreach (var prefix in (string[])["get_", "set_"])
                            Add(UnitKind.Accessor, prefix + name, prefix + name, typeName, prefix + name,
                                [parameter], parameter.Identifier, null, excluded, !passedToBase.Contains(name), null);
                    }
                }
            }

            VisitMembers(t.Members, typeName, excluded);
        }

        private void VisitProperty(BasePropertyDeclarationSyntax p, string name, string typeName, bool excluded)
        {
            var exempt = ExemptionIn(p);
            var expressionBody = p switch
            {
                PropertyDeclarationSyntax pd => pd.ExpressionBody,
                IndexerDeclarationSyntax ix => ix.ExpressionBody,
                _ => null,
            };

            if (expressionBody is not null)
            {
                Add(UnitKind.Accessor, "get_" + name, "get_" + name, typeName, "get_" + name, [expressionBody], expressionBody.ArrowToken, null, excluded, true, exempt);
            }
            else if (p.AccessorList is not null)
            {
                var canBeAuto = p.Parent is not InterfaceDeclarationSyntax
                    && !p.Modifiers.Any(SyntaxKind.AbstractKeyword)
                    && !p.Modifiers.Any(SyntaxKind.ExternKeyword)
                    && !p.Modifiers.Any(SyntaxKind.PartialKeyword);
                foreach (var acc in p.AccessorList.Accessors)
                {
                    // An auto-accessor (`get;`, `init;`) has a sequence point and an implicit body; an
                    // abstract, interface, extern or partial-declaration accessor has none.
                    var hasBody = acc.Body is not null || acc.ExpressionBody is not null;
                    if (!hasBody && !canBeAuto)
                        continue;
                    var prefix = acc.IsKind(SyntaxKind.GetAccessorDeclaration) ? "get_" : "set_";
                    Add(UnitKind.Accessor, prefix + name, prefix + name, typeName, prefix + name, [acc], acc.Keyword, null,
                        excluded || HasExcludeAttribute(acc.AttributeLists), true, ExemptionIn(acc) ?? exempt);
                }
            }

            if (p is PropertyDeclarationSyntax { Initializer: { } init } prop)
                AddInitializer(prop.Modifiers.Any(SyntaxKind.StaticKeyword), name, init, prop.Identifier, typeName, excluded);
        }

        private void AddInitializer(bool isStatic, string memberName, EqualsValueClauseSyntax init, SyntaxToken declaration, string typeName, bool excluded)
        {
            var ctor = isStatic ? ".cctor" : ".ctor";
            Add(isStatic ? UnitKind.StaticTypeInitializer : UnitKind.TypeInitializer, ctor, ctor, typeName, $"{ctor} init {memberName}", [init], declaration, null, excluded, true, null);
        }

        private SourceUnit Add(UnitKind kind, string name, string topLevel, string typeName, string label, IReadOnlyList<SyntaxNode> roots,
            SyntaxToken declaration, SourceUnit? parent, bool excluded, bool hasBody, string? exempt)
        {
            var start = roots.Min(r => r.GetLocation().GetLineSpan().StartLinePosition.Line) + 1;
            var end = roots.Max(r => r.GetLocation().GetLineSpan().EndLinePosition.Line) + 1;
            var unit = new SourceUnit
            {
                File = path,
                Kind = kind,
                Name = name,
                TopLevelName = topLevel,
                TypeName = typeName,
                Label = label,
                StartLine = start,
                EndLine = end,
                DeclarationLine = LineOf(declaration.SpanStart, tree),
                HasBody = hasBody,
                Excluded = excluded,
                ExemptReason = exempt,
                Parent = parent,
            };

            if (parent is null) units.Add(unit);
            else parent.Nested.Add(unit);

            foreach (var root in roots)
            {
                foreach (var token in root.DescendantTokens(n => n == root || !IsNestedUnitNode(n)))
                    unit.OwnLines.Add(LineOf(token.SpanStart, tree));

                foreach (var node in root.DescendantNodesAndSelf(n => n == root || !IsNestedUnitNode(n)))
                {
                    if (node != root && IsNestedUnitNode(node))
                        AddNested(node, unit);
                    else
                        CountNode(node, unit.Counts);
                }
            }

            return unit;
        }

        private void AddNested(SyntaxNode node, SourceUnit parent)
        {
            if (node is LocalFunctionStatementSyntax lf)
            {
                if (lf.Body is null && lf.ExpressionBody is null) return;
                Add(UnitKind.LocalFunction, lf.Identifier.ValueText, parent.TopLevelName, parent.TypeName, lf.Identifier.ValueText, [lf], lf.Identifier, parent, parent.Excluded, true, null);
                return;
            }

            var position = tree.GetLineSpan(node.Span).StartLinePosition;
            Add(UnitKind.Lambda, "lambda", parent.TopLevelName, parent.TypeName, $"lambda@{position.Line + 1}:{position.Character + 1}", [node], node.GetFirstToken(), parent, parent.Excluded, true, null);
        }
    }
}

/// <summary>A compiler-made Cobertura method name decoded back to its source shape.</summary>
internal readonly record struct DecodedName(DecodedKind Kind, string Member, string? Local, bool StateMachine = false)
{
    public override string ToString() => Kind switch
    {
        DecodedKind.Lambda => $"lambda in {Member}",
        DecodedKind.LocalFunction => $"local function {Local} in {Member}",
        DecodedKind.Member => Member,
        _ => "unknown",
    };
}

internal enum DecodedKind
{
    Unknown,
    Member,
    Lambda,
    LocalFunction,
}

internal static class CoberturaMapper
{
    private static readonly Regex Arity = new(@"`\d+", RegexOptions.CultureInvariant);
    private static readonly Regex StateMachineSuffix = new(@"^d(__\d+)?$", RegexOptions.CultureInvariant);

    /// <summary>Decodes a Cobertura class and method name into the source member it came from.</summary>
    public static DecodedName Decode(string className, string methodName)
    {
        var segments = Arity.Replace(className, "").Split('/');
        var last = segments[^1];
        if (SplitAngle(last) is { } sm && StateMachineSuffix.IsMatch(sm.Suffix))
            return DecodeMethodName(sm.Inner) with { StateMachine = true };
        return DecodeMethodName(methodName);
    }

    private static DecodedName DecodeMethodName(string name)
    {
        name = Arity.Replace(name, "");
        if (!name.StartsWith('<'))
            return new DecodedName(DecodedKind.Member, NormalizeMember(name), null);

        if (SplitAngle(name) is not { } parts || parts.Inner.Length == 0)
            return new DecodedName(DecodedKind.Unknown, name, null);

        if (parts.Suffix.StartsWith("b__", StringComparison.Ordinal))
            return new DecodedName(DecodedKind.Lambda, NormalizeMember(parts.Inner), null);

        if (parts.Suffix.StartsWith("g__", StringComparison.Ordinal))
        {
            var local = parts.Suffix[3..];
            var bar = local.IndexOf('|', StringComparison.Ordinal);
            return new DecodedName(DecodedKind.LocalFunction, NormalizeMember(parts.Inner), bar >= 0 ? local[..bar] : local);
        }

        if (parts.Suffix == "$")
            return new DecodedName(DecodedKind.Member, name, null);

        return new DecodedName(DecodedKind.Unknown, name, null);
    }

    /// <summary>Splits "&lt;inner&gt;suffix" at the bracket that closes the first one.</summary>
    private static (string Inner, string Suffix)? SplitAngle(string s)
    {
        if (!s.StartsWith('<')) return null;
        var depth = 0;
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '<') depth++;
            else if (s[i] == '>' && --depth == 0) return (s[1..i], s[(i + 1)..]);
        }

        return null;
    }

    /// <summary>Drops an explicit interface prefix (<c>Ns.IFoo&lt;Ns.Bar&gt;.Foo</c> or the state machine form
    /// <c>Ns-IFoo&lt;Ns-Bar&gt;-Foo</c>) and folds every operator into <c>op_</c>.</summary>
    private static string NormalizeMember(string name)
    {
        if (name is ".ctor" or ".cctor" || name.StartsWith('<')) return name;

        var sb = new System.Text.StringBuilder(name.Length);
        var depth = 0;
        foreach (var ch in name)
        {
            if (ch == '<') depth++;
            else if (ch == '>') depth--;
            else if (depth == 0) sb.Append(ch);
        }

        var flat = sb.ToString();
        var cut = Math.Max(flat.LastIndexOf('.'), flat.LastIndexOf('-'));
        var simple = cut >= 0 ? flat[(cut + 1)..] : flat;
        return simple.StartsWith("op_", StringComparison.Ordinal) ? "op_" : simple;
    }

}
