namespace OneColumnEncoder.Models.Lang;

/// <summary>
/// Localized strings for video source queues.
/// </summary>
public class SrcQueueLangProvider : LangProviderBase
{
    private static readonly Dictionary<string, Dictionary<string, string>> Data = new()
    {
        ["en"] = new()
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "No video files were selected. Please choose at least one video source.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Selected files must be in the same folder.",
        },
        ["zh-cn"] = new()
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "未选择视频文件。请选择至少一个视频源。",
            ["SourceQueue.MixedFolderErrorMessage"] = "所选文件必须位于同一文件夹。",
        },
        ["zh-tw"] = new()
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "未選擇視訊檔。請至少選擇一個視訊來源。",
            ["SourceQueue.MixedFolderErrorMessage"] = "所選檔案必須位於同一資料夾。",
        }
    };

    static SrcQueueLangProvider()
    {
        Data["fr"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "Aucun fichier vidéo n'a été sélectionné. Veuillez choisir au moins une source vidéo.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Les fichiers sélectionnés doivent être dans le même dossier.",
        };
        Data["es"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "No se seleccionaron archivos de vídeo. Elige al menos una fuente de vídeo.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Los archivos seleccionados deben estar en la misma carpeta.",
        };
        Data["ja"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "動画ファイルが選択されていません。少なくとも 1 つの動画ソースを選択してください。",
            ["SourceQueue.MixedFolderErrorMessage"] = "選択したファイルは同じフォルダ内にある必要があります。",
        };
        Data["ru"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "Видеофайлы не выбраны. Выберите хотя бы один источник видео.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Выбранные файлы должны находиться в одной папке.",
        };
        Data["de"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "Keine Videodateien ausgewählt. Bitte mindestens eine Videoquelle wählen.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Die ausgewählten Dateien müssen im selben Ordner liegen.",
        };
        Data["ko"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "동영상 파일이 선택되지 않았습니다. 동영상 소스를 하나 이상 선택하세요.",
            ["SourceQueue.MixedFolderErrorMessage"] = "선택한 파일은 같은 폴더에 있어야 합니다.",
        };
        Data["pt-br"] = new(Data["en"])
        {
            ["SourceQueue.EmptyFolderWarnMessage"] = "Nenhum arquivo de vídeo foi selecionado. Escolha pelo menos uma fonte de vídeo.",
            ["SourceQueue.MixedFolderErrorMessage"] = "Os arquivos selecionados devem estar na mesma pasta.",
        };
    }

    public string ToolSourceSrcQueueWithCount { get; }
    public string ToolSourceSrcQueue { get; }
    public string SourceQueueSequence { get; }
    public string ToolFieldPath { get; }
    public string SourceQueueSelectFolderTitle { get; }
    public string SourceQueueAnalysisCompleted { get; }
    public string SourceQueueAnalysisCompletedNoExcluded { get; }
    public string SourceQueueCopyQueueJsonPath { get; }
    public string SourceQueueCopyExcludedJsonPath { get; }
    public string SourceQueueOpenQueueJson { get; }
    public string SourceQueueOpenExcludedJson { get; }

    public SrcQueueLangProvider(string languageCode) : base(languageCode, Data)
    {
        ToolSourceSrcQueueWithCount = this["SrcQueueWithCount"];
        ToolSourceSrcQueue = this["SrcQueue"];
        SourceQueueSequence = this["SourceQueue.Sequence"];
        ToolFieldPath = this["ToolField.Path"];
        SourceQueueSelectFolderTitle = this["SourceQueue.SelectFolderTitle"];
        SourceQueueAnalysisCompleted = this["SourceQueue.Analyzed"];
        SourceQueueAnalysisCompletedNoExcluded = this["SourceQueue.AnalyzedNoEx"];
        SourceQueueCopyQueueJsonPath = this["SourceQueue.CopyQueueJsonPath"];
        SourceQueueCopyExcludedJsonPath = this["SourceQueue.CopyExcludedJsonPath"];
        SourceQueueOpenQueueJson = this["SourceQueue.OpenQueueJson"];
        SourceQueueOpenExcludedJson = this["SourceQueue.OpenExcludedJson"];
    }
}
