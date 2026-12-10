using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace YATUIDE.Components.Terminal;

internal sealed class TerminalTabs : Tabs
{
    public const int MaximumTabs = 9;

    public int Count => TabCollection.Count();
    public TerminalView ActiveTerminal => (TerminalView)(Value ?? TabCollection.First());
    public int InitialExitCode => ((TerminalView)TabCollection.First()).ExitCode;

    public TerminalTabs()
    {
        Width = Dim.Fill();
        Height = Dim.Fill();
    }

    public void Open(string mode, string directory, int columns, int rows)
    {
        var terminal = TerminalView.Start(mode, directory, columns, rows);
        terminal.Title = $"{Count + 1} {mode}";
        Add(terminal);
        Value = terminal;
    }

    public void SelectTab(int number)
    {
        Value = TabCollection.ElementAt(number - 1);
        FocusActiveTerminal();
    }

    public void FocusActiveTerminal()
    {
        var terminal = ActiveTerminal;
        // Tabs can retain the child's focus while the container itself is unfocused.
        SetFocus();
        terminal.SetFocus();
    }

    public void UpdateTerminals()
    {
        var active = ActiveTerminal;
        foreach (TerminalView terminal in TabCollection)
            terminal.UpdateTerminal(Visible && terminal == active);
    }
}
