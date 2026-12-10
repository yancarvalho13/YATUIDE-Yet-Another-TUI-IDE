using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;
using BuiltInScheme = Terminal.Gui.Drawing.Schemes;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Themes;

internal sealed class NextStepLike : ITheme
{
    private readonly bool limitedColors;
    public string Name => nameof(NextStepLike);
    public IReadOnlyDictionary<string, Scheme> Schemes { get; }

    public NextStepLike(bool limitedColors)
    {
        this.limitedColors = limitedColors;
        Schemes = new Dictionary<string, Scheme>
        {
            [nameof(BuiltInScheme.Base)] = CreateScheme(0),
            [nameof(BuiltInScheme.Accent)] = CreateScheme(20),
            [nameof(BuiltInScheme.Dialog)] = CreateScheme(24),
            [nameof(BuiltInScheme.Menu)] = CreateScheme(24),
            [nameof(BuiltInScheme.Error)] = CreateScheme(32)
        };
    }

    public GuiAttribute SyntaxText(GuiAttribute attribute, SyntaxStyle style)
    {
        var syntax = style switch
        {
            SyntaxStyle.Method => attribute with { Style = attribute.Style | TextStyle.Bold },
            SyntaxStyle.Comment => attribute with
            {
                Foreground = Gray(152),
                Style = attribute.Style | TextStyle.Italic
            },
            SyntaxStyle.String => attribute with { Foreground = Gray(192) },
            SyntaxStyle.Number => attribute with { Foreground = Gray(216) },
            _ => attribute
        };
        return syntax.Foreground == attribute.Foreground || syntax.Foreground.GetContrastRatio(attribute.Background) >= 4.5
            ? syntax
            : syntax with { Foreground = attribute.Foreground };
    }

    public GuiAttribute DiffLine(GuiAttribute attribute, char change, bool selected)
    {
        if (change is not ('+' or '-'))
            return attribute;

        Color background = (limitedColors, change) switch
        {
            (true, '+') => Color.Gray,
            (true, _) => Color.DarkGray,
            (false, '+') => Gray(56),
            _ => Gray(28)
        };
        return attribute with
        {
            Foreground = limitedColors ? Color.Black : Gray(216),
            Background = background,
            Style = selected ? attribute.Style | TextStyle.Underline : attribute.Style
        };
    }

    public GuiAttribute TerminalText(GuiAttribute attribute)
    {
        var foreground = ToGray(attribute.Foreground);
        var background = ToGray(attribute.Background);
        if (attribute.Foreground != attribute.Background &&
            (attribute.Foreground != foreground || attribute.Background != background))
            foreground = foreground.EnsureContrastAgainst(background, 3);

        return attribute with { Foreground = Gray(foreground.R), Background = Gray(background.R) };
    }

    private Scheme CreateScheme(int background)
    {
        GuiAttribute Attribute(int foreground, int fill, TextStyle style = TextStyle.None) =>
            new(Gray(foreground), Gray(fill), style);

        var normal = Attribute(200, background);
        var focus = limitedColors ? Attribute(0, 200) : Attribute(232, 64);
        var active = limitedColors ? Attribute(0, 240, TextStyle.Bold) : Attribute(240, 80, TextStyle.Bold);
        return new Scheme
        {
            Normal = normal,
            Focus = focus,
            Active = active,
            HotNormal = normal with { Style = TextStyle.Underline },
            HotFocus = focus with { Style = TextStyle.Underline },
            HotActive = active with { Style = TextStyle.Bold | TextStyle.Underline },
            Highlight = Attribute(232, limitedColors ? 128 : 48),
            Editable = Attribute(216, background),
            ReadOnly = Attribute(176, background),
            Disabled = Attribute(128, background)
        };
    }

    private Color Gray(int shade) => limitedColors
        ? shade switch
        {
            < 64 => Color.Black,
            < 160 => Color.DarkGray,
            < 224 => Color.Gray,
            _ => Color.White
        }
        : new Color(shade, shade, shade);

    private static Color ToGray(Color color)
    {
        int shade = (299 * color.R + 587 * color.G + 114 * color.B + 500) / 1_000;
        return new Color(shade, shade, shade);
    }
}
