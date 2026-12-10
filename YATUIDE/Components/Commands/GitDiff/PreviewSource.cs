using System.Collections.ObjectModel;
using Terminal.Gui.Drawing;
using Terminal.Gui.Text;
using Terminal.Gui.Views;
using YATUIDE.Backend.Git;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Commands.GitDiff;

internal sealed class PreviewSource(PreviewLine[] lines)
    : ListWrapper<string>(new ObservableCollection<string>(lines.Select(line => Display(line.Text)))), IListDataSource
{
    void IListDataSource.Render(ListView view, bool selected, int item, int col, int row, int width, int viewportX)
    {
        PreviewLine line = lines[item];
        GuiAttribute original = view.GetCurrentAttribute();
        if (line.Syntax is null)
        {
            if (!selected && DiffColor(line.Change) is Color foreground)
                view.SetAttribute(original with { Foreground = foreground });

            base.Render(view, selected, item, col, row, width, viewportX);
            view.SetAttribute(original);
            return;
        }

        var driver = view.App?.Driver;
        var defaults = driver?.DefaultAttribute;
        bool limitedColors = driver?.Force16Colors == true;
        // Color.None asks the terminal to use its default color and carries no usable RGB value.
        Color background = original.Background == Color.None
            ? defaults?.Background ?? Color.Black
            : original.Background;
        bool light = IsLight(background);
        Color? marker = Marker(line.Change, background);
        var attribute = original;
        if (marker is Color tint && !selected)
        {
            background = limitedColors ? NeutralTint(background) : Tint(background, tint);
            Color foreground = original.Foreground == Color.None
                ? defaults?.Foreground ?? Color.White
                : original.Foreground;
            foreground = limitedColors
                ? light ? Color.Black : Color.White
                : foreground.EnsureContrastAgainst(background);
            attribute = original with { Foreground = foreground, Background = background };
        }

        var style = new RowSyntax(line.Syntax, line.SyntaxOffset, limitedColors ? light : IsLight(background), limitedColors);
        view.Move(col, row);
        int offset = 0;
        int column = 0;
        int end = viewportX + width;
        foreach (string grapheme in GraphemeHelper.GetGraphemes(line.Text))
        {
            string display = Display(grapheme);
            int next = column + display.GetColumns();
            if (next > end)
                break;

            if (next > viewportX)
                DrawGrapheme(view, attribute, marker, style, offset, display, next, column, viewportX);

            offset += grapheme.Length;
            column = next;
        }

        view.SetAttribute(attribute);
        int padding = end - Math.Max(column, viewportX);
        if (padding > 0)
            view.AddStr(new string(' ', padding));

        view.SetAttribute(original);
    }

    private static void DrawGrapheme(ListView view, GuiAttribute attribute, Color? marker, RowSyntax style, int offset,
        string text, int next, int column, int viewportX)
    {
        Color? foreground = offset == 0 && marker.HasValue
            ? marker
            : style.At(offset);
        view.SetAttribute(attribute with { Foreground = foreground ?? attribute.Foreground });
        view.AddStr(column < viewportX ? new string(' ', next - viewportX) : text);
    }

    private static string Display(string value) => GitChangesView.DisplayLine(value.Replace("\t", "    "));

    private static Color? DiffColor(char change) => change switch
    {
        '+' => Color.BrightGreen,
        '-' => Color.BrightRed,
        _ => null
    };

    private static Color? Marker(char change, Color background) => (change, IsLight(background)) switch
    {
        ('+', true) => new Color(0, 100, 45),
        ('+', false) => Color.BrightGreen,
        ('-', true) => new Color(160, 20, 35),
        ('-', false) => new Color(255, 125, 125),
        _ => null
    };

    private static Color SyntaxColor(SyntaxStyle style, bool light, bool limitedColors) => (style, light, limitedColors) switch
    {
        (SyntaxStyle.Keyword, true, true) => Color.Blue,
        (SyntaxStyle.Keyword, false, true) => Color.BrightBlue,
        (SyntaxStyle.Keyword, true, false) => new Color(38, 56, 150),
        (SyntaxStyle.Keyword, false, false) => new Color(155, 193, 255),
        (SyntaxStyle.Comment, true, true) => Color.DarkGray,
        (SyntaxStyle.Comment, false, true) => Color.Gray,
        (SyntaxStyle.Comment, true, false) => new Color(75, 85, 90),
        (SyntaxStyle.Comment, false, false) => new Color(170, 180, 185),
        (SyntaxStyle.String, true, true) => Color.Green,
        (SyntaxStyle.String, false, true) => Color.BrightCyan,
        (SyntaxStyle.String, true, false) => new Color(0, 100, 88),
        (SyntaxStyle.String, false, false) => new Color(122, 223, 198),
        (SyntaxStyle.Number, true, true) => Color.Magenta,
        (SyntaxStyle.Number, false, true) => Color.BrightMagenta,
        (SyntaxStyle.Number, true, false) => new Color(120, 45, 145),
        _ => new Color(230, 175, 255)
    };

    private static bool IsLight(Color color) => 299 * color.R + 587 * color.G + 114 * color.B >= 140_000;

    private static Color NeutralTint(Color background) => IsLight(background) ? Color.Gray : Color.DarkGray;

    private static Color Tint(Color background, Color accent) =>
        new((7 * background.R + accent.R) / 8, (7 * background.G + accent.G) / 8,
            (7 * background.B + accent.B) / 8);

    private sealed class RowSyntax(IReadOnlyList<SyntaxSpan> spans, int offset, bool light, bool limitedColors)
    {
        private int index;

        public Color? At(int position)
        {
            position -= offset;
            while (index < spans.Count && spans[index].Start + spans[index].Length <= position)
                index++;

            return index < spans.Count && spans[index].Start <= position
                ? SyntaxColor(spans[index].Style, light, limitedColors)
                : null;
        }
    }
}
