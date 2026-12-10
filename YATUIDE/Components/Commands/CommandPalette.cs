using System.Collections.ObjectModel;
using Terminal.Gui.App;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace YATUIDE.Components.Commands;

internal sealed class CommandPalette : Dialog
{
    private readonly TextField search = new() { Width = Dim.Fill() };
    private readonly ListView results = new() { Y = 1, Width = Dim.Fill(), Height = Dim.Fill() };
    private readonly IReadOnlyList<(string Name, Action Run)> commands;
    private (string Name, Action Run)[] matches = [];

    public Action? Selection { get; private set; }

    public CommandPalette(params (string Name, Action Run)[] commands)
    {
        this.commands = commands;
        Title = "Buscar comando";
        Width = Dim.Percent(60);
        Height = 8;

        Add(search, results);
        search.TextChanged += (_, _) => Filter();
        search.KeyDown += SearchKeyDown;
        results.Accepting += (_, args) =>
        {
            args.Handled = true;
            Choose();
        };
        Filter();
        search.SetFocus();
    }

    private void Filter()
    {
        string query = string.Concat(search.Text.Where(character => !char.IsWhiteSpace(character)));
        matches = commands
            .Select(command => (Command: command, Score: MatchScore(command.Name, query)))
            .Where(match => match.Score >= 0)
            .OrderBy(match => match.Score)
            .ThenBy(match => match.Command.Name, StringComparer.OrdinalIgnoreCase)
            .Select(match => match.Command)
            .ToArray();

        IEnumerable<string> labels = matches.Length == 0
            ? ["Nenhum comando encontrado"]
            : matches.Select(command => command.Name);
        results.SetSource(new ObservableCollection<string>(labels));
        results.SelectedItem = 0;
    }

    private void SearchKeyDown(object? sender, Key key)
    {
        if (key.KeyCode == KeyCode.Enter)
        {
            key.Handled = true;
            Choose();
            return;
        }

        int direction = key.KeyCode switch
        {
            KeyCode.CursorUp => -1,
            KeyCode.CursorDown => 1,
            _ => 0
        };
        if (direction == 0)
            return;

        key.Handled = true;
        if (matches.Length > 0)
            results.SelectedItem = Math.Clamp((results.SelectedItem ?? 0) + direction, 0, matches.Length - 1);
    }

    private void Choose()
    {
        if (results.SelectedItem is not int index || index >= matches.Length || index < 0)
            return;

        Selection = matches[index].Run;
        RequestStop();
    }

    private static int MatchScore(string name, string query)
    {
        int position = 0;
        int score = 0;
        foreach (char character in query)
        {
            int next = name.IndexOf(character.ToString(), position, StringComparison.OrdinalIgnoreCase);
            if (next < 0)
                return -1;

            score += next - position;
            position = next + 1;
        }

        return score;
    }
}
