namespace OneColumnEncoder.Models.Lang;

/// <summary>
/// Localized strings for the shared frame server preview dialog (VapourSynth, AviSynth and FFmpeg).
/// Window titles stay hardcoded in English inside the frame server runners, see LangProviderBase guidelines.
/// </summary>
public class FrameServerPreviewerLangProvider(string languageCode) : LangProviderBase(languageCode, Data)
{
    private static readonly Dictionary<string, Dictionary<string, string>> Data = new()
    {
        ["en"] = new()
        {
            ["FrameServer.Ready"] = "Ready",
            ["FrameServer.ExtractingSource"] = "Extracting frame from source (original)...",
            ["FrameServer.ExtractingFiltered"] = "Extracting frame from source (filtered)...",
            ["FrameServer.FrameRendered"] = "Frame {0} rendered",
            ["FrameServer.Cancelled"] = "Cancelled",
            ["FrameServer.ScriptError"] = "Script error: {0}",
            ["FrameServer.PreviewUnavailable"] = "Preview unavailable: no source or frame server executable",
            ["FrameServer.PreviewFrameFileMissing"] = "Preview frame file missing",
            ["FrameServer.LogExitCode"] = "{0} exit code {1}",
            ["FrameServer.LogErrorPrefix"] = "Error: ",
            ["FrameServer.LogEmpty"] = "No log content",
            ["FrameServer.NoneText"] = "<none>",
            ["FrameServer.DebugSourceVideo"] = "Source video: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "Inspect",
            ["FrameServer.PreviousFrameButtonText"] = "Previous frame",
            ["FrameServer.NextFrameButtonText"] = "Next frame",
        },
        ["zh-cn"] = new()
        {
            ["FrameServer.Ready"] = "就绪",
            ["FrameServer.ExtractingSource"] = "正在从源（原始）提取帧...",
            ["FrameServer.ExtractingFiltered"] = "正在从源（滤镜后）提取帧...",
            ["FrameServer.FrameRendered"] = "已渲染第 {0} 帧",
            ["FrameServer.Cancelled"] = "已取消",
            ["FrameServer.ScriptError"] = "脚本错误：{0}",
            ["FrameServer.PreviewUnavailable"] = "预览不可用：缺少源文件或 frame server 可执行文件",
            ["FrameServer.PreviewFrameFileMissing"] = "预览帧文件缺失",
            ["FrameServer.LogExitCode"] = "{0} 退出码 {1}",
            ["FrameServer.LogErrorPrefix"] = "错误：",
            ["FrameServer.LogEmpty"] = "Log 输出为空",
            ["FrameServer.NoneText"] = "<无>",
            ["FrameServer.DebugSourceVideo"] = "源视频：{0}",
            ["FrameServer.DebugTotalFrames"] = "总帧数：{0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "最大帧数：{0}",
            ["FrameServer.InspectButtonText"] = "检查",
            ["FrameServer.PreviousFrameButtonText"] = "上一帧",
            ["FrameServer.NextFrameButtonText"] = "下一帧",
        },
        ["zh-tw"] = new()
        {
            ["FrameServer.Ready"] = "就緒",
            ["FrameServer.ExtractingSource"] = "正在從來源（原始）提取幀...",
            ["FrameServer.ExtractingFiltered"] = "正在從來源（濾鏡後）提取幀...",
            ["FrameServer.FrameRendered"] = "已渲染第 {0} 幀",
            ["FrameServer.Cancelled"] = "已取消",
            ["FrameServer.ScriptError"] = "腳本錯誤：{0}",
            ["FrameServer.PreviewUnavailable"] = "預覽不可用：缺少來源檔案或 frame server 可執行檔案",
            ["FrameServer.PreviewFrameFileMissing"] = "預覽幀檔案缺失",
            ["FrameServer.LogExitCode"] = "{0} 結束代碼 {1}",
            ["FrameServer.LogErrorPrefix"] = "錯誤：",
            ["FrameServer.LogEmpty"] = "Log 輸出為空",
            ["FrameServer.NoneText"] = "<無>",
            ["FrameServer.DebugSourceVideo"] = "來源影片：{0}",
            ["FrameServer.DebugTotalFrames"] = "總幀數：{0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "最大幀數：{0}",
            ["FrameServer.InspectButtonText"] = "檢查",
            ["FrameServer.PreviousFrameButtonText"] = "上一幀",
            ["FrameServer.NextFrameButtonText"] = "下一幀",
        },
    };

