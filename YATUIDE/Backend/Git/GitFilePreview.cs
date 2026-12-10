using System.ComponentModel;

namespace YATUIDE.Backend.Git;

internal sealed record GitFilePreview(string Current, string Diff)
{
    public static async Task<GitFilePreview> Read(string root, GitChange change)
    {
        string current = await CurrentFile(Path.Combine(root, change.Path));
        try
        {
            string diff = await GitRepository.ReadDiff(root, change);
            return new(current, string.IsNullOrEmpty(diff) ? "Sem diferenças." : diff);
        }
        catch (Exception error) when (error is IOException or Win32Exception or OperationCanceledException)
        {
            return new(current, error.Message);
        }
    }

    private static async Task<string> CurrentFile(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.LinkTarget is string target)
                return target;

            if (!file.Exists)
                return "Arquivo ausente na árvore de trabalho.";

            string content = await File.ReadAllTextAsync(path);
            return content.Contains('\0') ? "Arquivo binário." : content;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return error.Message;
        }
    }
}
