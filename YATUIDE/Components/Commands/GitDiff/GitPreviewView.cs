using System.Collections.ObjectModel;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Commands.GitDiff;

internal sealed class GitPreviewView : FrameView
{
    private readonly ListView text = new() { Width = Dim.Fill(), Height = Dim.Fill() };
    private Task<GitFilePreview>? pending;
    private GitFilePreview? content;
    private PreviewLine[] lines = [];
    private string file = "";
    private bool showDiff = true;

    public GitPreviewView()
    {
        Visible = false;
        text.KeyBindings.Add(Key.J, Command.Down);
        text.KeyBindings.Add(Key.L, Command.Up);
        text.RowRender += ColorLine;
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
        lines = [];
        file = "";
        text.SetSource<PreviewLine>(null);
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
        string value = (showDiff ? content?.Diff : content?.Current) ?? "Carregando…";
        lines = ReadLines(value, showDiff);
        text.SetSource(new ObservableCollection<PreviewLine>(lines));
        text.SelectedItem = 0;
    }

    private void ColorLine(object? sender, ListViewRowEventArgs args)
    {
        if (args.Row >= lines.Length || lines[args.Row].Color is not ColorName16 foreground)
            return;

        args.RowAttribute = new GuiAttribute(foreground, text.GetAttributeForRole(VisualRole.Normal).Background);
    }

    private static PreviewLine[] ReadLines(string value, bool diff)
    {
        string[] rows = value.ReplaceLineEndings("\n").Split('\n');
        var formatted = new PreviewLine[rows.Length];
        bool inHunk = false;
        for (int index = 0; index < rows.Length; index++)
        {
            string row = rows[index];
            if (diff && row.StartsWith("@@", StringComparison.Ordinal))
                inHunk = true;
            else if (row.StartsWith("diff --git ", StringComparison.Ordinal))
                inHunk = false;

            formatted[index] = new(GitChangesView.DisplayLine(row.Replace("\t", "    ")), LineColor(row, inHunk));
        }

        return formatted;
    }

    private static ColorName16? LineColor(string row, bool inHunk) =>
        !inHunk || row.Length == 0 ? null : row[0] switch
        {
            '+' => ColorName16.BrightGreen,
            '-' => ColorName16.BrightRed,
            _ => null
        };

    private sealed record PreviewLine(string Text, ColorName16? Color)
    {
        public override string ToString() => Text;
    }
}
