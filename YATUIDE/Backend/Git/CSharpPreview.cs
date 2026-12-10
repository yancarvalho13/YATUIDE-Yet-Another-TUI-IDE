using Microsoft.CodeAnalysis.Text;
using YATUIDE.Backend.Syntax;

namespace YATUIDE.Backend.Git;

internal sealed class CSharpPreview
{
    public PreviewLine[] Lines { get; }

    public CSharpPreview(string source)
    {
        var textLines = SourceText.From(source).Lines;
        var styles = new List<SyntaxSpan>?[textLines.Count];
        foreach (SyntaxSpan span in CSharpSyntax.Classify(source))
            AddStyle(textLines, styles, span);

        Lines = textLines.Select((line, index) => new PreviewLine(line.ToString(),
            Syntax: styles[index])).ToArray();
    }

    public IReadOnlyList<SyntaxSpan>? Match(int number, ReadOnlySpan<char> text)
    {
        if (number <= 0 || number > Lines.Length)
            return null;

        PreviewLine line = Lines[number - 1];
        return text.SequenceEqual(line.Text) ? line.Syntax ?? [] : null;
    }

    private static void AddStyle(TextLineCollection lines, List<SyntaxSpan>?[] styles, SyntaxSpan span)
    {
        int lastLine = lines.IndexOf(span.End - 1);
        for (int index = lines.IndexOf(span.Start); index <= lastLine; index++)
        {
            TextLine line = lines[index];
            int start = Math.Max(span.Start, line.Start);
            int end = Math.Min(span.End, line.End);
            if (end > start)
                (styles[index] ??= []).Add(new(start - line.Start, end - start, span.Style));
        }
    }
}
