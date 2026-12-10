using System.Text.RegularExpressions;
using YATUIDE.Backend.Syntax;

namespace YATUIDE.Backend.Git;

internal static partial class DiffPreview
{
    public static PreviewLine[] ReadLines(string diff, CSharpPreview? current, CSharpPreview? previous)
    {
        var lines = diff.Split('\n');
        var preview = new PreviewLine[lines.Length];
        Hunk? hunk = null;
        for (int index = 0; index < lines.Length; index++)
            preview[index] = ReadLine(lines[index].TrimEnd('\r'), current, previous, ref hunk);

        return preview;
    }

    private static PreviewLine ReadLine(string line, CSharpPreview? current, CSharpPreview? previous, ref Hunk? hunk)
    {
        if (line.StartsWith("@@ ", StringComparison.Ordinal))
            hunk = Hunk.Parse(line);
        else if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            hunk = null;
        else if (hunk is not null)
            return hunk.Read(line, current, previous);

        return new(line);
    }

    [GeneratedRegex(@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@(?: |$)", RegexOptions.CultureInvariant)]
    private static partial Regex Header();

    private sealed class Hunk(int oldLine, int oldCount, int newLine, int newCount)
    {
        private int oldLine = oldLine;
        private int oldCount = oldCount;
        private int newLine = newLine;
        private int newCount = newCount;

        public static Hunk? Parse(string line)
        {
            Match match = Header().Match(line);
            if (!match.Success || !int.TryParse(match.Groups[1].ValueSpan, out int oldLine)
                || !TryReadCount(match.Groups[2], out int oldCount)
                || !int.TryParse(match.Groups[3].ValueSpan, out int newLine)
                || !TryReadCount(match.Groups[4], out int newCount))
                return null;

            return new(oldLine, oldCount, newLine, newCount);
        }

        public PreviewLine Read(string text, CSharpPreview? current, CSharpPreview? previous)
        {
            // With diff.suppressBlankEmpty, Git omits the prefix from blank context lines.
            char prefix = text.Length == 0 ? ' ' : text[0];
            ReadOnlySpan<char> body = text.Length == 0 ? [] : text.AsSpan(1);
            return prefix switch
            {
                '+' when newCount > 0 => new(text, '+', TakeNew(current, body), 1),
                '-' when oldCount > 0 => new(text, '-', TakeOld(previous, body), 1),
                ' ' when oldCount > 0 && newCount > 0 => Context(text, current, body),
                _ => new(text)
            };
        }

        private PreviewLine Context(string text, CSharpPreview? current, ReadOnlySpan<char> body)
        {
            oldCount--;
            oldLine++;
            return new(text, Syntax: TakeNew(current, body), SyntaxOffset: 1);
        }

        private IReadOnlyList<SyntaxSpan>? TakeOld(CSharpPreview? source, ReadOnlySpan<char> body)
        {
            oldCount--;
            int number = oldLine++;
            return source?.Match(number, body);
        }

        private IReadOnlyList<SyntaxSpan>? TakeNew(CSharpPreview? source, ReadOnlySpan<char> body)
        {
            newCount--;
            int number = newLine++;
            return source?.Match(number, body);
        }

        private static bool TryReadCount(Group group, out int count) =>
            int.TryParse(group.Success ? group.ValueSpan : "1", out count);
    }
}
