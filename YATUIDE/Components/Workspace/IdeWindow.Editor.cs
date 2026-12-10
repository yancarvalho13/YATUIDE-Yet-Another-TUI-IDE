using Terminal.Gui.Views;

namespace YATUIDE.Components.Workspace;

internal sealed partial class IdeWindow
{
    private bool editorDialogOpen;

    private void OpenEditor(string path)
    {
        var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(editor.FilePath, path, pathComparison))
        {
            editor.FocusBuffer();
            return;
        }

        if (EditorBlocks("abrir outro arquivo"))
            return;

        if (preview.Visible)
            preview.CloseFile();

        panel.Visible = false;
        editor.Open(path);
    }

    private bool EditorBlocks(string action)
    {
        if (!editor.Visible)
            return false;

        editor.FocusBuffer();
        editor.ShowMessage($"Feche o editor antes de {action}.");
        return true;
    }

    private void ShowOpenError(string message) => RunEditorDialog(() =>
        MessageBox.ErrorQuery(app, "Abrir arquivo", message, "OK"));

    private void RequestIdeClose()
    {
        if (editor.IsSaving)
        {
            editor.ShowMessage("Aguarde a gravação antes de fechar a IDE.");
            return;
        }

        if (!editor.HasChanges)
        {
            app.RequestStop(this);
            return;
        }

        RunEditorDialog(() =>
        {
            int? choice = MessageBox.Query(app, "Fechar a IDE",
                "Há alterações pendentes. Descartar as alterações e fechar a IDE?",
                "Descartar e fechar", "Cancelar");
            if (choice == 0)
                app.RequestStop(this);
        });
    }

    private void RunEditorDialog(Action show)
    {
        editorDialogOpen = true;
        app.AddTimeout(TimeSpan.Zero, () =>
        {
            try
            {
                show();
            }
            finally
            {
                editorDialogOpen = false;
            }

            return false;
        });
    }
}
