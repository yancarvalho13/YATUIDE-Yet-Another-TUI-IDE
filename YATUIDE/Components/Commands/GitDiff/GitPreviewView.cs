using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Commands.GitDiff;

internal sealed class GitPreviewView : FrameView
{
    private readonly ThemeSelection themes;
    private readonly ListView text = new() { Width = Dim.Fill(), Height = Dim.Fill() };
    private Task<GitFilePreview>? pending;
    private GitFilePreview? content;
    private string file = "";
    private bool showDiff = true;

    public GitPreviewView(ThemeSelection themes)
    {
        this.themes = themes;
        Visible = false;
        text.KeyBindings.Add(Key.J, Command.Down);
        text.KeyBindings.Add(Key.K, Command.Up);
        Add(text);
    }

    public void Open(string root, GitChange change)
    {
        file = GitChangesView.DisplayLine(change.Path);
        showDiff = true;
        content = null;
        pending = Task.Run(() => GitFilePreview.Read(root, change));
        Render();
        FocusFile();
    }

    public void FocusFile() => text.SetFocus();

    public void CloseFile()
    {
        Visible = false;
        pending = null;
        content = null;
        file = "";
        text.Source = null;
    }

    public void UpdatePreview()
    {
        if (pending is not { IsCompleted: true })
            return;

        content = pending.GetAwaiter().GetResult();
        pending = null;
        Render();
    }

    public void ToggleMode()
    {
        showDiff = !showDiff;
        Render();
    }

    private void Render()
    {
        Title = $"{(showDiff ? "Diff" : "Arquivo atual")} — {file}";
        var lines = (showDiff ? content?.Diff : content?.Current) ?? [new("Carregando…")];
        text.Source = new PreviewSource(lines, themes);
        text.SelectedItem = 0;
    }
}
