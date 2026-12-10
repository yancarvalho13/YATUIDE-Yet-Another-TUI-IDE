using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;
using BuiltInScheme = Terminal.Gui.Drawing.Schemes;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Themes;

internal sealed class TerminalGuiTheme(IReadOnlyDictionary<string, Scheme> schemes) : ITheme
{
    public string Name => "Terminal.Gui";
    public IReadOnlyDictionary<string, Scheme> Schemes => schemes;

    public GuiAttribute SyntaxText(GuiAttribute attribute, SyntaxStyle style)
    {
        var role = style switch
        {
            SyntaxStyle.Keyword => VisualRole.CodeKeyword,
            SyntaxStyle.Comment => VisualRole.CodeComment,
            SyntaxStyle.String => VisualRole.CodeString,
            SyntaxStyle.Number => VisualRole.CodeNumber,
            SyntaxStyle.Method => VisualRole.CodeFunctionName,
            _ => VisualRole.Normal
        };

        var syntax = schemes[nameof(BuiltInScheme.Base)].GetAttributeForRole(role);
        var emphasis = style == SyntaxStyle.Method ? TextStyle.Bold : TextStyle.None;
        var foreground = syntax.Foreground.GetContrastRatio(attribute.Background) >= 4.5
            ? syntax.Foreground
            : attribute.Foreground;
        return attribute with
        {
            Foreground = foreground,
            Style = attribute.Style | syntax.Style | emphasis
        };
    }

    public GuiAttribute DiffLine(GuiAttribute attribute, char change, bool selected)
    {
        if (change is not ('+' or '-'))
            return attribute;

        return attribute with
        {
            Foreground = Color.White,
            Background = change == '+' ? Color.Green : Color.Red,
            Style = selected ? attribute.Style | TextStyle.Underline : attribute.Style
        };
    }
}
