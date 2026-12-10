using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;

namespace YATUIDE.Components.Commands.GitDiff;

internal sealed class GitChangesView : TreeView
{
    private GitStatus? status;
    private Task<GitStatus>? pending;
    private string? requestedDirectory;
    private long nextRefresh;

    public event Action<string, GitChange>? FileOpened;

    public void Refresh(string directory, bool force = false)
    {
        if (requestedDirectory != directory)
        {
            requestedDirectory = directory;
            pending = null;
            Show(new(null, [], "Consultando o Git…"));
            force = true;
        }

        if (pending is { IsCompleted: true })
        {
            Show(pending.GetAwaiter().GetResult());
            pending = null;
        }

        if (pending is not null || (!force && Environment.TickCount64 < nextRefresh))
            return;

        nextRefresh = Environment.TickCount64 + 1200;
        pending = Task.Run(() => GitRepository.ReadStatus(directory));
    }

    private void Show(GitStatus current)
    {
        if (status is not null && current.Root == status.Root && current.Error == status.Error &&
            current.Changes.SequenceEqual(status.Changes))
            return;

        string? selectedPath = (SelectedObject?.Tag as GitChange)?.Path;
        status = current;
        ClearObjects();
        if (current.Error is not null)
        {
            AddObject(new TreeNode { Text = DisplayLine(current.Error) });
            return;
        }

        var tracked = new TreeNode { Text = "Tracked" };
        var untracked = new TreeNode { Text = "Untracked" };
        ITreeNode? selected = null;
        foreach (GitChange change in current.Changes)
        {
            string name = DisplayLine(change.Path);
            var item = new TreeNode { Text = change.Untracked ? name : $"[{change.Status.Trim()}] {name}", Tag = change };
            (change.Untracked ? untracked : tracked).Children.Add(item);
            if (change.Path == selectedPath)
                selected = item;
        }

        AddObjects([tracked, untracked]);
        Expand(tracked);
        Expand(untracked);
        SelectedObject = selected ?? tracked.Children.FirstOrDefault() ?? untracked.Children.FirstOrDefault() ?? tracked;
    }

    protected override bool OnKeyDown(Key key)
    {
        if (key.KeyCode != KeyCode.Space)
            return base.OnKeyDown(key);

        if (status?.Root is string root && SelectedObject?.Tag is GitChange change)
            FileOpened?.Invoke(root, change);

        return true;
    }

    internal static string DisplayLine(string text) => string.Concat(text.Select(character =>
        char.IsControl(character) ? ' ' : character));
}
