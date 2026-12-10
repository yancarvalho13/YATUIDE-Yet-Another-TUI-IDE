using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Editing;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorView : FrameView
{
    private readonly EditorBuffer buffer;
    private readonly TextField command = new() { X = 1, Y = Pos.AnchorEnd(1), Visible = false };
    private readonly Label status = new() { Y = Pos.AnchorEnd(1), Height = 1 };
    private readonly EditorCursorPosition cursorPosition = new();
    private readonly EditorHighlighting highlighting;
    private EditableFile? file;
    private string contents = "";
    private Task<EditableFile>? loading;
    private Task<EditableFile>? saving;
    private bool closeAfterSave;
    public string? FilePath => file?.Path;
    public bool HasChanges => file is not null && contents != file.Text;
    public bool IsSaving => saving is not null;
    public event Action? Closed;
    public event Action<string>? OpenFailed;

    public EditorView(ThemeSelection themes)
    {
        buffer = new EditorBuffer(themes) { Width = Dim.Fill(), Height = Dim.Fill(1) };
        highlighting = new(buffer);
        command.Width = Dim.Fill(cursorPosition);
        status.Width = Dim.Fill(cursorPosition);
        buffer.UnwrappedCursorPositionChanged += (_, point) => cursorPosition.Show(point);
        buffer.CommandRequested = OpenCommand;
        buffer.ModeChanged += () => ShowMessage("");
        buffer.ContentsChanged += (_, _) => BufferChanged();
        buffer.HasFocusChanged += (_, _) => buffer.ResetChord();
        command.KeyDown += CommandKeyDown;
        Add(buffer, cursorPosition, status, command);
    }

    public void FocusBuffer()
    {
        if (command.Visible)
            command.SetFocus();
        else
            buffer.SetFocus();
    }

    public void ShowMessage(string text)
    {
        string mode = command.Visible ? "Comando" : buffer.Inserting ? "Inserção" : "Normal";
        string name = string.Concat(Path.GetFileName(FilePath)?.Where(character => !char.IsControl(character)) ?? []);
        Title = $"{name}{(HasChanges ? " *" : "")} — {mode}";
        status.Text = command.Visible ? ":" : text;
    }

    public void UpdateEditor()
    {
        UpdateFileOperations();
        highlighting.Update();
    }

    private void BufferChanged()
    {
        if (file is null || buffer.ReadOnly)
            return;

        string current = buffer.Contents;
        if (contents == current)
            return;

        contents = current;
        highlighting.Refresh(contents, FilePath);
        ShowMessage("");
    }

    private void OpenCommand()
    {
        buffer.ReadOnly = true;
        command.Text = "";
        SetCommandVisible(true);
        ShowMessage("");
        command.SetFocus();
    }

    private void CommandKeyDown(object? sender, Key key)
    {
        if (key.KeyCode is not (KeyCode.Enter or KeyCode.Esc))
            return;

        key.Handled = true;
        string requested = command.Text.Trim();
        SetCommandVisible(false);
        buffer.ReadOnly = false;
        FocusBuffer();
        ShowMessage("");
        if (key.KeyCode == KeyCode.Enter)
            Execute(requested);
    }

    private void SetCommandVisible(bool visible)
    {
        command.Visible = visible;
        status.Width = visible ? 1 : Dim.Fill(cursorPosition);
    }

    private void Execute(string requested)
    {
        switch (requested)
        {
            case "w": Save(close: false); break;
            case "wq": Save(close: true); break;
            case "q!": Close(); break;
            case "q" when !HasChanges: Close(); break;
            case "q": ShowMessage("Salve com :wq ou descarte com :q!."); break;
            case "": break;
            default: ShowMessage("Comando desconhecido. Use :w, :q, :wq ou :q!."); break;
        }
    }

    private void Close()
    {
        Visible = false;
        highlighting.Refresh("", path: null);
        file = null;
        buffer.Text = "";
        contents = "";
        Closed?.Invoke();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            highlighting.Dispose();

        base.Dispose(disposing);
    }
}
