using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace YATUIDE.Backend.Git;

internal sealed class CSharpPreview
{
    public PreviewLine[] Lines { get; }

    public CSharpPreview(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var textLines = tree.GetText().Lines;
        var styles = new List<SyntaxSpan>?[textLines.Count];
        var root = tree.GetRoot();

        foreach (var token in root.DescendantTokens())
            AddStyle(textLines, styles, token.Span, TokenStyle(token));

        foreach (var trivia in root.DescendantTrivia())
            AddStyle(textLines, styles, trivia.Span, TriviaStyle(trivia.Kind()));

        Lines = textLines.Select((line, index) => new PreviewLine(line.ToString(),
            Syntax: styles[index]?.OrderBy(span => span.Start).ToArray())).ToArray();
    }

    public IReadOnlyList<SyntaxSpan>? Match(int number, ReadOnlySpan<char> text)
    {
        if (number <= 0 || number > Lines.Length)
            return null;

        PreviewLine line = Lines[number - 1];
        return text.SequenceEqual(line.Text) ? line.Syntax ?? [] : null;
    }

    private static void AddStyle(TextLineCollection lines, List<SyntaxSpan>?[] styles, TextSpan span,
        SyntaxStyle? style)
    {
        if (style is null || span.IsEmpty)
            return;

        int lastLine = lines.IndexOf(span.End - 1);
        for (int index = lines.IndexOf(span.Start); index <= lastLine; index++)
        {
            TextLine line = lines[index];
            int start = Math.Max(span.Start, line.Start);
            int end = Math.Min(span.End, line.End);
            if (end > start)
                (styles[index] ??= []).Add(new(start - line.Start, end - start, style.Value));
        }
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
        _ => null
    };

    private static bool IsVar(SyntaxToken token) =>
        token.Parent is TypeSyntax { IsVar: true } type && type.Parent switch
        {
            VariableDeclarationSyntax declaration => declaration.Type == type,
            ForEachStatementSyntax statement => statement.Type == type,
            DeclarationExpressionSyntax declaration => declaration.Type == type,
            _ => false
        };
}
