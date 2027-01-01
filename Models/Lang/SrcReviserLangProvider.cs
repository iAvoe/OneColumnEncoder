namespace OneColumnEncoder.Models.Lang;

/// <summary>
/// Localized strings for source revision.
/// </summary>
public class SrcReviserLangProvider(string languageCode) : LangProviderBase(languageCode, Data)
{
    public const string WindowTitle = "1cenc Source Reviser";
    private static readonly Dictionary<string, Dictionary<string, string>> Data = new()
    {
        ["en"] = new()
        {
            ["SrcReviser.Description"] = "Set the actual post-filter resolution to overwrite into ffprobe analysis",
            ["SrcReviser.SettingsHeader"] = "New Resolution",
            ["SrcReviser.RotateLabel"] = "Rotated",
            ["SrcReviser.CropResolutionLabel"] = "Cropped",
            ["SrcReviser.DownScaledLabel"] = "Downscaled",
            ["SrcReviser.UpscaledLabel"] = "Upscaled",
            ["SrcReviser.FreeRotatedLabel"] = "Free-rotated",
            ["SrcReviser.Confirm"] = "Update ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "Resolution width and height must be even integers from 1 to 65535",
            ["SrcReviser.NoFfprobeJson"] = "No ffprobe JSON is available for the current source. Run source analysis first",
            ["SrcReviser.UpdateFailed"] = "Failed to update ffprobe JSON: {0}",
        },
        ["zh-cn"] = new()
        {
            ["SrcReviser.Description"] = "填写滤镜处理后的实际分辨率以覆盖 ffprobe JSON",
            ["SrcReviser.SettingsHeader"] = "新分辨率",
            ["SrcReviser.RotateLabel"] = "旋转后",
            ["SrcReviser.CropResolutionLabel"] = "裁切后",
            ["SrcReviser.DownScaledLabel"] = "缩小后",
            ["SrcReviser.UpscaledLabel"] = "放大后",
            ["SrcReviser.FreeRotatedLabel"] = "自由旋转后",
            ["SrcReviser.Confirm"] = "更新 ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "分辨率的宽度和高度必须是 1-65535 的偶数。",
            ["SrcReviser.NoFfprobeJson"] = "当前视频源没有可用的 ffprobe JSON。请先运行视频源分析。",
            ["SrcReviser.UpdateFailed"] = "更新 ffprobe JSON 失败：{0}",
        },
        ["zh-tw"] = new()
        {
            ["SrcReviser.Description"] = "填寫濾鏡處理後的實際解析度以覆蓋 ffprobe JSON",
            ["SrcReviser.SettingsHeader"] = "新解析度",
            ["SrcReviser.RotateLabel"] = "旋轉後",
            ["SrcReviser.CropResolutionLabel"] = "裁切後",
            ["SrcReviser.DownScaledLabel"] = "縮小後",
            ["SrcReviser.UpscaledLabel"] = "放大後",
            ["SrcReviser.FreeRotatedLabel"] = "自由旋轉後",
            ["SrcReviser.Confirm"] = "更新 ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "解析度的寬度和高度必須是 1-65535 的偶數。",
            ["SrcReviser.NoFfprobeJson"] = "當前影片源沒有可用的 ffprobe JSON。請先運行影片源分析。",
            ["SrcReviser.UpdateFailed"] = "更新 ffprobe JSON 失敗：{0}",
        },
    };

