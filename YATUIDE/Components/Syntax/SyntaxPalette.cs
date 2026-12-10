using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;

namespace YATUIDE.Components.Syntax;

internal static class SyntaxPalette
{
    public static Color Foreground(SyntaxStyle style, bool light, bool limitedColors) => (style, light, limitedColors) switch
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

    public static bool IsLight(Color color) => 299 * color.R + 587 * color.G + 114 * color.B >= 140_000;
}
