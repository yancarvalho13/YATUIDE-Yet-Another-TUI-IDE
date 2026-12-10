using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace YATUIDE.Backend.Syntax;

internal static class CSharpSyntax
{
    public static SyntaxSpan[] Classify(string source, CancellationToken cancellationToken = default)
    {
        var root = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)
            .GetRoot(cancellationToken);
        var spans = new List<SyntaxSpan>();
        foreach (var token in root.DescendantTokens())
            Add(spans, token.SpanStart, token.Span.Length, TokenStyle(token), cancellationToken);

        foreach (var trivia in root.DescendantTrivia())
            Add(spans, trivia.SpanStart, trivia.Span.Length, TriviaStyle(trivia.Kind()), cancellationToken);

        return spans.OrderBy(span => span.Start).ToArray();
    }

    private static void Add(List<SyntaxSpan> spans, int start, int length, SyntaxStyle? style,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (style is SyntaxStyle value && length > 0)
            spans.Add(new(start, length, value));
    }

    private static SyntaxStyle? TriviaStyle(SyntaxKind kind) => kind switch
    {
        SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
            or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia =>
            SyntaxStyle.Comment,
        _ => null
    };

    private static SyntaxStyle? TokenStyle(SyntaxToken token) => token.Kind() switch
    {
        SyntaxKind.NumericLiteralToken => SyntaxStyle.Number,
        SyntaxKind.StringLiteralToken or SyntaxKind.Utf8StringLiteralToken or SyntaxKind.CharacterLiteralToken
            or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken
            or SyntaxKind.Utf8SingleLineRawStringLiteralToken or SyntaxKind.Utf8MultiLineRawStringLiteralToken
            or SyntaxKind.InterpolatedStringStartToken or SyntaxKind.InterpolatedVerbatimStringStartToken
            or SyntaxKind.InterpolatedSingleLineRawStringStartToken or SyntaxKind.InterpolatedMultiLineRawStringStartToken
            or SyntaxKind.InterpolatedStringTextToken or SyntaxKind.InterpolatedStringEndToken
            or SyntaxKind.InterpolatedRawStringEndToken => SyntaxStyle.String,
        var kind when SyntaxFacts.IsKeywordKind(kind) => SyntaxStyle.Keyword,
        SyntaxKind.IdentifierToken when IsVar(token) => SyntaxStyle.Keyword,
        SyntaxKind.IdentifierToken when IsMethodName(token) => SyntaxStyle.Method,
        _ => null
    };

    private static bool IsMethodName(SyntaxToken token) => token.Parent switch
    {
        MethodDeclarationSyntax method => method.Identifier == token,
        LocalFunctionStatementSyntax function => function.Identifier == token,
        SimpleNameSyntax name when name.Identifier == token => IsInvokedName(name),
        _ => false
    };

    private static bool IsInvokedName(SimpleNameSyntax name)
    {
        if (name is IdentifierNameSyntax { Identifier.Text: "nameof" } &&
            name.Parent is InvocationExpressionSyntax)
            return false;

        ExpressionSyntax target = name.Parent switch
        {
            MemberAccessExpressionSyntax member when member.Name == name => member,
            MemberBindingExpressionSyntax binding when binding.Name == name => binding,
            _ => name
        };

        return target.Parent is InvocationExpressionSyntax invocation && invocation.Expression == target;
    }

    private static bool IsVar(SyntaxToken token) =>
        token.Parent is TypeSyntax { IsVar: true } type && type.Parent switch
        {
            VariableDeclarationSyntax declaration => declaration.Type == type,
            ForEachStatementSyntax statement => statement.Type == type,
            DeclarationExpressionSyntax declaration => declaration.Type == type,
            _ => false
        };
}