    static SrcReviserLangProvider()
    {
        Data["fr"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "Définissez la résolution réelle après filtrage à réécrire dans l'analyse ffprobe.",
            ["SrcReviser.SettingsHeader"] = "Nouvelle résolution",
            ["SrcReviser.RotateLabel"] = "Pivoté",
            ["SrcReviser.CropResolutionLabel"] = "Recadrée",
            ["SrcReviser.DownScaledLabel"] = "Réduite",
            ["SrcReviser.UpscaledLabel"] = "Agrandie",
            ["SrcReviser.FreeRotatedLabel"] = "Rotation libre",
            ["SrcReviser.Confirm"] = "Mettre à jour ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "La largeur et la hauteur de la résolution doivent être des nombres pairs de 1 à 65535",
            ["SrcReviser.NoFfprobeJson"] = "Aucun JSON ffprobe n'est disponible pour la source actuelle. Lancez d'abord l'analyse de la source",
            ["SrcReviser.UpdateFailed"] = "Échec de la mise à jour du JSON ffprobe : {0}",
        };
        Data["es"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "Defina la resolución real después del filtro para sobrescribir el análisis de ffprobe.",
            ["SrcReviser.SettingsHeader"] = "Nueva resolución",
            ["SrcReviser.RotateLabel"] = "Rotado",
            ["SrcReviser.CropResolutionLabel"] = "Recortada",
            ["SrcReviser.DownScaledLabel"] = "Reducida",
            ["SrcReviser.UpscaledLabel"] = "Ampliada",
            ["SrcReviser.FreeRotatedLabel"] = "Rotación libre",
            ["SrcReviser.Confirm"] = "Actualizar ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "El ancho y el alto de la resolución deben ser números pares de 1 a 65535",
            ["SrcReviser.NoFfprobeJson"] = "No hay JSON de ffprobe disponible para la fuente actual. Ejecute primero el análisis de fuente",
            ["SrcReviser.UpdateFailed"] = "Error al actualizar JSON de ffprobe: {0}",
        };
        Data["ja"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "フィルタ後の実際の解像度を設定し、ffprobe の解析結果を上書きします。",
            ["SrcReviser.SettingsHeader"] = "新しい解像度",
            ["SrcReviser.RotateLabel"] = "回転後",
            ["SrcReviser.CropResolutionLabel"] = "切り抜き後",
            ["SrcReviser.DownScaledLabel"] = "縮小後",
            ["SrcReviser.UpscaledLabel"] = "拡大後",
            ["SrcReviser.FreeRotatedLabel"] = "自由回転後",
            ["SrcReviser.Confirm"] = "ffprobe JSON 更新",
            ["SrcReviser.InvalidInput"] = "解像度の幅と高さは 1 から 65535 までの偶数である必要があります。",
            ["SrcReviser.NoFfprobeJson"] = "現在のソースに利用可能な ffprobe JSON がありません。先にソース解析を実行してください。",
            ["SrcReviser.UpdateFailed"] = "ffprobe JSON の更新に失敗しました：{0}",
        };
        Data["ru"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "Задайте фактическое разрешение после фильтра, чтобы перезаписать анализ ffprobe.",
            ["SrcReviser.SettingsHeader"] = "Новое разрешение",
            ["SrcReviser.RotateLabel"] = "Повернуто",
            ["SrcReviser.CropResolutionLabel"] = "Обрезано",
            ["SrcReviser.DownScaledLabel"] = "Уменьшено",
            ["SrcReviser.UpscaledLabel"] = "Увеличено",
            ["SrcReviser.FreeRotatedLabel"] = "Свободный поворот",
            ["SrcReviser.Confirm"] = "Обновить ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "Ширина и высота разрешения должны быть чётными числами от 1 до 65535",
            ["SrcReviser.NoFfprobeJson"] = "Для текущего источника нет доступного JSON ffprobe. Сначала запустите анализ источника",
            ["SrcReviser.UpdateFailed"] = "Не удалось обновить JSON ffprobe: {0}",
        };
        Data["de"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "Tatsächliche Auflösung nach Filtern eingeben, um ffprobe-Analyse zu überschreiben",
            ["SrcReviser.SettingsHeader"] = "Neue Auflösung",
            ["SrcReviser.RotateLabel"] = "Gedreht",
            ["SrcReviser.CropResolutionLabel"] = "Zugeschnitten",
            ["SrcReviser.DownScaledLabel"] = "Verkleinert",
            ["SrcReviser.UpscaledLabel"] = "Vergrößert",
            ["SrcReviser.FreeRotatedLabel"] = "Frei gedreht",
            ["SrcReviser.Confirm"] = "ffprobe-JSON aktualisieren",
            ["SrcReviser.InvalidInput"] = "Breite und Höhe der Auflösung müssen gerade Zahlen von 1 bis 65535 sein",
            ["SrcReviser.NoFfprobeJson"] = "Kein ffprobe-JSON für die aktuelle Quelle verfügbar. Zuerst Quellanalyse ausführen",
            ["SrcReviser.UpdateFailed"] = "ffprobe-JSON-Update fehlgeschlagen: {0}",
        };
        Data["ko"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "ffprobe 분석에 덮어쓸 필터 적용 후의 실제 해상도를 설정합니다",
            ["SrcReviser.SettingsHeader"] = "새 해상도",
            ["SrcReviser.RotateLabel"] = "회전됨",
            ["SrcReviser.CropResolutionLabel"] = "자른 해상도",
            ["SrcReviser.DownScaledLabel"] = "축소된 해상도",
            ["SrcReviser.UpscaledLabel"] = "확대된 해상도",
            ["SrcReviser.FreeRotatedLabel"] = "자유 회전된 해상도",
            ["SrcReviser.Confirm"] = "ffprobe JSON 업데이트",
            ["SrcReviser.InvalidInput"] = "해상도의 너비와 높이는 1~65535 사이의 짝수여야 합니다",
            ["SrcReviser.NoFfprobeJson"] = "현재 소스에 사용할 수 있는 ffprobe JSON 이 없습니다. 먼저 소스 분석을 실행하세요",
            ["SrcReviser.UpdateFailed"] = "ffprobe JSON 업데이트 실패: {0}",
        };
        Data["pt-br"] = new(Data["en"])
        {
            ["SrcReviser.Description"] = "Defina a resolução real após o filtro para sobrescrever na análise ffprobe",
            ["SrcReviser.SettingsHeader"] = "Nova resolução",
            ["SrcReviser.RotateLabel"] = "Girado",
            ["SrcReviser.CropResolutionLabel"] = "Cortada",
            ["SrcReviser.DownScaledLabel"] = "Reduzida",
            ["SrcReviser.UpscaledLabel"] = "Ampliada",
            ["SrcReviser.FreeRotatedLabel"] = "Rotação livre",
            ["SrcReviser.Confirm"] = "Atualizar ffprobe JSON",
            ["SrcReviser.InvalidInput"] = "A largura e altura da resolução devem ser números pares de 1 a 65535",
            ["SrcReviser.NoFfprobeJson"] = "Nenhum ffprobe JSON disponível para a fonte atual. Execute a análise da fonte primeiro",
            ["SrcReviser.UpdateFailed"] = "Falha ao atualizar ffprobe JSON: {0}",
        };
    }

    public const string UnknownResolution = "Unknown";
    public const string ResolutionFormat = "{0}x{1}";

    public static SrcReviserLangProvider Current => new(UILangProvider.Current.LanguageCode);
}
