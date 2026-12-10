using YATUIDE.Backend.Porta;
using YATUIDE.Backend.XTerm;
using TerminalEmulator = XTerm.Terminal;

namespace YATUIDE.Components.Terminal;

internal sealed partial class TerminalView
{
    private readonly TerminalEmulator terminal;
    private readonly PtySession session;
    private string workingDirectory;

    public string Mode { get; }
    public bool Finished => session.Finished;
    public int ExitCode => session.ExitCode;

    private TerminalView(TerminalEmulator terminal, PtySession session, string mode, string directory)
    {
        this.terminal = terminal;
        this.session = session;
        Mode = mode;
        workingDirectory = directory;
        CanFocus = true;
        terminal.DataReceived += (_, args) => session.Send(args.Data);
    }

    public static TerminalView Start(string mode, string directory, int columns, int rows)
    {
        var terminal = TerminalEmulation.Create(columns, rows, PtySession.TerminalName);
        try
        {
            return new TerminalView(terminal, PtySession.Start(mode, directory, columns, rows), mode, directory);
        }
        catch
        {
            terminal.Dispose();
            throw;
        }
    }

    public string ReadWorkingDirectory()
    {
        string? directory = Finished ? null : session.ReadWorkingDirectory();
        if (!Directory.Exists(directory))
            directory = terminal.CurrentDirectory;

        if (directory is not null && Path.IsPathFullyQualified(directory) && Directory.Exists(directory))
            workingDirectory = directory;

        return workingDirectory;
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            base.Dispose(disposing);
        }
        finally
        {
            if (disposing)
            {
                try
                {
                    session.Dispose();
                }
                finally
                {
                    terminal.Dispose();
                }
            }
        }
    }
}
