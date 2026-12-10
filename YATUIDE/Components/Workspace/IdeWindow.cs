using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Commands.GitDiff;
using YATUIDE.Components.Terminal;
using YATUIDE.Components.Editor;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Workspace;

internal sealed partial class IdeWindow : Window
{
    private readonly IApplication app;
    private readonly ThemeSelection themes;
    private readonly TerminalTabs panel;
    private readonly SidebarView sidebar;
    private readonly EditorView editor;
    private readonly GitPreviewView preview;
    private TerminalView? displayedTerminal;
    private long nextDirectoryRead;

    public IdeWindow(IApplication app, ThemeSelection themes)
    {
        this.app = app;
        this.themes = themes;
        panel = new TerminalTabs(themes);
        sidebar = new SidebarView(OpenGitFile, OpenEditor);
        editor = new EditorView(themes) { Width = Dim.Fill(), Height = Dim.Fill(), Visible = false };
        preview = new GitPreviewView(themes) { Width = Dim.Fill(), Height = Dim.Fill() };
        editor.Closed += RestoreTerminal;
        editor.OpenFailed += ShowOpenError;
        Add(sidebar, panel, preview, editor);
        app.Keyboard.KeyDown += HandleShortcut;
    }

    public bool Update()
    {
        sidebar.RestoreResponsiveLayout();
        panel.UpdateTerminals(keepLast: editor.Visible || preview.Visible || palette is not null || editorDialogOpen);
        if (panel.Count == 0)
        {
            app.RequestStop(this);
            return false;
        }

        preview.UpdatePreview();
        editor.UpdateEditor();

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
        editor.X = left;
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
        if (editor.Visible)
            editor.FocusBuffer();
        else if (preview.Visible)
            preview.FocusFile();
        else
            panel.FocusActiveTerminal();
    }

    private void ClosePreview()
    {
        if (!preview.Visible)
            return;

        preview.CloseFile();
        RestoreTerminal();
    }

    private void RestoreTerminal()
    {
        panel.Visible = true;
        panel.FocusActiveTerminal();
    }

    private void OpenGitFile(string root, GitChange change)
    {
        if (EditorBlocks("abrir a prévia"))
            return;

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
