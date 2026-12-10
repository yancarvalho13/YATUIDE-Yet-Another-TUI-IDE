using System.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace YATUIDE.Components.Editor;

internal sealed class EditorCursorPosition : Label
{
    public EditorCursorPosition()
    {
        X = Pos.AnchorEnd();
        Y = Pos.AnchorEnd(1);
        Width = Dim.Auto(DimAutoStyle.Text);
        Height = 1;
        Show(Point.Empty);
    }

    public void Show(Point point) => Text = $"Ln {point.Y + 1}, Col {point.X + 1}";
}
