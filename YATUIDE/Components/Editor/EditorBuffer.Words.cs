using System.Drawing;
using System.Text;
using Terminal.Gui.Drawing;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorBuffer
{
    private enum WordKind { Space, Keyword, Punctuation }

    // TextView represents a final newline with an extra empty row.
    private int LastContentRow => Lines > 1 && GetLine(Lines - 1).Count == 0 ? Lines - 2 : Math.Max(0, Lines - 1);

    private void GoToLine(int row)
    {
        IsSelecting = false;
        SetNeedsDraw();
        var line = GetLine(row);
        int column = Skip(line, 0, WordKind.Space, 1);
        InsertionPoint = new Point(Math.Min(column, Math.Max(0, line.Count - 1)), row);
    }

    private void MoveToWordEnd()
    {
        IsSelecting = false;
        SetNeedsDraw();
        int lastRow = LastContentRow;
        for (int row = CurrentRow; row <= lastRow; row++)
        {
            var line = GetLine(row);
            int start = row == CurrentRow ? CurrentColumn + 1 : 0;
            int column = Skip(line, start, WordKind.Space, 1);
            if (column >= line.Count)
                continue;

            InsertionPoint = new Point(Skip(line, column, Kind(line[column]), 1) - 1, row);
            return;
        }
    }

    private void MoveToWordStart()
    {
        IsSelecting = false;
        SetNeedsDraw();
        for (int row = CurrentRow; row >= 0; row--)
        {
            var line = GetLine(row);
            int start = row == CurrentRow ? CurrentColumn - 1 : line.Count - 1;
            int column = Skip(line, start, WordKind.Space, -1);
            if (column >= 0)
            {
                InsertionPoint = new Point(Skip(line, column, Kind(line[column]), -1) + 1, row);
                return;
            }

            if (row < CurrentRow && line.Count == 0)
            {
                InsertionPoint = new Point(0, row);
                return;
            }
        }

        InsertionPoint = Point.Empty;
    }

    private void DeleteWord()
    {
        var line = GetCurrentLine();
        Point start = InsertionPoint;
        if (start.X < line.Count)
        {
            int afterWord = Skip(line, start.X, Kind(line[start.X]), 1);
            int afterSpaces = Skip(line, afterWord, WordKind.Space, 1);
            DeleteRange(start, new Point(afterSpaces, start.Y));
            int lastColumn = Math.Max(0, GetCurrentLine().Count - 1);
            InsertionPoint = new Point(Math.Min(start.X, lastColumn), start.Y);
            return;
        }

        if (start.Y < LastContentRow)
            DeleteRange(start, new Point(0, start.Y + 1));
    }

    private void DeleteRange(Point start, Point end)
    {
        IsSelecting = false;
        if (start == end)
            return;

        SelectionStartRow = start.Y;
        SelectionStartColumn = start.X;
        InsertionPoint = end;
        DeleteCharRight();
    }

    private static int Skip(List<Cell> line, int column, WordKind kind, int direction)
    {
        while (column >= 0 && column < line.Count && Kind(line[column]) == kind)
            column += direction;

        return column;
    }

    private static WordKind Kind(Cell cell)
    {
        Rune rune = Rune.GetRuneAt(cell.Grapheme, 0);
        if (Rune.IsWhiteSpace(rune))
            return WordKind.Space;

        return Rune.IsLetterOrDigit(rune) || rune.Value == '_' ? WordKind.Keyword : WordKind.Punctuation;
    }
}
