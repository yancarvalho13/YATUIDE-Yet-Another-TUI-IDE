using System.Text;
using YATUIDE.Backend.Editing;

namespace YATUIDE.Components.Editor;

internal sealed partial class EditorView
{
    public void Open(string path)
    {
        if (loading is not null || IsSaving)
            return;

        buffer.ReadOnly = true;
        SetCommandVisible(false);
        Visible = true;
        loading = Task.Run(() => EditableFile.Read(path));
        ShowMessage("Carregando…");
        FocusBuffer();
    }

    private void UpdateFileOperations()
    {
        if (loading is { IsCompleted: true } read)
        {
            loading = null;
            FinishRead(read);
        }

        if (saving is { IsCompleted: true } write)
        {
            saving = null;
            FinishSave(write);
        }
    }

    private void FinishRead(Task<EditableFile> read)
    {
        try
        {
            EditableFile opened = read.GetAwaiter().GetResult();
            buffer.Text = opened.Text;
            if (buffer.Contents != opened.Text)
            {
                buffer.Text = contents;
                throw new InvalidDataException("O TextView altera este conteúdo ao carregá-lo.");
            }

            file = opened;
            contents = opened.Text;
            buffer.ResetMode();
            buffer.ReadOnly = false;
            highlighting.Refresh(contents, FilePath);
            ShowMessage("");
        }
        catch (Exception error) when (IsFileError(error))
        {
            buffer.ReadOnly = false;
            ShowMessage("");
            if (file is null)
                Close();

            OpenFailed?.Invoke(error.Message);
        }
    }

    private void Save(bool close)
    {
        if (file is not { } opened)
            return;

        closeAfterSave = close;
        buffer.ReadOnly = true;
        string snapshot = contents;
        saving = Task.Run(() => opened.Save(snapshot));
        ShowMessage("Salvando…");
    }

    private void FinishSave(Task<EditableFile> write)
    {
        buffer.ReadOnly = false;
        try
        {
            file = write.GetAwaiter().GetResult();
        }
        catch (Exception error) when (IsFileError(error))
        {
            ShowMessage($"Falha ao salvar. {error.Message}");
            return;
        }

        if (closeAfterSave && !HasChanges)
            Close();
        else
            ShowMessage("Arquivo salvo.");
    }

    private static bool IsFileError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or EncoderFallbackException
            or NotSupportedException;
}
