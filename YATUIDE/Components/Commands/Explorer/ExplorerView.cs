using Terminal.Gui.Views;

namespace YATUIDE.Components.Commands.Explorer;

internal sealed class ExplorerView : TreeView<FileSystemInfo>
{
    private string? currentDirectory;

    public ExplorerView() : base(new DelegateTreeBuilder<FileSystemInfo>(ReadChildren, IsFolder))
    {
        AspectGetter = item => item.Name;
    }

    public void ShowDirectory(string directory, bool refresh)
    {
        if (!refresh && string.Equals(directory, currentDirectory, StringComparison.Ordinal))
            return;

        var root = new DirectoryInfo(directory);
        currentDirectory = root.FullName;
        ClearObjects();
        AddObject(root);
        Expand(root);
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
