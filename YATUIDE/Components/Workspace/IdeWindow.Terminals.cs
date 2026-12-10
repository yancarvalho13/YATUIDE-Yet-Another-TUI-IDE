using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.Views;
using YATUIDE.Components.Terminal;

namespace YATUIDE.Components.Workspace;

internal sealed partial class IdeWindow
{
    public int ExitCode => panel.InitialExitCode;

    public void OpenInitialTerminal(string mode)
    {
        OpenTerminal(mode, Environment.CurrentDirectory);
        UpdateTerminalTitle(panel.ActiveTerminal);
    }

    private bool TrySelectTerminal(Key key)
    {
        int number = TerminalTabNumber(key);
        if (number < 1 || number > panel.Count)
            return false;

        if (!EditorBlocks("trocar de terminal"))
        {
            ClosePreview();
            panel.SelectTab(number);
        }
        return true;
    }

    private static int TerminalTabNumber(Key key)
    {
        if (!key.IsCtrl || key.IsAlt)
            return 0;

        KeyCode code = key.KeyCode & ~(KeyCode.CtrlMask | KeyCode.ShiftMask);
        KeyCode digit = key.BaseLayoutKeyCode is >= KeyCode.D1 and <= KeyCode.D9
            ? key.BaseLayoutKeyCode
            : code;
        if (key.IsShift && digit is >= KeyCode.D1 and <= KeyCode.D9)
            return (int)digit - '0';

        // Some terminals report the shifted symbol with Control and omit the Shift flag.
        return code switch
        {
            (KeyCode)'!' => 1,
            (KeyCode)'@' => 2,
            (KeyCode)'#' => 3,
            (KeyCode)'$' => 4,
            (KeyCode)'%' => 5,
            (KeyCode)'^' or (KeyCode)'¨' => 6,
            (KeyCode)'&' => 7,
            (KeyCode)'*' => 8,
            (KeyCode)'(' => 9,
            _ => 0
        };
    }

    private void OpenTerminal(string mode, string directory)
    {
        var size = panel.Count == 0 ? app.Screen.Size : panel.ActiveTerminal.Viewport.Size;
        int columns = panel.Count == 0 ? size.Width - 4 : size.Width;
        int rows = panel.Count == 0 ? size.Height - 3 - panel.TabDepth : size.Height;
        panel.Open(mode, directory, Math.Max(1, columns), Math.Max(1, rows));
    }

    private void OpenNewTerminal()
    {
        if (EditorBlocks("abrir outro terminal"))
            return;

        if (panel.Count >= TerminalTabs.MaximumTabs)
        {
            MessageBox.ErrorQuery(app, "New Terminal", "O limite de 9 terminais foi atingido.", "OK");
            return;
        }

        string directory = panel.ActiveTerminal.ReadWorkingDirectory();
        if (!Directory.Exists(directory))
            directory = Environment.CurrentDirectory;

        try
        {
            OpenTerminal("shell", directory);
        }
        catch (Exception error)
        {
            MessageBox.ErrorQuery(app, "New Terminal", error.Message, "OK");
            return;
        }

        ClosePreview();
        panel.FocusActiveTerminal();
    }

    private void UpdateTerminalTitle(TerminalView terminal)
    {
        string status = terminal.Finished ? " encerrado" : "";
        string title = $"YATUIDE — {terminal.Mode}{status} (Ctrl+Y comandos | F12 fecha)";
        if (Title != title)
            Title = title;
    }
}
