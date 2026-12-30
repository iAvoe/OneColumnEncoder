using OneColumnEncoder.Models.Analysis;
using System.IO;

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

    public override async void Execute(object? parameter)
    {
        if (!CanExecute(null)) return;

        try
        {
            string json = GetRawJson();
            string sourceName = Path.GetFileNameWithoutExtension(_analysis.SrcPath);
            if (string.IsNullOrWhiteSpace(sourceName))
                sourceName = "RawAnalysis";
            string editorPath = string.IsNullOrWhiteSpace(_appConfM.TextEditor.TextEditorPath)
                ? "notepad.exe"
                : _appConfM.TextEditor.TextEditorPath;

            await ExternalEditor.OpenAsync(
                json,
                ScriptKind.Json,
                editorPath,
                WaitForExternalEditor,
                PromptDeleteTempFile,
                $"{sourceName}_RawAnalysis");
        }
        catch (Exception ex)
        {
            new OpenErrModalCmd(
                _modalNavS,
                UILangProvider.SrcAnalysisWindowTitle,
                ex.Message).Execute(null);
        }
    }

    private Task WaitForExternalEditor()
    {
        new OpenInfoModalCmd(
            _modalNavS,
            UILangProvider.SrcAnalysisWindowTitle,
            UILangProvider.Current["Editor.WaitMessage"]).Execute(null);
        return Task.CompletedTask;
    }

    /// <summary>Asks on the UI thread whether to delete the temp JSON after the editor closes.</summary>
    private Task<bool> PromptDeleteTempFile(string tempFile)
    {
        OpenWarnModalCmd cmd = new(_modalNavS,
            UILangProvider.Current["RawAnalysis.DeleteTempTitle"],
            string.Format(UILangProvider.Current["RawAnalysis.DeleteTempMessage"], tempFile));
        cmd.Execute(null);
        return Task.FromResult(cmd.DialogResult == true);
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
}
