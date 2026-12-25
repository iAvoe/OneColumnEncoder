using OneColumnEncoder.Models.Analysis;
using System.IO;
using System.Text.RegularExpressions;

namespace OneColumnEncoder.Commands.OpenClose;

public class OpenRawAnalysisCmd(
    VideoAnalysisM analysis,
    AppConfM appConfM,
    ModalNavS modalNavS) : BaseCmd
{
    private readonly VideoAnalysisM _analysis = analysis;
    private readonly AppConfM _appConfM = appConfM;
    private readonly ModalNavS _modalNavS = modalNavS;

    public override bool CanExecute(object? parameter) =>
        !string.IsNullOrWhiteSpace(GetRawJson());

    public override void Execute(object? parameter)
    {
        if (!CanExecute(null)) return;

        try
        {
            string json = GetRawJson();
            string sourceName = SanitizeFileName(
                Path.GetFileNameWithoutExtension(_analysis.SrcPath));
            if (string.IsNullOrWhiteSpace(sourceName))
                sourceName = "RawAnalysis";
            string tempFile = Path.Combine(Path.GetTempPath(), $"{sourceName}_RawAnalysis.json");
            File.WriteAllText(tempFile, json);

            string editorPath = string.IsNullOrWhiteSpace(_appConfM.TextEditor.TextEditorPath)
                ? "notepad.exe"
                : _appConfM.TextEditor.TextEditorPath;
            Process? editor = Process.Start(new ProcessStartInfo
            {
                FileName = editorPath,
                Arguments = $"\"{tempFile}\"",
                UseShellExecute = true
            });
            if (editor is { Id: > 0 })
                PromptDeleteTempFile(editor.Id, tempFile);
        }
        catch (Exception ex)
        {
            new OpenErrModalCmd(
                _modalNavS,
                UILangProvider.SrcAnalysisWindowTitle,
                ex.Message).Execute(null);
        }
    }

    /// <summary>
    /// Waits for the editor to release the temp file on a background thread, then asks
    /// on the UI thread whether to delete it. Confirm deletes, Cancel keeps it in %TEMP%.
    /// </summary>
    private void PromptDeleteTempFile(int editorPid, string tempFile)
    {
        Task.Run(() =>
        {
            try
            {
                using Process editor = Process.GetProcessById(editorPid);
                editor.WaitForExit();
            }
            catch (ArgumentException)
            {
                // The editor had already exited before tracking started.
            }
            catch
            {
                return;
            }

            Application.Current.Dispatcher.BeginInvoke(() =>
            {
                OpenWarnModalCmd cmd = new(_modalNavS,
                    UILangProvider.Current["RawAnalysis.DeleteTempTitle"],
                    string.Format(UILangProvider.Current["RawAnalysis.DeleteTempMessage"], tempFile));
                cmd.Execute(null);
                if (cmd.DialogResult == true)
                {
                    try { File.Delete(tempFile); }
                    catch { }
                }
            });
        });
    }

    private string GetRawJson() =>
        _analysis.Route is SrcRouteKind.Queue or SrcRouteKind.Concat or SrcRouteKind.Repart
            && !string.IsNullOrWhiteSpace(_analysis.BatchRawJson)
            ? FormatBatchRawJson(_analysis.BatchRawJson)
            : _analysis.RawJson;

    private static string FormatBatchRawJson(string batchRawJson)
    {
        try
        {
            RawAnalysisBatchM data =
                JsonSerializer.Deserialize<RawAnalysisBatchM>(batchRawJson)
                ?? throw new InvalidOperationException("Failed to parse BatchRawJson.");
            return JsonSerializer.Serialize(data, FFProbeJsonFormatting.Options);
        }
        catch { return batchRawJson; }
    }

    private static string SanitizeFileName(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? string.Empty
            : Regex.Replace(name, $"[{Regex.Escape(new string(Path.GetInvalidFileNameChars()))}]", "_");
}