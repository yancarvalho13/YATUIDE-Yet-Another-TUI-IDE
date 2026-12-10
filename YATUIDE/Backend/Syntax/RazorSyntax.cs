using Microsoft.AspNetCore.Razor.Language;

namespace YATUIDE.Backend.Syntax;

internal static class RazorSyntax
{
    private static readonly RazorProjectEngine Engine = RazorProjectEngine.Create(
        RazorConfiguration.Default, RazorProjectFileSystem.Create(AppContext.BaseDirectory));

    public static SyntaxSpan[] Classify(string source, string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var document = RazorSourceDocument.Create(source, path);
        string fileKind = FileKinds.GetFileKindFromFilePath(path);
        var generated = Engine.ProcessDesignTime(document, fileKind, [], []).GetCSharpDocument();
        var spans = CSharpSyntax.Classify(generated.GeneratedCode, token);
        var result = new List<SyntaxSpan>();
        int first = 0;

        foreach (var mapping in generated.SourceMappings.OrderBy(mapping => mapping.GeneratedSpan.AbsoluteIndex))
        {
            token.ThrowIfCancellationRequested();
            int start = mapping.GeneratedSpan.AbsoluteIndex;
            while (first < spans.Length && spans[first].End <= start)
                first++;

            AddMappedSpans(result, spans.AsSpan(first), mapping);
        }

        return result.OrderBy(span => span.Start).ToArray();
    }

    private static void AddMappedSpans(List<SyntaxSpan> result, ReadOnlySpan<SyntaxSpan> spans, SourceMapping mapping)
    {
        int start = mapping.GeneratedSpan.AbsoluteIndex;
        int end = start + mapping.GeneratedSpan.Length;
        foreach (SyntaxSpan span in spans)
        {
            if (span.Start >= end)
                break;

            int overlapStart = Math.Max(start, span.Start);
            int overlapEnd = Math.Min(end, span.End);
            if (overlapEnd > overlapStart)
                result.Add(new(mapping.OriginalSpan.AbsoluteIndex + overlapStart - start, overlapEnd - overlapStart, span.Style));
        }
    }
}
