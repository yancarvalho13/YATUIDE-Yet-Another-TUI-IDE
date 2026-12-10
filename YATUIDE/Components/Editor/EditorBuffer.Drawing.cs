using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;
using YATUIDE.Components.Syntax;
using GuiColor = Terminal.Gui.Drawing.Color;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorBuffer
{
    public SyntaxStyle?[][] Highlighting { get; set; } = [];

    protected override void OnDrawNormalColor(List<Cell> line, int column, int row)
    {
        if (!DrawHighlight(column, row, VisualRole.Editable))
            base.OnDrawNormalColor(line, column, row);
    }

    protected override void OnDrawReadOnlyColor(List<Cell> line, int column, int row)
    {
        if (!DrawHighlight(column, row, VisualRole.ReadOnly))
            base.OnDrawReadOnlyColor(line, column, row);
    }

    private bool DrawHighlight(int column, int row, VisualRole role)
    {
        if (row >= Highlighting.Length || column >= Highlighting[row].Length ||
            Highlighting[row][column] is not SyntaxStyle style)
            return false;

        var attribute = GetAttributeForRole(role);
        var driver = App?.Driver;
        var background = attribute.Background == GuiColor.None
            ? driver?.DefaultAttribute?.Background ?? GuiColor.Black
            : attribute.Background;
        SetAttribute(attribute with
        {
            Foreground = SyntaxPalette.Foreground(style, SyntaxPalette.IsLight(background), driver?.Force16Colors == true)
        });
        return true;
    }
}
