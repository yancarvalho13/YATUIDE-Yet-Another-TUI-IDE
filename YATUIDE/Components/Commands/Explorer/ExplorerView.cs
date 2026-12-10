using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Syntax;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Commands.Explorer;

internal sealed class ExplorerView : TreeView<FileSystemInfo>
{
    private const int GitRefreshInterval = 1200;
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static readonly Color DarkAmber = new(120, 65, 0);

    private string? currentDirectory;
    private Task<GitStatus>? pendingStatus;
    private long nextGitRefresh;
    private HashSet<string> changedPaths = new(PathComparer);

    public event Action<string>? FileOpened;

    public ExplorerView() : base(new DelegateTreeBuilder<FileSystemInfo>(ReadChildren, IsFolder))
    {
        AspectGetter = item => item is DirectoryInfo ? $"📁 {item.Name}" : item.Name;
        ColorGetter = GetGitColor;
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

    private Scheme? GetGitColor(FileSystemInfo item)
    {
        if (!changedPaths.Contains(item.FullName))
            return null;

        Scheme scheme = GetScheme();
        return new Scheme(scheme)
        {
            Normal = Highlight(scheme.Normal),
            Focus = Highlight(scheme.Focus),
            Active = Highlight(scheme.Active)
        };
    }

    private GuiAttribute Highlight(GuiAttribute attribute)
    {
        Color background = attribute.Background == Color.None
            ? App?.Driver?.DefaultAttribute?.Background ?? Color.Black
            : attribute.Background;
        Color foreground = SyntaxPalette.IsLight(background) ? DarkAmber : Color.BrightYellow;
        return attribute with { Foreground = foreground.EnsureContrastAgainst(background) };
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
