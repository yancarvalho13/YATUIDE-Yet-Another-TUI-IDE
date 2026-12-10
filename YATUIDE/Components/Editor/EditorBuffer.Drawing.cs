using Terminal.Gui.Drawing;
using YATUIDE.Backend.Syntax;
using GuiAttribute = Terminal.Gui.Drawing.Attribute;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorBuffer
{
    public SyntaxStyle?[][] Highlighting { get; set; } = [];

    protected override bool OnGettingAttributeForRole(in VisualRole role, ref GuiAttribute attribute)
    {
        if (role is not (VisualRole.Editable or VisualRole.ReadOnly))
            return base.OnGettingAttributeForRole(role, ref attribute);

        attribute = themes.Active.EditorText(GetScheme(), role);
        return true;
    }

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

        SetAttribute(themes.Active.SyntaxText(GetAttributeForRole(role), style));
        return true;
    }
}
