using Terminal.Gui.Drawing;
using Terminal.Gui.Text;
using YATUIDE.Backend.Syntax;

namespace YATUIDE.Components.Editor;

internal sealed class EditorHighlighting(EditorBuffer buffer) : IDisposable
{
    private CancellationTokenSource? cancellation;
    private Task<SyntaxStyle?[][]>? pending;

    public void Refresh(string text, string? path)
    {
        Dispose();
        buffer.Highlighting = [];
        buffer.SetNeedsDraw();
        string? extension = Path.GetExtension(path)?.ToLowerInvariant();
        if (path is null || extension is not (".cs" or ".razor" or ".cshtml"))
            return;

        cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        pending = Task.Run(async () =>
        {
            await Task.Delay(250, token);
            var spans = extension == ".cs" ? CSharpSyntax.Classify(text, token) : RazorSyntax.Classify(text, path, token);
            return BuildRows(text, spans, token);
        }, token);
    }

    public void Update()
    {
        if (pending is not { IsCompletedSuccessfully: true })
            return;

        buffer.Highlighting = pending.Result;
        pending = null;
        buffer.SetNeedsDraw();
    }

    public void Dispose()
    {
        cancellation?.Cancel();
        cancellation?.Dispose();
        cancellation = null;
        pending = null;
    }

    private static SyntaxStyle?[][] BuildRows(string text, SyntaxSpan[] spans, CancellationToken token)
    {
        int offset = 0;
        int index = 0;
        return text.Split('\n').Select(line =>
        {
            token.ThrowIfCancellationRequested();
            var row = new List<SyntaxStyle?>();
            foreach (string grapheme in GraphemeHelper.GetGraphemes(line))
            {
                while (index < spans.Length && spans[index].End <= offset)
                    index++;

                int end = offset + grapheme.Length;
                row.Add(index < spans.Length && spans[index].Start < end ? spans[index].Style : null);
                offset = end;
            }

            offset++;
            return row.ToArray();
        }).ToArray();
    }
}
