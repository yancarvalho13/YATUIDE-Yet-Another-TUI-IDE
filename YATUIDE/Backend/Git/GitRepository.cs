using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace YATUIDE.Backend.Git;

internal sealed record GitChange(string Path, string Status)
{
    public bool Untracked => Status == "??";
}

internal sealed record GitStatus(string? Root, GitChange[] Changes, string? Error = null);

internal sealed record GitDiff(string Text, string? Commit = null);

internal static class GitRepository
{
    public static async Task<GitStatus> ReadStatus(string directory)
    {
        try
        {
            var root = await Run(directory, ["rev-parse", "--show-toplevel"]);
            if (root.ExitCode != 0)
                return new(null, [], root.Error.Contains("not a git repository") ? "Fora de um repositório Git." : root.Error);

            string path = root.Output.TrimEnd('\r', '\n');
            var status = await Run(path, ["status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames"]);
            return status.ExitCode == 0
                ? new(path, ParseStatus(status.Output))
                : new(path, [], status.Error);
        }
        catch (Exception error) when (error is Win32Exception or IOException or OperationCanceledException)
        {
            return new(null, [], error.Message);
        }
    }

    public static async Task<GitDiff> ReadDiff(string root, GitChange change)
    {
        string[] options = ["diff", "--no-color", "--no-ext-diff", "--no-textconv", "--no-renames"];
        if (change.Untracked)
            return new(await DiffOutput(root, [.. options, "--no-index", "--", "/dev/null", change.Path]));

        var head = await Run(root, ["rev-parse", "--verify", "HEAD"]);
        if (head.ExitCode == 0)
        {
            string commit = head.Output.Trim();
            return new(await DiffOutput(root, [.. options, commit, "--", change.Path]), commit);
        }

        var emptyTree = await Run(root, ["hash-object", "-t", "tree", "--stdin"], closeInput: true);
        if (emptyTree.ExitCode != 0)
            return new(emptyTree.Error);

        return new(await DiffOutput(root, [.. options, emptyTree.Output.Trim(), "--", change.Path]));
    }

    public static async Task<string?> ReadCommittedFile(string root, string commit, string path)
    {
        var entry = await Run(root, ["ls-tree", "--format=%(objectmode) %(objectname)", commit, "--", path]);
        string[] fields = entry.Output.TrimEnd().Split(' ', 2);
        if (entry.ExitCode != 0 || fields is not [("100644" or "100755"), var blob])
            return null;

        var result = await Run(root, ["cat-file", "blob", blob]);
        return result.ExitCode == 0 && !result.Output.Contains('\0') ? result.Output : null;
    }

    private static GitChange[] ParseStatus(string output) => output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
        .Where(entry => entry.Length > 3 && entry[2] == ' ')
        .Select(entry => new GitChange(entry[3..], entry[..2]))
        .ToArray();

    private static async Task<string> DiffOutput(string root, string[] arguments)
    {
        var result = await Run(root, arguments);
        return result.ExitCode is 0 or 1 && result.Error.Length == 0 ? result.Output : result.Error;
    }

    private static async Task<(int ExitCode, string Output, string Error)> Run(
        string directory, string[] arguments, bool closeInput = false)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            RedirectStandardInput = closeInput,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        start.Environment["LC_ALL"] = "C";
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("core.fsmonitor=false");
        start.ArgumentList.Add("--literal-pathspecs");
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);

        using Process process = Process.Start(start) ?? throw new IOException("Não foi possível iniciar o Git.");
        if (closeInput)
            process.StandardInput.Close();

        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await output, (await error).TrimEnd());
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill();

            throw new IOException("O Git excedeu o tempo de resposta.");
        }
    }
}
