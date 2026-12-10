using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Backend.Editing;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorView : FrameView
{
    private readonly EditorBuffer buffer = new() { Width = Dim.Fill(), Height = Dim.Fill(1) };
    private readonly TextField command = new() { X = 1, Y = Pos.AnchorEnd(1), Width = Dim.Fill(), Visible = false };
    private readonly Label status = new() { Y = Pos.AnchorEnd(1), Width = Dim.Fill(), Height = 1 };
    private readonly EditorHighlighting highlighting;
    private EditableFile? file;
    private string contents = "";
    private string message = "";
    private Task<EditableFile>? loading;
    private Task<EditableFile>? saving;
    private bool closeAfterSave;
    public string? FilePath { get; private set; }
    public bool HasChanges => file is not null && contents != file.Text;
    public bool IsSaving => saving is not null;
    public event Action? Closed;
    public event Action<string>? OpenFailed;

    public EditorView()
    {
        Visible = false;
        highlighting = new(buffer);
        buffer.CommandRequested = OpenCommand;
        buffer.ModeChanged += () => ShowMessage("");
        buffer.ContentsChanged += (_, _) => BufferChanged();
        buffer.HasFocusChanged += (_, _) => buffer.ResetChord();
        command.KeyDown += CommandKeyDown;
        Add(buffer, status, command);
    }

    public void Open(string path)
    {
        FilePath = path;
        buffer.ReadOnly = true;
        Visible = true;
        loading = Task.Run(() => EditableFile.Read(path));
        ShowMessage("Carregando…");
        FocusBuffer();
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
        message = text;
        Render();
    }

    public void UpdateEditor()
    {
        UpdateFileOperations();
        highlighting.Update();
    }

    private void BufferChanged()
    {
        if (file is null)
            return;

        string current = buffer.Contents;
        if (contents != current)
        {
            contents = current;
            highlighting.Refresh(contents, IsCSharp);
        }

        ShowMessage("");
    }

    private void OpenCommand()
    {
        buffer.ReadOnly = true;
        command.Text = "";
        command.Visible = true;
        status.Width = 1;
        ShowMessage("");
        command.SetFocus();
    }

    private void CommandKeyDown(object? sender, Key key)
    {
        if (key.KeyCode is not (KeyCode.Enter or KeyCode.Esc))
            return;

        key.Handled = true;
        string requested = command.Text.Trim();
        command.Visible = false;
        status.Width = Dim.Fill();
        buffer.ReadOnly = false;
        FocusBuffer();
        Render();
        if (key.KeyCode == KeyCode.Enter)
            Execute(requested);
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

    private void Render()
    {
        string mode = command.Visible ? "Comando" : buffer.Inserting ? "Inserção" : "Normal";
        string name = string.Concat(Path.GetFileName(FilePath)?.Where(character => !char.IsControl(character)) ?? []);
        Title = $"{name}{(HasChanges ? " *" : "")} — {mode}";
        status.Text = command.Visible ? ":" : message;
    }

    private void Close()
    {
        Visible = false;
        highlighting.Refresh("", isCSharp: false);
        FilePath = null;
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
