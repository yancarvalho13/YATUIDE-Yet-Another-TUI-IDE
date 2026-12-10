using Terminal.Gui.App;
using YATUIDE.Components.Themes;
using YATUIDE.Components.Workspace;

string mode = args.Length == 0 ? "shell" : args[0];
if (args.Length > 1 || mode is not ("codex" or "claude" or "shell"))
{
    Console.Error.WriteLine("Uso: YATUIDE [codex|claude|shell]");
    return 2;
}

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Abra o YATUIDE em um terminal interativo.");
    return 1;
}

try
{
    using IApplication app = Application.Create();
    app.Init();

    var themes = new ThemeSelection(app.Driver?.Force16Colors == true);
    using var window = new IdeWindow(app, themes);
    window.OpenInitialTerminal(mode);
    object? timer = app.AddTimeout(TimeSpan.FromMilliseconds(16), window.Update);

    try
    {
        app.Run(window);
    }
    finally
    {
        if (timer is not null)
            app.RemoveTimeout(timer);
    }

    return window.ExitCode;
}
catch (Exception error)
{
    Console.Error.WriteLine($"YATUIDE: {error.Message}");
    return 1;
}
