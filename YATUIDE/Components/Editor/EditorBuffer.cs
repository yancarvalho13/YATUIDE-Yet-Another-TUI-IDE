using System.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.Views;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Editor;

// This editor uses the pinned Terminal.Gui TextView for editing and history.
#pragma warning disable CS0618
internal sealed partial class EditorBuffer : TextView
#pragma warning restore CS0618
{
    private readonly ThemeSelection themes;
    private int pendingKey;

    public bool Inserting { get; private set; }
    public event Action? ModeChanged;
    public Action? CommandRequested { get; set; }
    public string Contents => Text.Replace("\r\n", "\n");

    public EditorBuffer(ThemeSelection themes)
    {
        this.themes = themes;
        Cursor = Cursor with { Style = CursorStyle.SteadyBlock };
        KeyBindings.Remove(Key.L.WithCtrl);
    }

    public void ResetChord() => pendingKey = 0;

    public void ResetMode()
    {
        Inserting = false;
        IsSelecting = false;
        ResetChord();
    }

    protected override bool OnKeyDown(Key key)
    {
        if (ReadOnly)
            return true;

        if (Inserting && key.KeyCode != KeyCode.Esc)
            return base.OnKeyDown(key);

        if (Inserting)
        {
            ResetMode();
            ModeChanged?.Invoke();
            SetNeedsDraw();
            return true;
        }

        int previousKey = pendingKey;
        ResetChord();
        ExecuteNormalKey(key, previousKey);

        return true;
    }

    protected override bool OnPaste(string text) => !Inserting || base.OnPaste(text);

    protected override bool OnMouseEvent(Mouse mouse) =>
        (!Inserting && mouse.Flags == ContextMenu?.MouseFlags) || base.OnMouseEvent(mouse);

    private void ExecuteNormalKey(Key key, int previousKey)
    {
        if (key.KeyCode == (KeyCode.CtrlMask | KeyCode.R))
        {
            Redo();
            return;
        }

        if (key.IsCtrl || key.IsAlt)
            return;

        switch (key.KeyCode)
        {
            case KeyCode.CursorLeft: InvokeCommand(Command.Left); return;
            case KeyCode.CursorRight: InvokeCommand(Command.Right); return;
            case KeyCode.CursorUp: InvokeCommand(Command.Up); return;
            case KeyCode.CursorDown: InvokeCommand(Command.Down); return;
        }

        int character = key.AsRune.Value;
        switch (previousKey, character)
        {
            case ('d', 'd'): DeleteLine(); return;
            case ('d', 'w'): DeleteWord(); return;
            case ('g', 'g'): GoToLine(0); return;
        }

        switch (character)
        {
            case 'h': InvokeCommand(Command.Left); break;
            case 'j': InvokeCommand(Command.Down); break;
            case 'k': InvokeCommand(Command.Up); break;
            case 'l': InvokeCommand(Command.Right); break;
            case 'i': BeginInsertion(); break;
            case 'a': Append(); break;
            case 'o': OpenLine(); break;
            case 'x': DeleteCharacter(); break;
            case 'e': MoveToWordEnd(); break;
            case 'b': MoveToWordStart(); break;
            case 'G': GoToLine(LastContentRow); break;
            case 'd' or 'g': pendingKey = character; break;
            case 'u': Undo(); break;
            case ':': CommandRequested?.Invoke(); break;
        }
    }

    private void BeginInsertion()
    {
        IsSelecting = false;
        Inserting = true;
        ModeChanged?.Invoke();
    }

    private void Append()
    {
        InsertionPoint = new Point(CurrentColumn + 1, CurrentRow);
        BeginInsertion();
    }

    private void OpenLine()
    {
        BeginInsertion();
        InsertionPoint = new Point(GetCurrentLine().Count, CurrentRow);
        InvokeCommand(Command.NewLine);
    }

    private void DeleteCharacter()
    {
        IsSelecting = false;
        if (CurrentColumn < GetCurrentLine().Count)
            DeleteCharRight();
    }

    private void DeleteLine()
    {
        int row = CurrentRow;
        int column = CurrentColumn;
        bool lastLine = row == Lines - 1;
        var start = lastLine && row > 0 ? new Point(GetLine(row - 1).Count, row - 1) : new Point(0, row);
        var end = lastLine ? new Point(GetLine(row).Count, row) : new Point(0, row + 1);
        DeleteRange(start, end);
        InsertionPoint = new Point(column, row);
    }
}
