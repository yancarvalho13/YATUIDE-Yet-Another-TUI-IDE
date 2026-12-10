using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Commands.Explorer;
using YATUIDE.Components.Commands.GitDiff;

namespace YATUIDE.Components.Workspace;

internal enum SidebarContent { Hidden, Explorer, GitDiff }

internal sealed class SidebarView : FrameView
{
    private const int MinimumSidebarWidth = 8;
    private const int MinimumTerminalWidth = 20;
    private readonly Dim fullHeight = Dim.Fill();
    private readonly ExplorerView explorer = new() { Width = Dim.Fill(), Height = Dim.Fill() };
    private readonly GitChangesView changes = new() { Width = Dim.Fill(), Height = Dim.Fill(), Visible = false };

    public SidebarContent Content { get; private set; }

    public SidebarView(Action<string, GitChange> openGitFile, Action<string> openEditor)
    {
        Arrangement = ViewArrangement.RightResizable;
        Width = Dim.Percent(30);
        Height = fullHeight;
        Visible = false;
        explorer.KeyBindings.Add(Key.J, Command.Down);
        explorer.KeyBindings.Add(Key.K, Command.Up);
        changes.KeyBindings.Add(Key.J, Command.Down);
        changes.KeyBindings.Add(Key.K, Command.Up);
        changes.FileOpened += openGitFile;
        explorer.FileOpened += openEditor;
        Add(explorer, changes);
    }

    public void ShowContent(SidebarContent content)
    {
        Content = content;
        Title = content == SidebarContent.GitDiff ? "Git Diff" : "Explorer";
        explorer.Visible = content == SidebarContent.Explorer;
        changes.Visible = content == SidebarContent.GitDiff;
        Visible = content != SidebarContent.Hidden;
    }

    public void FocusContent()
    {
        if (Content == SidebarContent.GitDiff)
            changes.SetFocus();
        else if (Content == SidebarContent.Explorer)
            explorer.SetFocus();
    }

    public void UpdateDirectory(string directory, bool refresh)
    {
        if (Content == SidebarContent.GitDiff)
            changes.Refresh(directory, refresh);
        else if (Content == SidebarContent.Explorer)
            explorer.ShowDirectory(directory, refresh);
    }

    public void RestoreResponsiveLayout()
    {
        if (Height == fullHeight)
            return;

        // Terminal.Gui replaces relative dimensions with absolute ones during a border drag.
        int preferredWidth = Math.Max(MinimumSidebarWidth, Frame.Width);
        Height = fullHeight;
        Width = Dim.Func(_ =>
        {
            int availableWidth = SuperView?.Viewport.Width ?? preferredWidth + MinimumTerminalWidth;
            return Math.Min(preferredWidth, Math.Max(0, availableWidth - MinimumTerminalWidth));
        });
    }
}
