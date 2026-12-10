using System.Text;
using System.Text.RegularExpressions;

namespace YATUIDE.Backend.Editing;

internal sealed partial record EditableFile(string Path, string Destination, string Text, Encoding Encoding,
    string NewLine, byte[] DiskBytes)
{
    private static readonly Encoding[] Encodings =
    [
        new UTF8Encoding(true, true),
        new UnicodeEncoding(false, true, true),
        new UnicodeEncoding(true, true, true)
    ];

    public static async Task<EditableFile> Read(string path)
    {
        string destination = ResolveDestination(path);
        byte[] bytes = await File.ReadAllBytesAsync(destination);
        Encoding encoding = Encodings.FirstOrDefault(candidate => bytes.AsSpan().StartsWith(candidate.Preamble))
            ?? new UTF8Encoding(false, true);
        string text;
        try
        {
            text = encoding.GetString(bytes.AsSpan(encoding.Preamble.Length));
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException("Arquivo binário ou codificação inválida. Use UTF-8 ou UTF-16 com BOM.", error);
        }

        if (text.Any(character => char.IsControl(character) && character is not ('\r' or '\n' or '\t')))
            throw new InvalidDataException("Arquivo binário ou com caracteres de controle incompatíveis com o editor.");

        string newLine = LineBreak().Match(text) is { Success: true } first ? first.Value : Environment.NewLine;
        string normalized = LineBreak().Replace(text, "\n");
        if (normalized.Replace("\n", newLine) != text)
            throw new InvalidDataException("O editor não preserva quebras de linha mistas neste arquivo.");

        return new(path, destination, normalized, encoding, newLine, bytes);
    }

    public async Task<EditableFile> Save(string text)
    {
        await CheckDisk();
        if (text == Text)
            return this;

        byte[] bytes = [.. Encoding.Preamble, .. Encoding.GetBytes(text.Replace("\n", NewLine))];
        string directory = System.IO.Path.GetDirectoryName(Destination)!;
        string temporary = System.IO.Path.Combine(directory, $".yatuide-{Guid.NewGuid():N}.tmp");
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Options = FileOptions.Asynchronous
        };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        bool created = false;
        try
        {
            await using (var stream = new FileStream(temporary, options))
            {
                created = true;
                await stream.WriteAsync(bytes);
            }

            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(temporary, File.GetUnixFileMode(Destination));

            await CheckDisk();
            File.Move(temporary, Destination, overwrite: true);
            created = false;
            return this with { Text = text, DiskBytes = bytes };
        }
        finally
        {
            if (created && File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private async Task CheckDisk()
    {
        byte[] bytes;
        try
        {
            if (ResolveDestination(Path) != Destination)
                throw new IOException("O destino do arquivo mudou no disco.");

            bytes = await File.ReadAllBytesAsync(Destination);
        }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new IOException("O arquivo foi removido do disco.", error);
        }

        if (!bytes.AsSpan().SequenceEqual(DiskBytes))
            throw new IOException("O arquivo foi alterado no disco.");
    }

    private static string ResolveDestination(string path)
    {
        var file = new FileInfo(path);
        return file.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? file.FullName;
    }

    [GeneratedRegex("\r\n|\r|\n")]
    private static partial Regex LineBreak();
}
