using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Themes;

internal interface ITheme
{
    string Name { get; }
    IReadOnlyDictionary<string, Scheme> Schemes { get; }

    GuiAttribute EditorText(Scheme scheme, VisualRole role) =>
        scheme.GetAttributeForRole(role) with { Background = scheme.Normal.Background };

    GuiAttribute SyntaxText(GuiAttribute attribute, SyntaxStyle style);

    GuiAttribute DiffLine(GuiAttribute attribute, char change, bool selected);

    GuiAttribute DiffMarker(GuiAttribute attribute, char change) => attribute with
    {
        Style = attribute.Style | (change switch
        {
            '+' => TextStyle.Bold,
            '-' => TextStyle.Underline,
            _ => TextStyle.None
        })
    };

    GuiAttribute TerminalText(GuiAttribute attribute) => attribute;
}
