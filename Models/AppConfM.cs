using System.IO;

namespace OneColumnEncoder.Models;

/// <summary>
/// Application configuration persisted across launches.
/// </summary>
public class AppConfM : SaveLoadBase<AppConfM>
{
    protected override string FilePath =>
        Path.Combine(GetConfigDirectory(), "appconfig.json");
    public bool Reimport { get; set; } = true;
    public bool InitLang { get; set; } = false;
    /// <summary>
    /// Store .lwi index files produced by LwLibavVideoSource/LWLibavSource in
    /// the application's 1cenc/LSMASHCaches folder instead of beside each source.
    /// </summary>
    public bool CacheLwiToAppFolder { get; set; } = false;
    /// <summary>
    /// Pre-build the .lwi index with LSMASHSource_indexing.exe right after a video
    /// source import is accepted. Only effective while CacheLwiToAppFolder is on.
    /// </summary>
    public bool PrefetchLsmashIndex { get; set; } = false;
    public OverwriteSettings Overwrite { get; set; } = new OverwriteSettings();
    public Language Lang { get; set; } = new Language();
    public ThemeSettings Theme { get; set; } = new ThemeSettings();
    public FontSettings Font { get; set; } = new FontSettings();
    public LogSettings Logs { get; set; } = new LogSettings();
    public AudioMuxSettings AudioMux { get; set; } = new AudioMuxSettings();
    public AutoMuxSettings AutoMux { get; set; } = new AutoMuxSettings();
    public TextEditorSettings TextEditor { get; set; } = new TextEditorSettings();
    public EncodingSettings Encoding { get; set; } = new EncodingSettings();
    #region Setting items
    public class OverwriteSettings
    {
        public int CooldownMegabyteDivisor { get; set; } = 40;
        public int MinCooldownMs { get; set; } = 1250;
        public int MaxCooldownMs { get; set; } = 12500;
    }
    public class Language
    {
        public string LanguageCode { get; set; } = "en";
    }
    public class ThemeSettings
    {
        public string ThemeName { get; set; } = "Light";
    }
    public class FontSettings
    {
        /// <summary>
        /// Build the font pickers when the settings modal opens. That scans and
        /// measures every system/custom font, which is very slow. When disabled the
        /// pickers are skipped; they are built as soon as this option is turned on again.
        /// </summary>
        public bool LoadOnOpen { get; set; } = true;
        public string UiFontFamily { get; set; } = string.Empty;
        public string CodeFontFamily { get; set; } = string.Empty;
    }
    public class LogSettings
    {
        public bool SaveLogsDefaultChecked { get; set; } = true;
        public int MaxUpstreamLogFiles { get; set; } = 30;
        public int MaxDownstreamLogFiles { get; set; } = 30;
    }
    public class AudioMuxSettings
    {
        public string SingleMode { get; set; } = "Copy";
        public string QueueMode { get; set; } = "Copy";
        public string ConcatMode { get; set; } = "ReEncodeAAC320";
        public string RepartMode { get; set; } = "ReEncodeAAC320";
    }

    public class TextEditorSettings
    {
        public string TextEditorPath { get; set; } = "notepad.exe";
    }

    public class EncodingSettings
    {
        /// <summary>
        /// When enabled, source files are locked with a write-lock (read-shared) during encoding
        /// to prevent accidental deletion or modification. Only applies to local drives.
        /// </summary>
        public bool LockSourceFilesWhileEncoding { get; set; } = false;
    }

    /// <summary>
    /// Whether muxing after encoding is enabled automatically, per encoding route
    /// (Single / Queue / Concat / Repart) and per encoder (x264 / x265 / SVT-AV1).
    /// Defaults enable muxing everywhere.
    /// </summary>
    public class AutoMuxSettings
    {
        public bool SingleX264 { get; set; } = true;
        public bool SingleX265 { get; set; } = true;
        public bool SingleSvtAv1 { get; set; } = true;
        public bool QueueX264 { get; set; } = true;
        public bool QueueX265 { get; set; } = true;
        public bool QueueSvtAv1 { get; set; } = true;
        public bool ConcatX264 { get; set; } = true;
        public bool ConcatX265 { get; set; } = true;
        public bool ConcatSvtAv1 { get; set; } = true;
        public bool RepartX264 { get; set; } = true;
        public bool RepartX265 { get; set; } = true;
        public bool RepartSvtAv1 { get; set; } = true;
    }
    #endregion
}
