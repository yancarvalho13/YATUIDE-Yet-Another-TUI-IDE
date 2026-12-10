using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using TerminalEmulator = XTerm.Terminal;
using XTerm.Input;
using XTerm.Options;
using GuiKey = Terminal.Gui.Input.Key;

namespace YATUIDE.Components.Terminal;

internal static class TerminalKeys
{
    public static string? Encode(TerminalEmulator terminal, GuiKey key)
    {
        KeyCode code = key.KeyCode & ~(KeyCode.CtrlMask | KeyCode.AltMask | KeyCode.ShiftMask);
        string name = SpecialName(code) ?? key.NoCtrl.NoAlt.AsGrapheme;
        if (name.Length == 0)
            return null;

        var input = new KeyEvent
        {
            Key = name,
            Code = code is >= KeyCode.A and <= KeyCode.Z ? $"Key{code}" : string.Empty,
            CtrlKey = key.IsCtrl,
            AltKey = key.IsAlt,
            ShiftKey = key.IsShift
        };
        var eventType = key.EventType switch
        {
            KeyEventType.Release => KittyKeyboardEventType.Release,
            KeyEventType.Repeat => KittyKeyboardEventType.Repeat,
            _ => KittyKeyboardEventType.Press
        };
        return terminal.EncodeKey(input, eventType);
    }

    private static string? SpecialName(KeyCode code) => code switch
    {
        KeyCode.CursorUp => "ArrowUp",
        KeyCode.CursorDown => "ArrowDown",
        KeyCode.CursorLeft => "ArrowLeft",
        KeyCode.CursorRight => "ArrowRight",
        KeyCode.Esc => "Escape",
        KeyCode.Enter or KeyCode.Backspace or KeyCode.Tab or KeyCode.Delete or KeyCode.Insert
            or KeyCode.Home or KeyCode.End or KeyCode.PageUp or KeyCode.PageDown
            or (>= KeyCode.F1 and <= KeyCode.F12) => code.ToString(),
        _ => null
    };
}
