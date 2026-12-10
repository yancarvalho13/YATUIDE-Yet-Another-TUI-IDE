using TerminalEmulator = global::XTerm.Terminal;
using global::XTerm.Options;

namespace YATUIDE.Backend.XTerm;

internal static class TerminalEmulation
{
    public static TerminalEmulator Create(int columns, int rows, string terminalName) => new(new TerminalOptions
    {
        Cols = columns,
        Rows = rows,
        TermName = terminalName,
        Theme = new ThemeOptions { Foreground = "#C8C8C8", Background = "#000000" },
        KittyGraphicsEnabled = false,
        SixelEnabled = false,
        ITerm2ImagesEnabled = false,
        PointerShapesEnabled = false
    });
}
