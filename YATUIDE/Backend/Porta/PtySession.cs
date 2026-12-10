using System.Text;
using System.Threading.Channels;
using Porta.Pty;

namespace YATUIDE.Backend.Porta;

internal sealed class PtySession : IDisposable
{
    public const string TerminalName = "xterm-256color";

    private readonly IPtyConnection connection;
    private readonly CancellationTokenSource stop = new();
    private readonly Channel<byte[]> output = Channel.CreateBounded<byte[]>(16);
    private readonly Channel<string> input = Channel.CreateUnbounded<string>();
    private readonly Task read;
    private readonly Task write;

    private PtySession(IPtyConnection connection)
    {
        this.connection = connection;
        read = Task.Run(ReadOutput);
        write = Task.Run(WriteInput);
    }

    public static PtySession Start(string mode, string directory, int columns, int rows)
    {
        string shell = OperatingSystem.IsWindows()
            ? Environment.GetEnvironmentVariable("COMSPEC") ?? Path.Combine(Environment.SystemDirectory, "cmd.exe")
            : Environment.GetEnvironmentVariable("SHELL") ?? "/bin/sh";

        bool useWindowsShell = OperatingSystem.IsWindows() && mode != "shell";
        var options = new PtyOptions
        {
            Name = mode,
            App = mode == "shell" || useWindowsShell ? shell : mode,
            CommandLine = useWindowsShell ? ["/d", "/c", mode] : [],
            Cwd = directory,
            Cols = columns,
            Rows = rows,
            Environment = new Dictionary<string, string>
            {
                ["TERM"] = TerminalName,
                ["COLORTERM"] = "truecolor"
            }
        };

        if (OperatingSystem.IsWindows() && mode == "shell" &&
            string.Equals(Path.GetFileName(shell), "cmd.exe", StringComparison.OrdinalIgnoreCase))
            options.Environment["PROMPT"] = @"$E]9;9;$P$E" + (Environment.GetEnvironmentVariable("PROMPT") ?? "$P$G");

        return new PtySession(PtyProvider.SpawnAsync(options, CancellationToken.None).GetAwaiter().GetResult());
    }

    public string? ReadWorkingDirectory() => ProcessDirectory.Read(connection.Pid);

    public bool TryRead(out byte[]? bytes) => output.Reader.TryRead(out bytes);

    public bool Finished
    {
        get
        {
            if (output.Reader.Completion.IsCompleted)
                output.Reader.Completion.GetAwaiter().GetResult();

            // ConPTY may keep the output stream open after the shell process exits.
            return connection.WaitForExit(0);
        }
    }

    public int ExitCode => connection.WaitForExit(0) ? connection.ExitCode : 0;

    public void Send(string data)
    {
        if (data.Length > 0)
            input.Writer.TryWrite(data);
    }

    public void Resize(int columns, int rows)
    {
        if (!connection.WaitForExit(0))
            connection.Resize(columns, rows);
    }

    private async Task ReadOutput()
    {
        var buffer = new byte[8192];
        try
        {
            await CopyOutput(buffer, stop.Token);
            output.Writer.TryComplete();
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            output.Writer.TryComplete();
        }
        catch (IOException) when (stop.IsCancellationRequested || connection.WaitForExit(150))
        {
            // Unix PTYs can signal end of stream with EIO.
            output.Writer.TryComplete();
        }
        catch (Exception error)
        {
            output.Writer.TryComplete(error);
        }
        finally
        {
            input.Writer.TryComplete();
        }
    }

    private async Task CopyOutput(byte[] buffer, CancellationToken cancellation)
    {
        int count;
        while ((count = await connection.ReaderStream.ReadAsync(buffer, cancellation)) > 0)
            await output.Writer.WriteAsync(buffer.AsSpan(0, count).ToArray(), cancellation);
    }

    private async Task WriteInput()
    {
        try
        {
            await foreach (string data in input.Reader.ReadAllAsync(stop.Token))
                await connection.WriterStream.WriteAsync(Encoding.UTF8.GetBytes(data), stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException)
        {
            if (!stop.IsCancellationRequested && !connection.WaitForExit(150))
                output.Writer.TryComplete(error);
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        connection.Dispose();
        Task.WhenAll(read, write).GetAwaiter().GetResult();
        stop.Dispose();
    }
}
