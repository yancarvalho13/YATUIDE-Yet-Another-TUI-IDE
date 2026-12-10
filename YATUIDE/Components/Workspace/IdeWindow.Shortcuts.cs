using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using YATUIDE.Components.Commands;
using YATUIDE.Components.Themes;

namespace YATUIDE.Components.Workspace;

internal sealed partial class IdeWindow
{
    // Terminal.Gui maps the ANSI group separator (Ctrl+]) to Ctrl+5.
    private const KeyCode LegacyControlRightBracket = KeyCode.CtrlMask | (KeyCode)'5';
    private CommandPalette? palette;

    private void HandleShortcut(object? sender, Key key)
    {
        if (editorDialogOpen)
            return;

        if (key.KeyCode == KeyCode.F12)
        {
            key.Handled = true;
            palette?.RequestStop();
            RequestIdeClose();
            return;
        }

        bool paletteShortcut = key.KeyCode is (KeyCode.AltMask | KeyCode.Y) or (KeyCode.CtrlMask | KeyCode.Y);
        if (paletteShortcut || (palette is not null && key.KeyCode == KeyCode.Esc))
        {
            key.Handled = true;
            TogglePalette();
            return;
        }

        // Some terminals encode Ctrl+L as form feed, which can arrive as Ctrl+Clear.
        bool focusRight = key.NoShift.KeyCode is (KeyCode.CtrlMask | KeyCode.L)
            or (KeyCode.CtrlMask | (KeyCode)'l') or KeyCode.Clear or (KeyCode.CtrlMask | KeyCode.Clear);
        if (focusRight && (palette is not null || editor.Visible || !panel.HasFocus))
        {
            key.Handled = true;
            palette?.RequestStop();
            FocusRight();
            return;
        }

        if (palette is null && (TrySelectTerminal(key) || HandleWorkspaceKey(key.KeyCode)))
            key.Handled = true;
    }

    private bool HandleWorkspaceKey(KeyCode key)
    {
        if (preview.Visible && key == (KeyCode.CtrlMask | KeyCode.X))
        {
            ClosePreview();
            return true;
        }

        if (preview.Visible && IsPreviewToggle(key))
        {
            preview.ToggleMode();
            return true;
        }

        // The ANSI driver reports a legacy Ctrl+J (LF) as Ctrl+Enter.
        bool sidebarShortcut = key == (KeyCode.CtrlMask | KeyCode.J)
            || (key == (KeyCode.CtrlMask | KeyCode.Enter)
                && app.Driver?.KittyKeyboardCapabilities?.IsSupported != true);
        if (!sidebarShortcut)
            return false;

        FocusLeft();
        return true;
    }

    private bool IsPreviewToggle(KeyCode key) =>
        key is ((KeyCode)']' | KeyCode.CtrlMask) or (KeyCode)29
        || (key == LegacyControlRightBracket && app.Driver?.KittyKeyboardCapabilities?.IsSupported != true);

    private void TogglePalette()
    {
        if (palette is not null)
        {
            palette.RequestStop();
            return;
        }

        app.AddTimeout(TimeSpan.Zero, () =>
        {
            ShowPalette();
            return false;
        });
    }

    private void ShowPalette()
    {
        using var dialog = new CommandPalette(
            ("Show Explorer", () => ToggleSidebar(SidebarContent.Explorer)),
            ("Show Git Diff", () => ToggleSidebar(SidebarContent.GitDiff)),
            ("New Terminal", OpenNewTerminal),
            ("Theme", ShowThemes));
        RunPalette(dialog);
    }

    private void ShowThemes()
    {
        var options = themes.Available.Select(theme => (theme.Name, (Action)(() => SelectTheme(theme)))).ToArray();

        using var dialog = new CommandPalette(options) { Title = $"Temas (ativo: {themes.Active.Name})" };
        RunPalette(dialog);
    }

    private void SelectTheme(ITheme theme)
    {
        if (themes.Select(theme))
            SetNeedsDraw();
    }

    private void RunPalette(CommandPalette dialog)
    {
        palette = dialog;
        try
        {
            app.Run(dialog);
        }
        finally
        {
            palette = null;
        }

        dialog.Selection?.Invoke();
    }
}
