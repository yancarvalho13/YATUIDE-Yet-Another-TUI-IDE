using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Terminal;

internal sealed class TerminalTabs : Tabs
{
    private readonly ThemeSelection themes;
    public const int MaximumTabs = 9;

    public int Count => TabCollection.Count();
    public TerminalView ActiveTerminal => (TerminalView)(Value ?? TabCollection.First());
    public int ExitCode { get; private set; }

    public TerminalTabs(ThemeSelection themes)
    {
        this.themes = themes;
        Width = Dim.Fill();
        Height = Dim.Fill();
    }

    public void Open(string mode, string directory, int columns, int rows)
    {
        var terminal = TerminalView.Start(mode, directory, columns, rows, themes);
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

    public void UpdateTerminals(bool keepLast)
    {
        var active = ActiveTerminal;
        foreach (TerminalView terminal in TabCollection)
            terminal.UpdateTerminal(Visible && terminal == active);

        int previousCount = Count;
        var finished = TabCollection.Cast<TerminalView>().Where(terminal => terminal.Finished).ToArray();
        foreach (TerminalView terminal in finished)
        {
            if (keepLast && Count == 1)
                break;

            Close(terminal);
        }

        if (Count != previousCount)
            RenumberTabs();
    }

    private void Close(TerminalView terminal)
    {
        int index = IndexOf(terminal);
        bool selected = Value == terminal;
        bool restoreFocus = selected && HasFocus;
        if (Count == 1)
            ExitCode = terminal.ExitCode;

        Remove(terminal);
        terminal.Dispose();

        if (!selected || Count == 0)
            return;

        Value = TabCollection.ElementAt(Math.Min(index, Count - 1));
        if (restoreFocus)
            FocusActiveTerminal();
    }

    private void RenumberTabs()
    {
        int number = 1;
        foreach (TerminalView terminal in TabCollection)
            terminal.Title = $"{number++} {terminal.Mode}";
    }
}
