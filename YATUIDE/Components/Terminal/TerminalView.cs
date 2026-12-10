using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using XTerm.Buffer;
using XTerm.Common;
using GuiCursorStyle = Terminal.Gui.Drivers.CursorStyle;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;
using GuiColor = Terminal.Gui.Drawing.Color;
using TextStyle = Terminal.Gui.Drawing.TextStyle;

namespace YATUIDE.Components.Terminal;

internal sealed partial class TerminalView : View
{
    public void UpdateTerminal(bool displayed)
    {
        ResizeTerminal();

        int chunks = 0;
        while (chunks < 16 && session.TryRead(out byte[]? bytes))
        {
            terminal.Write(bytes.AsSpan());
            chunks++;
        }

        if (displayed && chunks > 0)
            SetNeedsDraw();
    }

    private void ResizeTerminal()
    {
        int columns = Viewport.Width;
        int rows = Viewport.Height;
        if (columns <= 0 || rows <= 0 || (columns == terminal.Cols && rows == terminal.Rows))
            return;

        terminal.Resize(columns, rows);
        session.Resize(columns, rows);
        SetNeedsDraw();
    }

    protected override bool OnKeyDown(Key key)
    {
        if (key.IsShift && key.NoShift.KeyCode is KeyCode.PageUp or KeyCode.PageDown &&
            !terminal.IsAlternateBufferActive)
        {
            int page = Math.Max(1, Viewport.Height - 1);
            terminal.ScrollLines(key.NoShift.KeyCode == KeyCode.PageUp ? -page : page);
            SetNeedsDraw();
            return true;
        }

        string? input = TerminalKeys.Encode(terminal, key);
        if (string.IsNullOrEmpty(input))
            return false;

        terminal.ScrollToBottom();
        SetNeedsDraw();
        session.Send(input);
        return true;
    }

    protected override bool OnMouseEvent(Mouse mouse)
    {
        if (!mouse.Flags.HasFlag(MouseFlags.LeftButtonClicked))
            return false;

        return SetFocus();
    }

    protected override bool OnPaste(string text)
    {
        terminal.Paste(text);
        return true;
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        var buffer = terminal.Buffer;
        int rows = Math.Min(Viewport.Height, terminal.Rows);
        ColorSnapshot colors = terminal.Colors.Take();
        for (int row = 0; row < rows; row++)
            DrawRow(buffer.Lines[buffer.YDisp + row], row, colors);

        var position = new System.Drawing.Point(Math.Min(buffer.X, terminal.Cols - 1), buffer.Y + buffer.YBase - buffer.YDisp);
        Cursor = new Cursor
        {
            Position = terminal.CursorVisible && Viewport.Contains(position) ? ViewportToScreen(position) : null,
            Style = (terminal.Options.CursorStyle, terminal.Options.CursorBlink) switch
            {
                (XTerm.Common.CursorStyle.Bar, true) => GuiCursorStyle.BlinkingBar,
                (XTerm.Common.CursorStyle.Bar, false) => GuiCursorStyle.SteadyBar,
                (XTerm.Common.CursorStyle.Underline, true) => GuiCursorStyle.BlinkingUnderline,
                (XTerm.Common.CursorStyle.Underline, false) => GuiCursorStyle.SteadyUnderline,
                (_, true) => GuiCursorStyle.BlinkingBlock,
                _ => GuiCursorStyle.SteadyBlock
            }
        };
        return true;
    }

    private void DrawRow(BufferLine? line, int row, ColorSnapshot colors)
    {
        if (line is null)
            return;

        int columns = Math.Min(Viewport.Width, terminal.Cols);
        for (int column = 0; column < columns; column++)
            DrawCell(line[column], column, row, colors);
    }

    private void DrawCell(BufferCell cell, int column, int row, ColorSnapshot colors)
    {
        if (cell.Width == 0)
            return;

        var attributes = cell.Attributes;
        int foreground = colors.ResolveForeground(attributes, terminal.Options.DrawBoldTextInBrightColors);
        int background = colors.ResolveBackground(attributes) ?? colors.Background;
        if (attributes.IsInverse())
            (foreground, background) = (background, foreground);

        TextStyle style = TextStyle.None;
        if (attributes.IsBold()) style |= TextStyle.Bold;
        if (attributes.IsDim()) style |= TextStyle.Faint;
        if (attributes.IsItalic()) style |= TextStyle.Italic;
        if (attributes.IsUnderline()) style |= TextStyle.Underline;
        if (attributes.IsStrikethrough()) style |= TextStyle.Strikethrough;

        SetAttribute(themes.Active.TerminalText(new GuiAttribute(ToGuiColor(foreground), ToGuiColor(background), style)));
        string content = cell.Content;
        AddStr(column, row, attributes.IsInvisible() || string.IsNullOrEmpty(content) ? new string(' ', cell.Width) : content);
    }

    private static GuiColor ToGuiColor(int rgb) =>
        new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}
