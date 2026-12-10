using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;

namespace YATUIDE.Components.Commands.Explorer;

internal sealed class ExplorerView : TreeView<FileSystemInfo>
{
    private const int IconPrefixWidth = 3;
    private const int GitRefreshInterval = 1200;
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private string? currentDirectory;
    private Task<GitStatus>? pendingStatus;
    private long nextGitRefresh;
    private HashSet<string> changedPaths = new(PathComparer);

    public event Action<string>? FileOpened;

    public ExplorerView() : base(new DelegateTreeBuilder<FileSystemInfo>(ReadChildren, IsFolder))
    {
        AspectGetter = GetItemLabel;
        DrawLine += (_, args) => HighlightChangedName(args);
    }

    private string GetItemLabel(FileSystemInfo item)
    {
        if (item is DirectoryInfo)
        {
            string folderIcon = IsExpanded(item) ? "🗁" : "🗀";
            return $"{folderIcon}  {item.Name}/";
        }

        string fileIcon = item.Extension.Equals(".cs", StringComparison.OrdinalIgnoreCase) ? "C#" : "  ";
        return $"{fileIcon} {item.Name}";
    }

    protected override bool OnKeyDown(Key key)
    {
        if (key.KeyCode != KeyCode.Space || SelectedObject is not FileInfo file)
            return base.OnKeyDown(key);

        FileOpened?.Invoke(file.FullName);
        return true;
    }

    public void ShowDirectory(string directory, bool refresh)
    {
        var root = new DirectoryInfo(directory);
        if (!PathComparer.Equals(root.FullName, currentDirectory))
        {
            currentDirectory = root.FullName;
            pendingStatus = null;
            changedPaths.Clear();
            refresh = true;
        }

        if (refresh)
        {
            ClearObjects();
            AddObject(root);
            Expand(root);
        }

        RefreshGitStatus(root.FullName, refresh);
    }

    private void RefreshGitStatus(string directory, bool force)
    {
        if (pendingStatus is { IsCompleted: true })
        {
            ApplyGitStatus(pendingStatus.GetAwaiter().GetResult());
            pendingStatus = null;
        }

        if (pendingStatus is not null || (!force && Environment.TickCount64 < nextGitRefresh))
            return;

        nextGitRefresh = Environment.TickCount64 + GitRefreshInterval;
        pendingStatus = Task.Run(() => GitRepository.ReadStatus(directory));
    }

    private void ApplyGitStatus(GitStatus status)
    {
        var paths = new HashSet<string>(PathComparer);
        if (status.Root is string root && status.Error is null)
        {
            root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            foreach (GitChange change in status.Changes)
                AddChangedPath(paths, root, change.Path);
        }

        if (changedPaths.SetEquals(paths))
            return;

        changedPaths = paths;
        SetNeedsDraw();
    }

    private static void AddChangedPath(HashSet<string> paths, string root, string relativePath)
    {
        string? path = Path.GetFullPath(relativePath, root);
        while (path is not null && paths.Add(path) && !PathComparer.Equals(path, root))
            path = Path.GetDirectoryName(path);
    }

    private void HighlightChangedName(DrawTreeViewLineEventArgs<FileSystemInfo> args)
    {
        if (args.Handled || args is not { Model: { } item, Cells: { } cells } ||
            !changedPaths.Contains(item.FullName))
            return;

        for (int index = Math.Max(0, args.IndexOfModelText + IconPrefixWidth); index < cells.Count; index++)
        {
            var cell = cells[index];
            if (!string.IsNullOrWhiteSpace(cell.Grapheme) && cell.Attribute is { } attribute)
                cells[index] = cell with
                {
                    Attribute = attribute with { Style = attribute.Style | TextStyle.Bold | TextStyle.Underline }
                };
        }
    }

    private static IEnumerable<FileSystemInfo> ReadChildren(FileSystemInfo item)
    {
        if (item is not DirectoryInfo directory)
            return [];

        try
        {
            return directory.GetFileSystemInfos()
                .OrderBy(entry => entry is not DirectoryInfo)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static bool IsFolder(FileSystemInfo item) =>
        item is DirectoryInfo && (item.Attributes & FileAttributes.ReparsePoint) == 0;
}