    static FrameServerPreviewerLangProvider()
    {
        Data["fr"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "Prêt",
            ["FrameServer.ExtractingSource"] = "Extraction de l'image de la source (originale)...",
            ["FrameServer.ExtractingFiltered"] = "Extraction de l'image de la source (filtrée)...",
            ["FrameServer.FrameRendered"] = "Image {0} rendue",
            ["FrameServer.Cancelled"] = "Annulé",
            ["FrameServer.ScriptError"] = "Erreur de script : {0}",
            ["FrameServer.PreviewUnavailable"] = "Aperçu indisponible : aucune source ni exécutable de serveur d'images",
            ["FrameServer.PreviewFrameFileMissing"] = "Fichier d'image d'aperçu manquant",
            ["FrameServer.LogExitCode"] = "code de sortie {0} : {1}",
            ["FrameServer.LogErrorPrefix"] = "Erreur : ",
            ["FrameServer.LogEmpty"] = "Aucune sortie de journal",
            ["FrameServer.NoneText"] = "<aucun>",
            ["FrameServer.DebugSourceVideo"] = "Vidéo source : {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames : {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds : {0}",
            ["FrameServer.InspectButtonText"] = "Inspecter",
            ["FrameServer.PreviousFrameButtonText"] = "Image précédente",
            ["FrameServer.NextFrameButtonText"] = "Image suivante",
        };
        Data["es"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "Listo",
            ["FrameServer.ExtractingSource"] = "Extrayendo fotograma de la fuente (original)...",
            ["FrameServer.ExtractingFiltered"] = "Extrayendo fotograma de la fuente (filtrada)...",
            ["FrameServer.FrameRendered"] = "Fotograma {0} renderizado",
            ["FrameServer.Cancelled"] = "Cancelado",
            ["FrameServer.ScriptError"] = "Error de script: {0}",
            ["FrameServer.PreviewUnavailable"] = "Vista previa no disponible: falta la fuente o el ejecutable del servidor de fotogramas",
            ["FrameServer.PreviewFrameFileMissing"] = "Falta el archivo de fotograma de vista previa",
            ["FrameServer.LogExitCode"] = "código de salida de {0}: {1}",
            ["FrameServer.LogErrorPrefix"] = "Error: ",
            ["FrameServer.LogEmpty"] = "Sin contenido de registro",
            ["FrameServer.NoneText"] = "<ninguno>",
            ["FrameServer.DebugSourceVideo"] = "Vídeo fuente: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "Inspeccionar",
            ["FrameServer.PreviousFrameButtonText"] = "Anterior",
            ["FrameServer.NextFrameButtonText"] = "Siguiente",
        };
        Data["ja"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "準備完了",
            ["FrameServer.ExtractingSource"] = "ソース（元）のフレームを抽出しています...",
            ["FrameServer.ExtractingFiltered"] = "ソース（フィルタ後）のフレームを抽出しています...",
            ["FrameServer.FrameRendered"] = "{0} フレームを描画しました",
            ["FrameServer.Cancelled"] = "キャンセルしました",
            ["FrameServer.ScriptError"] = "スクリプトエラー: {0}",
            ["FrameServer.PreviewUnavailable"] = "プレビュー不可：ソースまたはフレームサーバー実行ファイルがありません",
            ["FrameServer.PreviewFrameFileMissing"] = "プレビュー用フレームファイルがありません",
            ["FrameServer.LogExitCode"] = "{0} 終了コード {1}",
            ["FrameServer.LogErrorPrefix"] = "エラー: ",
            ["FrameServer.LogEmpty"] = "ログ出力なし",
            ["FrameServer.NoneText"] = "<なし>",
            ["FrameServer.DebugSourceVideo"] = "ソース動画：{0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "検査",
            ["FrameServer.PreviousFrameButtonText"] = "前のフレーム",
            ["FrameServer.NextFrameButtonText"] = "次のフレーム",
        };
        Data["ru"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "Готово",
            ["FrameServer.ExtractingSource"] = "Извлечение кадра из источника (оригинал)...",
            ["FrameServer.ExtractingFiltered"] = "Извлечение кадра из источника (с фильтром)...",
            ["FrameServer.FrameRendered"] = "Кадр {0} отрендерен",
            ["FrameServer.Cancelled"] = "Отменено",
            ["FrameServer.ScriptError"] = "Ошибка скрипта: {0}",
            ["FrameServer.PreviewUnavailable"] = "Предпросмотр недоступен: нет источника или исполняемого файла кадрового сервера",
            ["FrameServer.PreviewFrameFileMissing"] = "Файл кадра предпросмотра не найден",
            ["FrameServer.LogExitCode"] = "код выхода {0}: {1}",
            ["FrameServer.LogErrorPrefix"] = "Ошибка: ",
            ["FrameServer.LogEmpty"] = "Нет содержимого журнала",
            ["FrameServer.NoneText"] = "<нет>",
            ["FrameServer.DebugSourceVideo"] = "Исходное видео: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "Осмотреть",
            ["FrameServer.PreviousFrameButtonText"] = "Предыдущий кадр",
            ["FrameServer.NextFrameButtonText"] = "Следующий кадр",
        };
        Data["de"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "Bereit",
            ["FrameServer.ExtractingSource"] = "Bild aus der Quelle (Original) wird extrahiert...",
            ["FrameServer.ExtractingFiltered"] = "Bild aus der Quelle (gefiltert) wird extrahiert...",
            ["FrameServer.FrameRendered"] = "Frame {0} gerendert",
            ["FrameServer.Cancelled"] = "Abgebrochen",
            ["FrameServer.ScriptError"] = "Skriptfehler: {0}",
            ["FrameServer.PreviewUnavailable"] = "Vorschau nicht verfügbar: Quelle oder Frame-Server-Programm fehlt",
            ["FrameServer.PreviewFrameFileMissing"] = "Vorschau-Frame-Datei fehlt",
            ["FrameServer.LogExitCode"] = "{0}-Exitcode {1}",
            ["FrameServer.LogErrorPrefix"] = "Fehler: ",
            ["FrameServer.LogEmpty"] = "Kein Protokollinhalt",
            ["FrameServer.NoneText"] = "<keine>",
            ["FrameServer.DebugSourceVideo"] = "Quelldatei: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "Untersuchen",
            ["FrameServer.PreviousFrameButtonText"] = "Vorheriger Frame",
            ["FrameServer.NextFrameButtonText"] = "Nächster Frame",
        };
        Data["ko"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "준비됨",
            ["FrameServer.ExtractingSource"] = "소스(원본)에서 프레임을 추출하는 중...",
            ["FrameServer.ExtractingFiltered"] = "소스(필터됨)에서 프레임을 추출하는 중...",
            ["FrameServer.FrameRendered"] = "프레임 {0} 렌더링 완료",
            ["FrameServer.Cancelled"] = "취소됨",
            ["FrameServer.ScriptError"] = "스크립트 오류: {0}",
            ["FrameServer.PreviewUnavailable"] = "미리보기 사용 불가: 소스 또는 프레임 서버 실행 파일 없음",
            ["FrameServer.PreviewFrameFileMissing"] = "미리보기 프레임 파일이 없습니다",
            ["FrameServer.LogExitCode"] = "{0} 종료 코드 {1}",
            ["FrameServer.LogErrorPrefix"] = "오류: ",
            ["FrameServer.LogEmpty"] = "로그 출력 없음",
            ["FrameServer.NoneText"] = "<없음>",
            ["FrameServer.DebugSourceVideo"] = "원본 비디오: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "검사",
            ["FrameServer.PreviousFrameButtonText"] = "이전 프레임",
            ["FrameServer.NextFrameButtonText"] = "다음 프레임",
        };
        Data["pt-br"] = new(Data["en"])
        {
            ["FrameServer.Ready"] = "Pronto",
            ["FrameServer.ExtractingSource"] = "Extraindo quadro da fonte (original)...",
            ["FrameServer.ExtractingFiltered"] = "Extraindo quadro da fonte (filtrada)...",
            ["FrameServer.FrameRendered"] = "Quadro {0} renderizado",
            ["FrameServer.Cancelled"] = "Cancelado",
            ["FrameServer.ScriptError"] = "Erro de script: {0}",
            ["FrameServer.PreviewUnavailable"] = "Prévia indisponível: falta a fonte ou o executável do servidor de quadros",
            ["FrameServer.PreviewFrameFileMissing"] = "Arquivo de quadro da prévia ausente",
            ["FrameServer.LogExitCode"] = "código de saída do {0}: {1}",
            ["FrameServer.LogErrorPrefix"] = "Erro: ",
            ["FrameServer.LogEmpty"] = "Sem conteúdo de log",
            ["FrameServer.NoneText"] = "<nenhum>",
            ["FrameServer.DebugSourceVideo"] = "Vídeo de origem: {0}",
            ["FrameServer.DebugTotalFrames"] = "TotalFrames: {0}",
            ["FrameServer.DebugMaxPositionSeconds"] = "MaxPositionSeconds: {0}",
            ["FrameServer.InspectButtonText"] = "Inspecionar",
            ["FrameServer.PreviousFrameButtonText"] = "Quadro anterior",
            ["FrameServer.NextFrameButtonText"] = "Próximo quadro",
        };
    }

