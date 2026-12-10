using System.ComponentModel;

namespace YATUIDE.Backend.Git;

internal enum SyntaxStyle { Keyword, Comment, String, Number }

internal readonly record struct SyntaxSpan(int Start, int Length, SyntaxStyle Style);

internal sealed record PreviewLine(string Text, char Change = ' ', IReadOnlyList<SyntaxSpan>? Syntax = null,
    int SyntaxOffset = 0)
{
    public static PreviewLine[] Plain(string text) =>
        text.ReplaceLineEndings("\n").Split('\n').Select(line => new PreviewLine(line)).ToArray();
}

internal sealed record GitFilePreview(PreviewLine[] Current, PreviewLine[] Diff)
{
    public static async Task<GitFilePreview> Read(string root, GitChange change)
    {
        var (text, isFile) = await CurrentFile(Path.Combine(root, change.Path));
        bool isCSharp = Path.GetExtension(change.Path).Equals(".cs", StringComparison.OrdinalIgnoreCase);
        CSharpPreview? current = isCSharp && isFile ? new(text) : null;
        var currentLines = current?.Lines ?? PreviewLine.Plain(text);

        try
        {
            GitDiff diff = await GitRepository.ReadDiff(root, change);
            if (diff.Text.Length == 0)
                return new(currentLines, PreviewLine.Plain("Sem diferenças."));

            CSharpPreview? previous = isCSharp ? await ReadPrevious(root, diff, change.Path) : null;
            return new(currentLines, DiffPreview.ReadLines(diff.Text, current, previous));
        }
        catch (Exception error) when (IsReadError(error))
        {
            return new(currentLines, PreviewLine.Plain(error.Message));
        }
    }

    private static async Task<CSharpPreview?> ReadPrevious(string root, GitDiff diff, string path)
    {
        if (diff.Commit is not string commit || !diff.Text.Contains("\n@@ ", StringComparison.Ordinal))
            return null;

        try
        {
            string? source = await GitRepository.ReadCommittedFile(root, commit, path);
            return source is null ? null : new(source);
        }
        catch (Exception error) when (IsReadError(error))
        {
            return null;
        }
    }

    private static bool IsReadError(Exception error) =>
        error is IOException or Win32Exception or OperationCanceledException;

    private static async Task<(string Text, bool IsFile)> CurrentFile(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.LinkTarget is string target)
                return (target, false);

            if (!file.Exists)
                return ("Arquivo ausente na árvore de trabalho.", false);

            string content = await File.ReadAllTextAsync(path);
            return content.Contains('\0') ? ("Arquivo binário.", false) : (content, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return (error.Message, false);
        }
    }
}
