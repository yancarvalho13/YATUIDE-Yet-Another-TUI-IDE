using Terminal.Gui.Configuration;
using Terminal.Gui.Drawing;

namespace YATUIDE.Components.Themes;

internal sealed class ThemeSelection
{
    public IReadOnlyList<ITheme> Available { get; }
    public ITheme Active { get; private set; }

    public ThemeSelection(bool limitedColors)
    {
        var builtInSchemes = Enum.GetValues<Schemes>().ToDictionary(
            scheme => scheme.ToString(), scheme => new Scheme(SchemeManager.GetScheme(scheme)));
        var initial = new NextStepLike(limitedColors);
        Available = [initial, new TerminalGuiTheme(builtInSchemes)];
        Active = initial;
        Apply(initial);
    }

    public bool Select(ITheme theme)
    {
        if (theme == Active || !Available.Contains(theme))
            return false;

        Apply(theme);
        Active = theme;
        return true;
    }

    private static void Apply(ITheme theme)
    {
        foreach (var (name, scheme) in theme.Schemes)
            SchemeManager.AddScheme(name, scheme);
    }
}