    public static FrameServerPreviewerLangProvider Current => new(UILangProvider.Current.LanguageCode);

    public string StatusReady => this["FrameServer.Ready"];
    public string StatusExtractingSource => this["FrameServer.ExtractingSource"];
    public string StatusExtractingFiltered => this["FrameServer.ExtractingFiltered"];
    public string StatusFrameRendered => this["FrameServer.FrameRendered"];
    public string StatusCancelled => this["FrameServer.Cancelled"];
    public string StatusScriptError => this["FrameServer.ScriptError"];
    public string StatusPreviewUnavailable => this["FrameServer.PreviewUnavailable"];
    public string PreviewFrameFileMissing => this["FrameServer.PreviewFrameFileMissing"];
    public string LogExitCode => this["FrameServer.LogExitCode"];
    public string LogErrorPrefix => this["FrameServer.LogErrorPrefix"];
    public string LogEmpty => this["FrameServer.LogEmpty"];
    public string NoneText => this["FrameServer.NoneText"];
    public string DebugSourceVideo => this["FrameServer.DebugSourceVideo"];
    public string DebugTotalFrames => this["FrameServer.DebugTotalFrames"];
    public string DebugMaxPositionSeconds => this["FrameServer.DebugMaxPositionSeconds"];
    public string InspectButtonText => this["FrameServer.InspectButtonText"];
    public string PreviousFrameButtonText => this["FrameServer.PreviousFrameButtonText"];
    public string NextFrameButtonText => this["FrameServer.NextFrameButtonText"];
}
