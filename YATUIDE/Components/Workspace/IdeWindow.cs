using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Commands.GitDiff;
using YATUIDE.Components.Terminal;

namespace YATUIDE.Components.Workspace;

internal sealed partial class IdeWindow : Window
{
    private readonly IApplication app;
    private readonly TerminalTabs panel = new();
    private readonly SidebarView sidebar;
    private readonly GitPreviewView preview = new() { Width = Dim.Fill(), Height = Dim.Fill() };
    private TerminalView? displayedTerminal;
    private long nextDirectoryRead;

    public IdeWindow(IApplication app)
    {
        this.app = app;
        sidebar = new SidebarView(OpenGitFile);
        Add(sidebar, panel, preview);
        app.Keyboard.KeyDown += HandleShortcut;
    }

    public bool Update()
    {
        sidebar.RestoreResponsiveLayout();
        panel.UpdateTerminals();
        preview.UpdatePreview();

        var active = panel.ActiveTerminal;
        UpdateTerminalTitle(active);
        bool terminalChanged = displayedTerminal != active;
        displayedTerminal = active;
        if (sidebar.Visible && (terminalChanged || Environment.TickCount64 >= nextDirectoryRead))
            UpdateDirectory(refresh: terminalChanged);

        return true;
    }

    private void ToggleSidebar(SidebarContent content)
    {
        if (sidebar.Content != content)
        {
            ShowSidebar(content);
            return;
        }

        ShowSidebar(SidebarContent.Hidden);
        ClosePreview();
    }

    private void ShowSidebar(SidebarContent content)
    {
        if (preview.Visible && content != SidebarContent.GitDiff)
            ClosePreview();

        sidebar.ShowContent(content);
        Pos left = sidebar.Visible ? Pos.Right(sidebar) : Pos.Absolute(0);
        panel.X = left;
        preview.X = left;
        if (sidebar.Visible)
            UpdateDirectory(refresh: true);
        if (content == SidebarContent.GitDiff)
            sidebar.FocusContent();
    }

    private void FocusLeft()
    {
        if (!sidebar.Visible)
            ShowSidebar(SidebarContent.Explorer);

        sidebar.FocusContent();
    }

    private void FocusRight()
    {
        if (preview.Visible)
            preview.FocusFile();
        else
            panel.FocusActiveTerminal();
    }

    private void ClosePreview()
    {
        panel.Visible = true;
        if (preview.Visible)
            preview.CloseFile();

        panel.FocusActiveTerminal();
    }

    private void OpenGitFile(string root, GitChange change)
    {
        panel.Visible = false;
        preview.Visible = true;
        preview.Open(root, change);
    }

    private void UpdateDirectory(bool refresh = false)
    {
        nextDirectoryRead = Environment.TickCount64 + 250;
        sidebar.UpdateDirectory(panel.ActiveTerminal.ReadWorkingDirectory(), refresh);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            app.Keyboard.KeyDown -= HandleShortcut;

        base.Dispose(disposing);
    }
}
