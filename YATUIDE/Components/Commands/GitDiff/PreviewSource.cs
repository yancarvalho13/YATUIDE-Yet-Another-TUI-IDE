using System.Collections.ObjectModel;
using Terminal.Gui.Drawing;
using Terminal.Gui.Text;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using YATUIDE.Components.Themes;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Commands.GitDiff;

internal sealed class PreviewSource(PreviewLine[] lines, ThemeSelection themes)
    : ListWrapper<string>(new ObservableCollection<string>(lines.Select(line => Display(line.Text)))), IListDataSource
{
    void IListDataSource.Render(ListView view, bool selected, int item, int col, int row, int width, int viewportX)
    {
        PreviewLine line = lines[item];
        GuiAttribute original = view.GetCurrentAttribute();
        ITheme theme = themes.Active;
        GuiAttribute attribute = theme.DiffLine(original, line.Change, selected);
        DrawLine(view, line, attribute, col, row, width, viewportX);
        view.SetAttribute(original);
    }

    private void DrawLine(ListView view, PreviewLine line, GuiAttribute attribute,
        int col, int row, int width, int viewportX)
    {
        var spans = line.Syntax ?? [];
        ITheme theme = themes.Active;
        view.Move(col, row);
        int offset = -line.SyntaxOffset;
        int spanIndex = 0;
        int column = 0;
        int end = viewportX + width;
        foreach (string grapheme in GraphemeHelper.GetGraphemes(line.Text))
        {
            string display = Display(grapheme);
            int next = column + display.GetColumns();
            if (next > end)
                break;

            if (next > viewportX)
            {
                while (spanIndex < spans.Count && spans[spanIndex].End <= offset)
                    spanIndex++;

                var highlighted = spanIndex < spans.Count && spans[spanIndex].Start <= offset
                    ? theme.SyntaxText(attribute, spans[spanIndex].Style)
                    : attribute;
                if (offset == -line.SyntaxOffset)
                    highlighted = theme.DiffMarker(highlighted, line.Change);

                view.SetAttribute(highlighted);
                view.AddStr(column < viewportX ? new string(' ', next - viewportX) : display);
            }

            offset += grapheme.Length;
            column = next;
        }

        view.SetAttribute(attribute);
        int padding = end - Math.Max(column, viewportX);
        if (padding > 0)
            view.AddStr(new string(' ', padding));
    }

    private static string Display(string value) => GitChangesView.DisplayLine(value.Replace("\t", "    "));
}
