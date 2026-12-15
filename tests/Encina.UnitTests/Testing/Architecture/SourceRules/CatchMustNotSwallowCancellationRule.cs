using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Encina.UnitTests.Testing.Architecture.SourceRules;

/// <summary>
/// R1 (#5166): a <c>catch (Exception)</c> that returns a failure value without excluding cancellation.
/// </summary>
/// <remarks>
/// <para>
/// Text enforced: ADR-006 ("Pure ROP with fail-fast for every exception except
/// <c>OperationCanceledException</c>"), ADR-052 and <c>EitherHelpers.TryAsync</c> ("cancellation is not an error and
/// propagates"), and AGENTS.md section 3 for background loops ("an <c>OperationCanceledException</c> from the
/// stopping token still ends the loop, cancellation is not an error and propagates, as in ADR-052").
/// </para>
/// <para>
/// The rule reads syntax only. A <c>catch</c> clause is a violation when all of these hold: it catches
/// <c>Exception</c> (or <c>System.Exception</c>); its body, outside nested lambdas and local functions, holds a
/// <c>return</c> and names a failure value (<c>Left</c>, <c>EncinaError</c>, or an identifier ending in
/// <c>Errors</c>, such as <c>EncinaErrors</c>); and it has no cancellation exclusion: a <c>when</c> filter naming
/// <c>OperationCanceledException</c>, <c>TaskCanceledException</c> or <c>IsCancellationRequested</c>, a
/// <c>catch</c> of one of those types earlier in the same <c>try</c>, an <c>if</c> on one of those that
/// throws, or a <c>ThrowIfCancellationRequested</c> call in the body.
/// </para>
/// <para>
/// Known limits, from having no semantic model: a failure value returned through a variable or a helper whose
/// name does not match is not seen, and a catch whose exclusion is outside these forms is reported.
/// </para>
/// </remarks>
internal sealed class CatchMustNotSwallowCancellationRule : ISourceRule
{
    private static readonly string[] CancellationNames =
        ["OperationCanceledException", "TaskCanceledException", "IsCancellationRequested"];

    /// <inheritdoc />
    public string Id => "R1";

    /// <inheritdoc />
    public IEnumerable<SyntaxNode> FindViolations(SyntaxNode root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return root.DescendantNodes().OfType<CatchClauseSyntax>()
            .Where(static clause => CatchesException(clause)
                && !HasCancellationExclusion(clause)
                && ReturnsFailureValue(clause));
    }

    private static bool CatchesException(CatchClauseSyntax clause) =>
        clause.Declaration?.Type.ToString() is "Exception" or "System.Exception" or "global::System.Exception";

    private static bool HasCancellationExclusion(CatchClauseSyntax clause) =>
        (clause.Filter is not null && MentionsCancellation(clause.Filter.FilterExpression))
        || HasEarlierCancellationCatch(clause)
        || RethrowsCancellation(clause.Block);

    private static bool HasEarlierCancellationCatch(CatchClauseSyntax clause) =>
        clause.Parent is TryStatementSyntax tryStatement
        && tryStatement.Catches
            .TakeWhile(other => other != clause)
            .Any(static other => other.Declaration?.Type is { } type && MentionsCancellation(type));

    private static bool RethrowsCancellation(BlockSyntax body) =>
        OwnNodes(body).Any(static node => node switch
        {
            IfStatementSyntax ifStatement => MentionsCancellation(ifStatement.Condition)
                && ifStatement.Statement.DescendantNodesAndSelf().OfType<ThrowStatementSyntax>().Any(),
            InvocationExpressionSyntax invocation => invocation.Expression.ToString().EndsWith("ThrowIfCancellationRequested", StringComparison.Ordinal),
            _ => false
        });

    private static bool ReturnsFailureValue(CatchClauseSyntax clause)
    {
        var own = OwnNodes(clause.Block).ToList();
        return own.OfType<ReturnStatementSyntax>().Any()
            && own.OfType<IdentifierNameSyntax>().Any(static name => IsFailureName(name.Identifier.Text));
    }

    private static bool IsFailureName(string identifier) =>
        identifier is "Left" or "EncinaError" || identifier.EndsWith("Errors", StringComparison.Ordinal);

    private static bool MentionsCancellation(SyntaxNode node) =>
        node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(static name => CancellationNames.Contains(name.Identifier.Text));

    // The nodes of a block that belong to the same function: lambdas, anonymous methods and local functions
    // are other functions, so their returns and names are not the catch's.
    private static IEnumerable<SyntaxNode> OwnNodes(SyntaxNode block) =>
        block.DescendantNodes(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax));
}
