namespace OneColumnEncoder.Models.Lang;

/// <summary>
/// Localized strings for the main UI.
/// </summary>
public class UILangProvider : LangProviderBase
{
    public static UILangProvider Current { get; private set; } = null!;
    public static event Action? CurrentChanged;
    public const string SrcAnalysisWindowTitle = "1cenc Source Analysis";
    public const string ScriptGenWindowTitle = "1cenc Script Generation";
    public const string MainWindowTitle = "1cenc";
    public const string NoFFmpeg = "!ffmpeg";
    public const string NoFFprobe = "!ffprobe";
    public const string ToolImportStringFormat = "{0}\n{1}\n"; // Need to delete last \n
    private static readonly Dictionary<string, Dictionary<string, string>> Data = new()
    {
        ["en"] = new()
        {
            // Cards section headers
            ["Cards.ToolsImport"] = "Import or Replace Tools",
            ["Cards.SourceValidation"] = "Source Video Validation",
            ["Cards.QueueSourceFilter"] = "Queue Source Filter",
            ["Cards.QueueSourceFilterSubtitle"] = "Ensures queue consistency",
            ["Cards.ConcatSourceFilter"] = "Concat Source Filter",
            ["Cards.ConcatSourceFilterSubtitle"] = "Ensures concat consistency",
            ["Cards.SrcIncompatOrCorrupted"] = "Incompatibility / Corrupted (red)",
            ["Cards.SrcQualityIssues"] = "Quality Issues (yellow-orange)",
            ["Cards.EncPrerequisites"] = "Encoding Prerequisites",
            ["Cards.EncHardware"] = "Hardware",
            ["Cards.EncSoftware"] = "Software",
            ["Cards.BestPractices"] = "Best Practices",
            ["Cards.BestHardware"] = "Hardware (self check)",
            ["Cards.BestSoftware"] = "Software (self check)",
            ["Cards.BestPracticesSubtitle"] = "Advisory — not blocking",

            // Main buttons
            ["Buttons.UsageAndCompliance"] = "Usage & Compliance",
            ["Buttons.Settings"] = "Settings",
            ["Buttons.OneClickScriptGen"] = "Generate AVS/VS Script",
            ["Buttons.FilterScribe"] = "Open Filter Scribe",
            ["Buttons.ShowRawJSON"] = "Show Raw JSON",
            ["Buttons.AnalyzeSrcVideo"] = "Run Source Analysis",
            ["Buttons.Fork"] = "Fork",
            ["Buttons.RunSample"] = "Clip Sampling",
            ["Buttons.QueueEditor"] = "Open Queue Editor",
            ["Buttons.RepartEditor"] = "Open Repart Editor",
            ["Buttons.StartEncode"] = "Start Encode",
            ["Errors.ForkSnapshotLoadTitle"] = "Fork State Error",
            ["Errors.ForkSnapshotLoadMessage"] = "The forked instance could not restore its state and will close.\n\nDetails: {0}",
            ["RawAnalysis.DeleteTempTitle"] = "Delete Temp File",
            ["RawAnalysis.DeleteTempMessage"] = "The analysis JSON was saved to:\n{0}\n\nCancel: keep it\nConfirm: delete it",
            ["Editor.WaitMessage"] = "Save your changes in the editor, then confirm to continue.",
            ["EncInspect.InfoTitle"] = "Encoder Pre-check Details",
            ["EncInspect.InfoMsg"] = "No encoder pre-check issues found.",
            ["EncInspect.P1Title"] = "Off-Grid Power Check",
            ["EncInspect.P1Text"] = "Detects whether computer is running on battery power via SystemInformation.PowerStatus to reduce battery wear, prevent unexpected shutdown, and avoid compression/quality drop caused by power-throttles.",
            ["EncInspect.P2Title"] = "Disk Space Check",
            ["EncInspect.P2Text"] = "Compares available disk space to source file size × 1.5 (fallback: 1 GiB). Ensures enough room for encoding output.",
            ["EncInspect.P3Title"] = "Write Permission Check",
            ["EncInspect.P3Text"] = "Checks write access to the output directory by attempting to list files. Prevents failed encoding due to permission errors.",
            ["EncInspect.P4Title"] = "Overwrite Check",
            ["EncInspect.P4Text"] = "Checks if the output file already exists, and dynamically make initiation of overwriting harder to prevent accidental data loss.",
            ["EncInspect.P5Title"] = "L-SMASH Plugin Check (Avs2Yuv)",
            ["EncInspect.P5Text"] = "Check if LSMASHSource.dll exists under C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (not libvslsmashsource.dll) to read source video frames",
            ["EncInspect.P6Title"] = "NUMA Node CPU Load Check",
            ["EncInspect.P6Text"] = "Checks whether the currently selected encoder NUMA node has low recent CPU load. High load is advisory only and does not block encoding.",


            ["Section.SelectUpstream"] = "1. Select Upstream Tool",
            ["Section.SelectEncoder"] = "2. Select Encoder",
            ["Section.SelectDependencies"] = "3. Select Dependencies",
            ["Section.ImportSrc"] = "4. Import or Create Source File",
            ["Section.SelectAnalytics"] = "5. Select Video Analyzer · Run Analysis",
            ["Section.EncodingConfigs"] = "6. Encoding Configurations",
            ["Section.StartEncoding"] = "7. Start Encoding",

            ["Import.NoSelection"] = "No Selection",
            ["Import.VersionDetectTimeoutTitle"] = "Tool Import Failed",
            ["Import.VersionDetectTimeoutMessage"] = "Import was rejected because {0} did not return version information within 3 seconds.",
            ["Import.VersionDetectCrashTitle"] = "Tool Import Failed",
            ["Import.VersionDetectCrashMessage"] = "Import was rejected because {0} terminated abnormally with exit code 0x{1}.",
            ["Import.VersionDetectIllegalInstructionMessage"] = "Import was rejected because {0} crashed with 0xC000001D (illegal instruction). This executable requires an instruction set this machine does not support (for example an AVX-512 build of x265). Please import a build compatible with this machine.",

            // ItemCard separator
            ["ItemCard.Separator"] = ": ",

            // Tool card captions
            ["ToolField.Version"] = "Version",
            ["ToolField.Name"] = "Name",
            ["ToolField.Mode"] = "Mode",
            ["ToolField.FileName"] = "Filename",
            ["ToolField.NumaNodes"] = "NUMA Affinity", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
            ["ToolField.Threads"] = "Threads", // Value: int thread count, with ToolField.EncThreadClamp On/Off
            ["ToolField.Value"] = "Value",
            ["ToolField.Strategy"] = "Strategy",
            ["ToolField.MaxKeyframeGap"] = "Max keyframe gap",
            ["ToolField.OtherCustomParams"] = "Other custom params",

            ["Tool.Source.VideoSrc"] = "▷ Video Source",
            ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs Source",
            ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy Source",
            ["Tool.Source.Svfi"] = "SVFI .ini Source",
            ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS} Script Queue",
            ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS} Script Queue",
            ["Tool.Source.SvfiQueue"] = "📁 SVFI Script Queue",

            ["Tool.Enc.OutputSetting"] = "Output Filename & Path",
            ["Tool.Enc.Parallelism"] = "Parallelism Control",
            ["Tool.Enc.EncParams"] = "Encode Settings",
            ["Tool.Enc.MuxTracks"] = "Add Subtitles",

            ["SourceQueue.FilterModeTitle"] = "Execute Queue Weighted Filter?",
            ["SourceQueue.FilterModeMessage"] = "Please choose by the structure of queue\n\nCancel: Exc. BDMV/M3U intros, trailers by weighted voting\nConfirm: consistent sources in similar duration\nA first-stream comparison exclusion will run regardlessly to ensure format consistency\n\nFor BDMV, use BDInfo/ChapterTool to deal with under/over-segmented episodes",
            ["SourceQueue.ImportTitle"] = "Video Source Queue Import",
            ["SourceQueue.ImportPrompt"] = "Import Blu-ray playlist or DVD titles?\n\nCancel: select multiple video source files directly, and the chosen files will be added to the queue in the order selected.\nConfirm: locate BDMV PLAYLIST folder containing .mpls/.ifo/.xpl, or DVD VIDEO_TS folder containing IFO/VOB files; the system will add the referenced media files (m2ts/VOB) into the queue in disc order.\n\nIf you're not sure which cluster to select, use Repart mode or a player preview to confirm",
            ["SourceQueue.SelectPlaylistFolder"] = "Select the BDMV PLAYLIST or DVD VIDEO_TS folder",
            ["SourceQueue.SelectFilesTitle"] = "Select video source files",
            ["SourceQueue.ImportScanFailed"] = "No usable Blu-ray playlists or DVD titles were found in: {0}",
            ["SourceQueue.ChapterImportFailed"] = "Failed to read chapters from: {0}",
            ["SourceQueue.ChapterSourcesMissing"] = "The disc source did not resolve an existing video source file. Make sure the media files (m2ts/VOB) referenced by the playlist or DVD title are present",
            ["SourceQueue.DuplicateMediaWarning"] = "The selected DVD titles reference the same media file: {0}. Importing them together would duplicate that media file and make chapter positions unreliable. Please select only one title for each media file and try again.",

            ["SourceConcat.SelectFilesTitle"] = "Select video files for concatenation",
            ["SourceConcat.ImportTitle"] = "Concat Source Import",
            ["SourceConcat.ImportPrompt"] = "Import Blu-ray playlist or DVD titles?\n\nCancel: select multiple video source files directly, and the chosen files will be added in the order selected.\nConfirm: locate BDMV PLAYLIST folder containing .mpls/.ifo/.xpl, or DVD VIDEO_TS folder containing IFO/VOB files; the system will add the referenced media files (m2ts/VOB) into concat in disc order.\n\nIf you're not sure which cluster to select, use Repart mode or a player preview to confirm",
            ["SourceConcat.SelectPlaylistFolder"] = "Select the BDMV PLAYLIST or DVD VIDEO_TS folder",
            ["SourceConcat.ImportScanFailed"] = "No usable Blu-ray playlists or DVD titles were found in: {0}",
            ["SourceConcat.ChapterImportFailed"] = "Failed to read chapters from: {0}",
            ["SourceConcat.ChapterSourcesMissing"] = "The disc source did not resolve an existing video source file. Make sure the media files (m2ts/VOB) referenced by the playlist or DVD title are present",
            ["SourceConcat.DuplicateMediaWarning"] = "The selected DVD titles reference the same media file: {0}. Importing them together would duplicate that media file and make chapter positions unreliable. Please select only one title for each media file and try again.",
            ["SourceConcat.OrderingTitle"] = "Concat Ordering",
            ["SourceConcat.RestoreOriginalQueue"] = "Undo All Changes",
            ["SourceConcat.ExtensionMismatch"] = "Concat import requires all files to share the same extension.\n\nExpected: {0}\nMismatched files:\n{1}",
            ["SourceConcat.Analyzed"] = "Concat source analysis completed. {0} file(s) are compatible.\n\nAll subtitles, font files will be dropped, Step 6 supports subtitle adding.",
            ["SourceConcat.IncompatibleVideo"] = "Concat source #{0} differs from the first video source.\nExpected: {1}\nActual: {2}",
            ["SourceConcat.IncompatibleFrameRate"] = "Concat source #{0} has a different frame rate from the first video source.\nExpected: {1}\nActual: {2}",
            ["SourceConcat.ResolutionMismatch"] = "Concat source #{0} has a different resolution from the first video source.\nExpected: {1}\nActual: {2}",
            ["SourceConcat.VariableFrameRate"] = "Concat mode cannot use variable frame rate (VFR) directly. Please add a VFR→CFR repair filter in Filter Scribe.",

            // Dialogs
            ["Dialog.SelectTitle"] = "Select {0}",
            ["Dialog.ReplaceTitle"] = "Replace {0}",
            ["Dialog.Filter.All"] = "All files (*.*)|*.*",
            ["Dialog.Filter.Exe"] = "Executable files (*.exe)|*.exe",
            ["Dialog.Filter.Dll"] = "DLL files (*.dll)|*.dll",

            // Confirmation dialog texts

            // Auto tool import
            ["AutoImport.Title"] = "Auto Tool Import",
            ["AutoImport.FoundMessage"] = "Detected following verified executable files. Import them now?\n\n{0}",
            ["AutoImport.NotFoundMessage"] = "No importable tools were detected in this app's directory. To recheck later, enable Settings → Init Mode → Auto-import tools on next launch.",
            ["AutoImport.Avx512Supported"] = "This computer probably supports up to the AVX-512 instruction set. The AVX-512-optimized x265 build might be compatible.\n\nYou can try manually importing the included x265-...-avx512.exe",
            ["AutoImport.Avx512Unsupported"] = "This computer does NOT support the AVX-512 instruction set. \n\nYou can still try manually importing the included x265-...-avx512.exe",
            ["AutoImport.X265ManualImportRequired"] = "x265 was detected but crashed while starting (exit code 0xC000001D, illegal instruction) — typically an AVX-512 build running on a machine without AVX-512. Because the compiled build of x265 cannot be determined from the file name, it was NOT auto-imported and no other build was substituted. Please import an AVX2 build manually.",

            // Confirmation provider messages (with {0} / {1} format placeholders)
            ["ConfirmProvider.SuspiciousImportTitle"] = "Import does not match {0}",
            ["ConfirmProvider.ProceedToRun"] = "Proceed to run {0} to get its version?",
            ["ConfirmProvider.WrongTool"] = "Importing {0} for {1}?",

            // Checklist - Tools
            ["Checklist.Tools.Upstream"] = "One upstream program imported",
            ["Checklist.Tools.Downstream"] = "One downstream program imported",
            ["Checklist.Tools.Analysis"] = "One analysis program imported",
            ["Checklist.Tools.UpstreamPicked"] = "Click-select an upstream program",
            ["Checklist.Tools.DownstreamPicked"] = "Click-select a downstream program",
            ["Checklist.Tools.AnalysisPicked"] = "Click-select an analysis program",
            ["Checklist.Tools.CompleteSourceAnalysis"] = "Complete source analysis",
            ["Checklist.Tools.DependenciesPicked"] = "Click-select a dependency program",
            ["Checklist.Tools.VideoSourcePicked"] = "Click-select video source or queue",
            ["Checklist.Tools.ScriptSourcePicked"] = "Click-select a script source (VS/AVS/SVFI upstream)",

            // Checklist - Source Validation 1 (Severe)
            ["Checklist.Source1.Metadata"] = "Metadata and SEI data are readable",
            ["Checklist.Source1.Progressive"] = "Progressive video frame / not interlaced",
            ["Checklist.Source1.BitDepth"] = "Bit-depth is less than 12 (8 or 10, SVT-AV1 req.)",
            ["Checklist.Source1.BitDepth2"] = "Bit-depth is less than 16",

            // Checklist - Source Validation 2 (Moderate)
            ["Checklist.Source2.Framerate"] = "Framerate is constant / not variable",
            ["Checklist.Source2.AspectRatio"] = "Square pixel aspect ratio / 1:1 SAR",
            ["Checklist.Source2.ColorMetadata"] = "Color matrix, transfer, primaries metadata are normal",
            ["Checklist.Source2.ChromaSubsampling"] = "No chroma subsampling or towards \u2190/\u2196 (SVT-AV1 req.)",

            // Checklist - Encoding Prerequisites 1 (Hardware)
            ["Checklist.Enc1.NotOffGrid"] = "Not off-grid / on AC power",
            ["Checklist.Enc1.DiskSpace"] = "Sufficient disk space availability",
            ["Checklist.Enc1.NumaCpuLoad"] = "Selected NUMA node CPU load is low",

            // Checklist - Encoding Prerequisites 2 (Software)
            ["Checklist.Enc2.OSFilename"] = "Output filename is valid for OS",
            ["Checklist.Enc2.FTPFilename"] = "Output filename maybe valid for FTP (Pseudo-UTF-8)",
            ["Checklist.Enc2.WritePermission"] = "Write permission in output folder",
            ["Checklist.Enc2.Overwrite"] = "Output does not overwrite existing file",
            ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll under AviSynth+ path (Avs2Yuv)",

            // Checklist - Best Practices 1 (Hardware)
            ["Checklist.Best1.SlowDisk"] = "Avoiding slow disk connection (USB2, Bluetooth, etc.)",
            ["Checklist.Best1.DiskThrashing"] = "Avoiding disk thrashing (R&W on the same HDD)",
            ["Checklist.Best1.BiosDriver"] = "Using latest BIOS, Chipset driver & hard drive firmware",
            ["Checklist.Best1.Temperature"] = "\u00B0C (\u00B0F): SSD, RAM below 75 (167), HDD below 55 (131)",
            ["Checklist.Best1.SMR"] = "Not writing to a SMR HDD",

            // Checklist - Best Practices 2 (Software)
            ["Checklist.Best2.EncoderVersion"] = "Using latest encoder version",
            ["Checklist.Best2.FAT32"] = "Not writing to a FAT32 volume",
            ["Checklist.Best2.DiskCompression"] = "Output folder disables file system disk compression",

            // FilterScribeModal

            // FFProbeJsonUpdateResolver
            ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe JSON is empty.",
            ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Resolution dimensions must be positive.",
            ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe JSON root is not an object.",
            ["FFProbeJsonUpdate.NoVideoStream"] = "No video stream found in ffprobe JSON.",

            // FilenameScribeModal

            // Hints
            ["Hint.SVFIClipDisabled"] = "OneLineShotArgs does not support sample clipping, disabling Run Sample.",
            ["Hint.AnalyzeRunConditionDuration"] = "Analysis starts upon source import (≈70～100 ms/src, Repart mode takes longer)",
            ["Hint.NumaCpuCheckTrigger"] = "NUMA node CPU usage updates on mouse click or keyboard input event",
            ["Hint.FFmpegOptionalBut"] = "FFmpeg is optional, but needed for video frame previewing and auto MKV muxing",
            ["Warn.SourceCheck"] = "Source Check Failed",

            ["ScriptQueueImport.RejectedPrefix"] = "Import rejected: {0} unmatched basename(s), {1} path mismatch(es).",
            ["ScriptQueueImport.DetailsHeader"] = "Details:",
            ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — no matching video source by basename",
            ["ScriptQueueImport.DetailNoScript"] = "'{0}' — no matching script file by basename",
            ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — unrecognized script format, cannot verify source path",
            ["ScriptQueueImport.DetailMismatch"] = "'{0}' — refers \"{1}\", expected \"{2}\"",
            ["ScriptQueueImport.MoreCount"] = "...and {0} more.",
            ["ScriptQueueImport.CountMismatchTitle"] = "Script count mismatch",
            ["ScriptQueueImport.MissingSummary"] = "{0} of {1} scripts are missing for the selected upstream.",
            ["ScriptQueueImport.MissingLabel"] = "Missing:",
            ["ScriptQueueImport.SourceMismatchTitle"] = "Script source mismatch",
            ["ScriptQueueImport.SourceMismatchSummary"] = "{0} script(s) reference a different video source.",
            ["Hint.QueueRouteSampleClipDisabled"] = "Video Source Queue/Concat mode does not support sample clipping. Run Sample has been disabled.",
            ["Hint.FilterScribeDisabled"] = "OneLineShotArgs does not support script generation, disabling Filter Scribe.",
            ["Hint.MinDurationFilter"] = "Min Duration Filter (s):",
            ["Hint.DurationFilterAllFiltered"] = "All videos filtered out by the duration filter.",
            ["Hint.DurationFilterCount"] = "{0} of {1} videos filtered out.",

            // Heatmap
            ["Heatmap.Cold"] = "Cold",
            ["Heatmap.Hot"] = "Hot",

            // Source analysis result ConfirmationModal
            ["SrcAnalysis.Completed"] = "Source analysis completed.",
            ["SrcAnalysis.RunAfterReplace"] = "Run source analysis now?",
            ["SrcAnalysis.Copied"] = "Raw ffprobe JSON copied to clipboard.",

            ["ScriptGen.RunAfterReplace"] = "Generate AVS and VPY scripts now?",
            ["ScriptGen.ScriptsSaved"] = "Scripts saved:\n{0}",

            // InspectSrcProblems modal texts
            ["SrcInspect.InfoTitle"] = "Source Check",
            ["SrcInspect.InfoMsg"] = "No obvious source problems were found.",
            ["SrcInspect.ErrorTitle"] = "Source Severe Issues",
            ["SrcInspect.WarnTitle"] = "Source Moderate Issues",
            ["SrcInspect.MetadataP1Text"] = "The source metadata cannot be read. The file may be corrupted or not a video file, encoding cannot continue because this tool relies on metadata to choose safe encoding parameters.",
            ["SrcInspect.ProgressiveP1Text"] = "This tool cannot inspect inter-frame patterns to configure IVTC filters. See https://iavoe.github.io/deint-ivtc-web-tutorial/HTML for guidance.",
            ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 does not support 12-bit video. If SVT-AV1 is not selected, this issue is treated as a warning instead, and not disabling Start Encode button.",
            ["SrcInspect.FramerateP1Text"] = "Use Filter Scribe editor to add VFR→CFR conversion filter. Encoding VFR directly may cause audio/video desync over time.",
            ["SrcInspect.AspectRatioP1Text"] = "This tool cannot compensate for non-square pixels. Continuing may produce unexpected video dimensions. To fix the source, transcode to FFV1 with ffmpeg via -aspect <current-SAR>.",
            ["SrcInspect.ColorMetadataP1Text"] = "Players often fall back to BT.709 when color matrix, transfer characteristics, or color primaries metadata is missing, but multiple valid values exist and only one set is correct for the source.",
            ["SrcInspect.ChromaSubsamplingP1Text"] = "Incorrect chroma sample location can blur colored edges or shift them away from object borders. Unlike AVC and HEVC, AV1 supports only a limited set of chroma sample locations."
        },
        ["zh-cn"] = new()
        {
            ["Cards.ToolsImport"] = "导入或更换程序",
            ["Cards.SourceValidation"] = "视频源检查",
            ["Cards.QueueSourceFilter"] = "队列源筛选",
            ["Cards.QueueSourceFilterSubtitle"] = "确保队列一致性",
            ["Cards.ConcatSourceFilter"] = "拼接源筛选",
            ["Cards.ConcatSourceFilterSubtitle"] = "确保拼接一致性",
            ["Cards.SrcIncompatOrCorrupted"] = "兼容问题 / 数据损坏（红色）",
            ["Cards.SrcQualityIssues"] = "质量问题（橙黄色）",
            ["Cards.EncPrerequisites"] = "开始压制前提",
            ["Cards.EncHardware"] = "硬件条件",
            ["Cards.EncSoftware"] = "软件条件",
            ["Cards.BestPractices"] = "最好看看",
            ["Cards.BestHardware"] = "自查：硬件工况",
            ["Cards.BestSoftware"] = "自查：软件工况",
            ["Cards.BestPracticesSubtitle"] = "仅供参考，不阻塞流程",

            ["Buttons.UsageAndCompliance"] = "用法与合规指南",
            ["Buttons.Settings"] = "设置",
            ["Buttons.OneClickScriptGen"] = "生成 AVS/VS 脚本",
            ["Buttons.FilterScribe"] = "滤镜编辑器",
            ["Buttons.ShowRawJSON"] = "显示原生 JSON",
            ["Buttons.AnalyzeSrcVideo"] = "运行视频源分析",
            ["Buttons.Fork"] = "分身",
            ["Buttons.RunSample"] = "取段打样",
            ["Buttons.QueueEditor"] = "队列编辑器",
            ["Buttons.RepartEditor"] = "打开重分集编辑器",
            ["Buttons.StartEncode"] = "开始压制",
            ["Errors.ForkSnapshotLoadTitle"] = "分身状态错误",
            ["Errors.ForkSnapshotLoadMessage"] = "分身实例无法恢复其状态，即将关闭。\n\n详细信息：{0}",
            ["RawAnalysis.DeleteTempTitle"] = "删除临时文件",
            ["RawAnalysis.DeleteTempMessage"] = "分析 JSON 已保存到：\n{0}\n\n取消：保留\n确认：删除",
            ["Editor.WaitMessage"] = "请在编辑器中保存修改，然后点击确认继续。",
            ["EncInspect.InfoTitle"] = "编码前提检测详情",
            ["EncInspect.InfoMsg"] = "未发现编码前提异常。",
            ["EncInspect.P1Title"] = "电池供电检查",
            ["EncInspect.P1Text"] = "通过读取 SystemInformation.PowerStatus 检测是否使用电池供电。这样做除了减少电池损耗和防意外关机，还避免了节能降频机制所致的压缩率和画质下降。",
            ["EncInspect.P2Title"] = "磁盘空间检查",
            ["EncInspect.P2Text"] = "比较可用磁盘空间与源文件大小 × 1.5（回退值：1 GiB）。确保有足够的空间存放压制结果。",
            ["EncInspect.P3Title"] = "写入权限检查",
            ["EncInspect.P3Text"] = "尝试列出输出目录的文件以验证写入权限。防止因权限不足导致压制失败。",
            ["EncInspect.P4Title"] = "覆盖检查",
            ["EncInspect.P4Text"] = "检查输出文件是否已存在，并动态根据被覆盖文件大小提高操作难度，避免意外数据丢失。",
            ["EncInspect.P5Title"] = "L-SMASH 插件检查（Avs2Yuv）",
            ["EncInspect.P5Text"] = "当选择 Avs2Yuv 上游时，验证 LSMASHSource.dll 是否存在于 C:\\Program Files (x86)\\AviSynth+\\plugins64+\\（不是 libvslsmashsource.dll）。不存在则无法解码，无法进行压制。",
            ["EncInspect.P6Title"] = "NUMA 节点 CPU 占用检查",
            ["EncInspect.P6Text"] = "检查当前选择给编码器使用的 NUMA 节点近期 CPU 占用是否较低。占用较高时仅作为提醒，不会阻塞开始压制。",


            ["Section.SelectUpstream"] = "1. 选择上游工具",
            ["Section.SelectEncoder"] = "2. 选择下游程序 / 编码器",
            ["Section.SelectDependencies"] = "3. 选择依赖文件",
            ["Section.ImportSrc"] = "4. 导入或创建源文件",
            ["Section.SelectAnalytics"] = "5. 选择视频分析工具 · 运行分析",
            ["Section.EncodingConfigs"] = "6. 配置编码选项",
            ["Section.StartEncoding"] = "7. 开始压制选项",

            ["Import.NoSelection"] = "未选择",
            ["Import.VersionDetectTimeoutTitle"] = "工具导入失败",
            ["Import.VersionDetectTimeoutMessage"] = "已拒绝导入：{0} 未能在 3 秒内返回版本信息。",
            ["Import.VersionDetectCrashTitle"] = "工具导入失败",
            ["Import.VersionDetectCrashMessage"] = "已拒绝导入：{0} 异常终止，退出代码 0x{1}。",
            ["Import.VersionDetectIllegalInstructionMessage"] = "已拒绝导入：{0} 因 0xC000001D（非法指令）崩溃。该文件需要本机不支持的指令集（例如 AVX-512 版本的 x265）。请导入与本机兼容的版本。",

            ["ItemCard.Separator"] = "：",
            ["ToolField.Version"] = "版本",
            ["ToolField.Name"] = "名称",
            ["ToolField.Mode"] = "模式",
            ["ToolField.FileName"] = "文件名",
            ["ToolField.NumaNodes"] = "NUMA 软绑定",
            ["ToolField.Threads"] = "线程",
            ["ToolField.Value"] = "数值",
            ["ToolField.Strategy"] = "策略",
            ["ToolField.MaxKeyframeGap"] = "最大关键帧间隔",
            ["ToolField.OtherCustomParams"] = "其他自定义参数",

            ["Tool.Source.VideoSrc"] = "▷ 视频源",
            ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs 源",
            ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy 源",
            ["Tool.Source.Svfi"] = "SVFI .ini 源",
            ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS} 脚本队列",
            ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS} 脚本队列",
            ["Tool.Source.SvfiQueue"] = "📁 SVFI 脚本队列",

            ["Tool.Enc.OutputSetting"] = "输出文件名与路径",
            ["Tool.Enc.Parallelism"] = "并行计算调度",
            ["Tool.Enc.EncParams"] = "压缩参数配置",
            ["Tool.Enc.MuxTracks"] = "添加字幕",

            ["SourceQueue.FilterModeTitle"] = "是否执行队列权重筛选",
            ["SourceQueue.FilterModeMessage"] = "请根据视频源队列的结构做选择\n\n取消：使用权重投票法排除 BDMV/M3U 片头片花\n确认：所有源的时长一致，无需筛选\n两况皆会排除与首个视频源差异过大的流，以确保格式一致\n\nBDMV：先用 BDInfo/ChapterTool 检查并修复欠分集、过分集等特殊情况",
            ["SourceQueue.ImportTitle"] = "视频源队列导入",
            ["SourceQueue.ImportPrompt"] = "导入蓝光播放列表或 DVD 标题？\n\n取消：直接选择多个视频源文件，所选文件将按选择顺序加入队列。\n确认：定位含 .mpls/.ifo/.xpl 的 BDMV PLAYLIST 文件夹，或含 IFO/VOB 的 DVD VIDEO_TS 文件夹，系统将按光盘顺序把引用的媒体文件（m2ts/VOB）加入队列。\n\n如果不确定选哪个簇/cluster，就用重分集模式或播放器预览确认",
            ["SourceQueue.SelectPlaylistFolder"] = "选择 BDMV PLAYLIST 或 DVD VIDEO_TS 文件夹",
            ["SourceQueue.SelectFilesTitle"] = "选择视频源文件",
            ["SourceQueue.ImportScanFailed"] = "在 {0} 中未找到可用的蓝光播放列表或 DVD 标题",
            ["SourceQueue.ChapterImportFailed"] = "读取章节失败：{0}",
            ["SourceQueue.ChapterSourcesMissing"] = "光盘来源未能解析出存在的视频源文件。请确认播放列表或 DVD 标题引用的媒体文件（m2ts/VOB）存在",
            ["SourceQueue.DuplicateMediaWarning"] = "所选 DVD 标题引用了同一媒体文件：{0}。一起导入会重复该媒体文件，并使章节位置不可靠。请每个媒体文件只选择一个标题后重试。",

            ["SourceConcat.SelectFilesTitle"] = "选择拼接视频文件",
            ["SourceConcat.ImportTitle"] = "拼接源导入",
            ["SourceConcat.ImportPrompt"] = "导入蓝光播放列表或 DVD 标题？\n\n取消：直接选择多个视频源文件，所选文件将按选择顺序加入拼接。\n确认：定位含 .mpls/.ifo/.xpl 的 BDMV PLAYLIST 文件夹，或含 IFO/VOB 的 DVD VIDEO_TS 文件夹，系统将按光盘顺序把引用的媒体文件（m2ts/VOB）加入拼接。\n\n如果不确定选哪个簇/cluster，就用重分集模式或播放器预览确认",
            ["SourceConcat.SelectPlaylistFolder"] = "选择 BDMV PLAYLIST 或 DVD VIDEO_TS 文件夹",
            ["SourceConcat.ImportScanFailed"] = "在 {0} 中未找到可用的蓝光播放列表或 DVD 标题",
            ["SourceConcat.ChapterImportFailed"] = "读取章节失败：{0}",
            ["SourceConcat.ChapterSourcesMissing"] = "光盘来源未能解析出存在的视频源文件。请确认播放列表或 DVD 标题引用的媒体文件（m2ts/VOB）存在",
            ["SourceConcat.DuplicateMediaWarning"] = "所选 DVD 标题引用了同一媒体文件：{0}。一起导入会重复该媒体文件，并使章节位置不可靠。请每个媒体文件只选择一个标题后重试。",
            ["SourceConcat.OrderingTitle"] = "拼接顺序",
            ["SourceConcat.RestoreOriginalQueue"] = "撤销所有变更",
            ["SourceConcat.ExtensionMismatch"] = "拼接导入要求所有文件后缀名一致。\n\n期望：{0}\n不匹配文件：\n{1}",
            ["SourceConcat.Analyzed"] = "拼接视频源分析已完成，{0} 个文件兼容。\n\n所有字幕和字体轨道将被丢弃，步骤 6 支持添加字幕。",
            ["SourceConcat.IncompatibleVideo"] = "第 {0} 个拼接视频源与第一个视频源参数不一致。\n期望：{1}\n实际：{2}",
            ["SourceConcat.IncompatibleFrameRate"] = "第 {0} 个拼接视频源与第一个视频源帧率不一致。\n期望：{1}\n实际：{2}",
            ["SourceConcat.ResolutionMismatch"] = "第 {0} 个拼接视频源与第一个视频源分辨率不一致。\n期望：{1}\n实际：{2}",
            ["SourceConcat.VariableFrameRate"] = "Concat 模式无法直接使用可变帧率（VFR），请在滤镜编辑器（Filter Scribe）中补上 VFR→CFR 修复滤镜。",

            // Dialogs
            ["Dialog.SelectTitle"] = "选择 {0}",
            ["Dialog.ReplaceTitle"] = "替换 {0}",
            ["Dialog.Filter.All"] = "所有文件 (*.*)|*.*",
            ["Dialog.Filter.Exe"] = "可执行文件 (*.exe)|*.exe",
            ["Dialog.Filter.Dll"] = "DLL 文件 (*.dll)|*.dll",


            ["AutoImport.Title"] = "自动导入工具",
            ["AutoImport.FoundMessage"] = "发现以下已验证的可执行文件，是否现在导入？\n\n{0}",
            ["AutoImport.NotFoundMessage"] = "未检测到位于本软件所在目录下有可导入的工具。在设置中勾选“初始化模式 → 下次打开尝试自动导入工具”即可复查。",
            ["AutoImport.Avx512Supported"] = "本机可能最高支持到 AVX-512 指令集，AVX-512 优化版 x265 可能兼容。\n\n你可以尝试手动导入附带的 x265-...-avx512.exe",
            ["AutoImport.Avx512Unsupported"] = "本机不支持 AVX-512 指令集。\n\n你仍然可以尝试手动导入附带的 x265-...-avx512.exe",
            ["AutoImport.X265ManualImportRequired"] = "检测到 x265，但其启动时崩溃（退出代码 0xC000001D，非法指令），通常是 AVX-512 版本运行在不支持 AVX-512 的机器上。由于无法从文件名确定 x265 的编译版本，已取消自动导入且不会改用其他版本，请手动导入 AVX2 版本。",

            ["ConfirmProvider.SuspiciousImportTitle"] = "导入内容对不上 {0}",
            ["ConfirmProvider.ProceedToRun"] = "继续运行 {0} 以获取其版本？",
            ["ConfirmProvider.WrongTool"] = "将 {0} 导入为 {1}？",

            ["Checklist.Tools.Upstream"] = "至少导入一个上游程序",
            ["Checklist.Tools.Downstream"] = "至少导入一个下游程序",
            ["Checklist.Tools.Analysis"] = "至少导入一个分析程序",
            ["Checklist.Tools.UpstreamPicked"] = "点选上游程序",
            ["Checklist.Tools.DownstreamPicked"] = "点选下游程序",
            ["Checklist.Tools.AnalysisPicked"] = "点选分析工具",
            ["Checklist.Tools.CompleteSourceAnalysis"] = "完成视频源分析",
            ["Checklist.Tools.DependenciesPicked"] = "点选依赖程序",
            ["Checklist.Tools.VideoSourcePicked"] = "选中视频源或队列",
            ["Checklist.Tools.ScriptSourcePicked"] = "选中 VS/AVS/SVFI 上游时点选脚本源",
            ["Checklist.Source1.Metadata"] = "元数据与 SEI 数据可读",
            ["Checklist.Source1.Progressive"] = "逐行扫描视频帧 / 非隔行",
            ["Checklist.Source1.BitDepth"] = "位深小于 12bit（8 或 10，SVT-AV1 要求）",
            ["Checklist.Source1.BitDepth2"] = "位深小于 16bit",

            ["Checklist.Source2.Framerate"] = "帧率是否恒定/非可变帧率（VFR）",
            ["Checklist.Source2.AspectRatio"] = "是否以方形像素编码 / 1:1 SAR（变宽比）",
            ["Checklist.Source2.ColorMetadata"] = "色彩矩阵、传输特性与原色色系信息正常",
            ["Checklist.Source2.ChromaSubsampling"] = "无色度采样或朝向 \u2190/\u2196 点位（SVT-AV1 要求）",

            ["Checklist.Enc1.NotOffGrid"] = "非离网 / 使用外接供电",
            ["Checklist.Enc1.DiskSpace"] = "磁盘空间充足",
            ["Checklist.Enc1.NumaCpuLoad"] = "当前 NUMA 节点的 CPU 占用低",

            ["Checklist.Enc2.OSFilename"] = "输出文件名兼容操作系统",
            ["Checklist.Enc2.FTPFilename"] = "输出文件名可能兼容 FTP（伪 UTF-8）",
            ["Checklist.Enc2.WritePermission"] = "输出文件夹有写入权限",
            ["Checklist.Enc2.Overwrite"] = "输出不覆盖现有文件",
            ["Checklist.Enc2.LsmashForAvs2Yuv"] = "AviSynth+ 路径含 LSMASHSource.dll（Avs2Yuv）",

            ["Checklist.Best1.SlowDisk"] = "避免低速磁盘连接协议（USB2、蓝牙等）",
            ["Checklist.Best1.DiskThrashing"] = "避免 HDD 磁头寻道冲突（同盘读写或非机械盘）",
            ["Checklist.Best1.BiosDriver"] = "使用最新的 BIOS、芯片组驱动与磁盘固件",
            ["Checklist.Best1.Temperature"] = "温度：SSD、RAM 低于 75\u00B0C，HDD 低于 55\u00B0C",
            ["Checklist.Best1.SMR"] = "不写入 SMR 硬盘",

            ["Checklist.Best2.EncoderVersion"] = "使用最新的编码器版本",
            ["Checklist.Best2.FAT32"] = "不写入 FAT32 分区",
            ["Checklist.Best2.DiskCompression"] = "输出文件夹禁用文件系统磁盘压缩",

            // FFProbeJsonUpdateResolver
            ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe JSON 为空。",
            ["FFProbeJsonUpdate.DimensionsNotPositive"] = "分辨率尺寸必须为正值。",
            ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe JSON 根节点不是对象。",
            ["FFProbeJsonUpdate.NoVideoStream"] = "ffprobe JSON 中未找到视频流。",

            // FilenameScribeModal

            // Hints
            ["Hint.SVFIClipDisabled"] = "OneLineShotArgs 上游不支持取段打样，已禁用取段打样按钮。",
            ["Hint.AnalyzeRunConditionDuration"] = "导入视频后会自动运行分析（≈70～100 ms/源，重分集模式更慢）",
            ["Hint.NumaCpuCheckTrigger"] = "NUMA 节点 CPU 占用检测会在鼠标点击或键盘输入事件时更新。",
            ["Hint.FFmpegOptionalBut"] = "FFmpeg 可选，但视频帧预览和自动 MKV 封装功能需要它",
            ["Warn.SourceCheck"] = "源检查失败",

            ["ScriptQueueImport.RejectedPrefix"] = "导入已拒绝：{0} 个基名不匹配，{1} 个路径不匹配。",
            ["ScriptQueueImport.DetailsHeader"] = "详情：",
            ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — 按基名找不到匹配的视频源",
            ["ScriptQueueImport.DetailNoScript"] = "'{0}' — 按基名找不到匹配的脚本文件",
            ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — 无法识别脚本格式，不能验证源路径",
            ["ScriptQueueImport.DetailMismatch"] = "'{0}' — 指向 \"{1}\"，但应为 \"{2}\"",
            ["ScriptQueueImport.MoreCount"] = "……以及另外 {0} 项。",
            ["ScriptQueueImport.CountMismatchTitle"] = "脚本数量不一致",
            ["ScriptQueueImport.MissingSummary"] = "选定的上游缺少 {0}/{1} 个脚本。",
            ["ScriptQueueImport.MissingLabel"] = "缺少：",
            ["ScriptQueueImport.SourceMismatchTitle"] = "脚本源不一致",
            ["ScriptQueueImport.SourceMismatchSummary"] = "{0} 个脚本引用了不同的视频源。",
            ["Hint.QueueRouteSampleClipDisabled"] = "队列/拼接视频源模式不支持取段打样，已禁用取段打样按钮。",
            ["Hint.FilterScribeDisabled"] = "OneLineShotArgs 上游不支持脚本生成，已禁用脚本编辑器。",
            ["Hint.MinDurationFilter"] = "最短时长筛选（秒）:",
            ["Hint.DurationFilterAllFiltered"] = "所有视频均被时长筛选过滤。",
            ["Hint.DurationFilterCount"] = "已过滤 {0}/{1} 个视频。",

            // Heatmap
            ["Heatmap.Cold"] = "冷",
            ["Heatmap.Hot"] = "热",

            ["SrcAnalysis.Completed"] = "视频源分析已完成。",
            ["SrcAnalysis.RunAfterReplace"] = "是否立即运行视频源检查？",
            ["SrcAnalysis.Copied"] = "ffprobe 原生 JSON 已复制到剪贴板。",

            ["ScriptGen.RunAfterReplace"] = "是否生成 AVS 与 VPY 脚本？",
            ["ScriptGen.ScriptsSaved"] = "脚本已保存：\n{0}",

            // InspectSrcProblems modal texts
            ["SrcInspect.InfoTitle"] = "视频源检查",
            ["SrcInspect.InfoMsg"] = "未发现明显的源文件问题。",
            ["SrcInspect.ErrorTitle"] = "视频源严重问题",
            ["SrcInspect.WarnTitle"] = "视频源中度问题",
            ["SrcInspect.MetadataP1Text"] = "无法读取视频源元数据。文件可能已经损坏，或本身不是视频文件；本工具依赖元数据选择安全的压制参数，因此无法继续处理。",
            ["SrcInspect.ProgressiveP1Text"] = "本工具无法识别原生隔行或 pulldown，也不能自动选择 IVTC 滤镜。可参考 https://iavoe.github.io/deint-ivtc-web-tutorial/HTML。",
            ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 不支持 12-bit 视频。若当前没有选择 SVT-AV1，此项会作为警告而不是错误处理，也不会禁用开始压制按钮。",
            ["SrcInspect.FramerateP1Text"] = "使用滤镜编辑器添加 VFR→CFR 转换滤镜。直接压制 VFR 可能随着播放时间推进导致音画不同步。",
            ["SrcInspect.AspectRatioP1Text"] = "本工具无法补偿非方形像素。继续处理可能得到不符合预期的输出宽高。若要修复，可用 ffmpeg 转码为 FFV1，并用 -aspect <当前 SAR> 保留当前 SAR。",
            ["SrcInspect.ColorMetadataP1Text"] = "播放器常在缺少色彩矩阵、传输特性或原色色系信息时回退到 BT.709，但实际存在多组有效取值，且只有一组与源文件匹配。",
            ["SrcInspect.ChromaSubsamplingP1Text"] = "色度采样位置错误可能让彩色边缘变糊，或偏离物体边界。不同于 AVC 与 HEVC，AV1 只支持有限的色度采样位置。"
        },
        ["zh-tw"] = new()
        {
            ["Cards.ToolsImport"] = "導入或更換程序",
            ["Cards.SourceValidation"] = "影片源檢查",
            ["Cards.QueueSourceFilter"] = "隊列源篩選",
            ["Cards.QueueSourceFilterSubtitle"] = "確保隊列一致性",
            ["Cards.ConcatSourceFilter"] = "拼接源篩選",
            ["Cards.ConcatSourceFilterSubtitle"] = "確保拼接一致性",
            ["Cards.SrcIncompatOrCorrupted"] = "相容問題 / 數據損壞（紅色）",
            ["Cards.SrcQualityIssues"] = "品質問題（橙黃色）",
            ["Cards.EncPrerequisites"] = "開始壓制前提",
            ["Cards.EncHardware"] = "硬體條件",
            ["Cards.EncSoftware"] = "軟體條件",
            ["Cards.BestPractices"] = "最好看看",
            ["Cards.BestHardware"] = "自查：硬體工況",
            ["Cards.BestSoftware"] = "自查：軟體工況",
            ["Cards.BestPracticesSubtitle"] = "僅供參考，不阻塞流程",

            ["Buttons.UsageAndCompliance"] = "用法與合規指南",
            ["Buttons.Settings"] = "設定",
            ["Buttons.OneClickScriptGen"] = "生成 AVS/VS 腳本",
            ["Buttons.FilterScribe"] = "濾鏡編輯器",
            ["Buttons.ShowRawJSON"] = "顯示原生 JSON",
            ["Buttons.AnalyzeSrcVideo"] = "運行影片源分析",
            ["Buttons.Fork"] = "分身",
            ["Buttons.RunSample"] = "取段打樣",
            ["Buttons.QueueEditor"] = "隊列編輯器",
            ["Buttons.RepartEditor"] = "打開重分集編輯器",
            ["Buttons.StartEncode"] = "開始壓制",
            ["Errors.ForkSnapshotLoadTitle"] = "分身狀態錯誤",
            ["Errors.ForkSnapshotLoadMessage"] = "分身執行個體無法還原其狀態，即將關閉。\n\n詳細資訊：{0}",
            ["RawAnalysis.DeleteTempTitle"] = "刪除臨時檔案",
            ["RawAnalysis.DeleteTempMessage"] = "分析 JSON 已儲存至：\n{0}\n\n取消：保留\n確認：刪除",
            ["Editor.WaitMessage"] = "請在編輯器中儲存修改，然後點擊確認繼續。",
            ["EncInspect.InfoTitle"] = "編碼前提檢測詳情",
            ["EncInspect.InfoMsg"] = "未發現編碼前提異常。",
            ["EncInspect.P1Title"] = "電池供電檢查",
            ["EncInspect.P1Text"] = "通過讀取 SystemInformation.PowerStatus 檢測是否使用電池供電。這樣做除了減少電池損耗和防意外關機，還避免了節能降頻機制所致的壓縮率和畫質下降。",
            ["EncInspect.P2Title"] = "磁碟空間檢查",
            ["EncInspect.P2Text"] = "比較可用磁碟空間與源檔案大小 × 1.5（回退值：1 GiB）。確保有足夠的空間存放壓制結果。",
            ["EncInspect.P3Title"] = "寫入權限檢查",
            ["EncInspect.P3Text"] = "嘗試列出輸出目錄的文件以驗證寫入權限。防止因權限不足導致壓制失敗。",
            ["EncInspect.P4Title"] = "覆蓋檢查",
            ["EncInspect.P4Text"] = "檢查輸出文件是否已存在，並動態根據被覆蓋檔案大小提高操作難度，避免意外數據遺失。",
            ["EncInspect.P5Title"] = "L-SMASH 插件檢查（Avs2Yuv）",
            ["EncInspect.P5Text"] = "當選擇 Avs2Yuv 上游時，驗證 LSMASHSource.dll 是否存在於 C:\\Program Files (x86)\\AviSynth+\\plugins64+\\（不是 libvslsmashsource.dll）。不存在則無法解碼，無法進行壓制。",
            ["EncInspect.P6Title"] = "NUMA 節點 CPU 占用檢查",
            ["EncInspect.P6Text"] = "檢查目前選擇給編碼器使用的 NUMA 節點近期 CPU 占用是否較低。占用較高時僅作為提醒，不會阻塞開始壓制。",

            ["Section.SelectUpstream"] = "1. 選擇上游工具",
            ["Section.SelectEncoder"] = "2. 選擇下遊程序 / 編碼器",
            ["Section.SelectDependencies"] = "3. 選擇依賴文件",
            ["Section.ImportSrc"] = "4. 導入或創建源文件",
            ["Section.SelectAnalytics"] = "5. 選擇影片分析工具 · 運行分析",
            ["Section.EncodingConfigs"] = "6. 配置編碼選項",
            ["Section.StartEncoding"] = "7. 開始壓制選項",

            ["Import.NoSelection"] = "未選擇",
            ["Import.VersionDetectTimeoutTitle"] = "工具導入失敗",
            ["Import.VersionDetectTimeoutMessage"] = "已拒絕導入：{0} 未能在 3 秒內返回版本資訊。",
            ["Import.VersionDetectCrashTitle"] = "工具導入失敗",
            ["Import.VersionDetectCrashMessage"] = "已拒絕導入：{0} 異常終止，退出代碼 0x{1}。",
            ["Import.VersionDetectIllegalInstructionMessage"] = "已拒絕導入：{0} 因 0xC000001D（非法指令）當機。該檔案需要本機不支援的指令集（例如 AVX-512 版本的 x265）。請導入與本機相容的版本。",

            ["ItemCard.Separator"] = "：",
            ["ToolField.Version"] = "版本",
            ["ToolField.Name"] = "名稱",
            ["ToolField.Mode"] = "模式",
            ["ToolField.FileName"] = "檔名",
            ["ToolField.NumaNodes"] = "NUMA 軟綁定",
            ["ToolField.Threads"] = "執行緒",
            ["ToolField.Value"] = "數值",
            ["ToolField.Strategy"] = "策略",
            ["ToolField.MaxKeyframeGap"] = "最大關鍵幀間隔",
            ["ToolField.OtherCustomParams"] = "其他自訂參數",

            ["Tool.Source.VideoSrc"] = "▷ 視訊來源",
            ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs 來源",
            ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy 來源",
            ["Tool.Source.Svfi"] = "SVFI .ini 來源",
            ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS} 腳本隊列",
            ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS} 腳本隊列",
            ["Tool.Source.SvfiQueue"] = "📁 SVFI 腳本隊列",

            ["Tool.Enc.OutputSetting"] = "輸出檔案名與路徑",
            ["Tool.Enc.Parallelism"] = "平行計算調度",
            ["Tool.Enc.EncParams"] = "壓縮參數配置",
            ["Tool.Enc.MuxTracks"] = "添加字幕",

            ["SourceQueue.FilterModeTitle"] = "是否執行隊列權重篩選",
            ["SourceQueue.FilterModeMessage"] = "請根據影片源隊列的結構做選擇\n\n取消：使用權重投票法排除 BDMV/M3U 片頭片花\n確認：所有源的時長一致，無需篩選\n兩況皆會排除與首個影片源差異過大的流，以確保格式一致\n\nBDMV：先用 BDInfo/ChapterTool 檢查並修復欠分集、過分集等特殊情況",
            ["SourceQueue.ImportTitle"] = "影片源隊列匯入",
            ["SourceQueue.ImportPrompt"] = "匯入藍光播放清單或 DVD 標題？\n\n取消：直接選擇多個影片來源檔，所選檔案將依選取順序加入隊列。\n確認：定位含 .mpls/.ifo/.xpl 的 BDMV PLAYLIST 資料夾，或含 IFO/VOB 的 DVD VIDEO_TS 資料夾，系統將依光碟順序把引用的媒體檔（m2ts/VOB）加入隊列。\n\n如果不確定要選哪個簇/cluster，就用重分集模式或播放器預覽確認",
            ["SourceQueue.SelectPlaylistFolder"] = "選擇 BDMV PLAYLIST 或 DVD VIDEO_TS 資料夾",
            ["SourceQueue.SelectFilesTitle"] = "選擇影片來源檔案",
            ["SourceQueue.ImportScanFailed"] = "在 {0} 中未找到可用的藍光播放清單或 DVD 標題",
            ["SourceQueue.ChapterImportFailed"] = "讀取章節失敗：{0}",
            ["SourceQueue.ChapterSourcesMissing"] = "光碟來源未能解析出存在的影片來源檔。請確認播放清單或 DVD 標題引用的媒體檔（m2ts/VOB）存在",
            ["SourceQueue.DuplicateMediaWarning"] = "所選 DVD 標題引用了同一媒體檔案：{0}。一起匯入會重複該媒體檔案，並使章節位置不可靠。請每個媒體檔案只選擇一個標題後重試。",

            ["SourceConcat.SelectFilesTitle"] = "選擇拼接視訊檔案",
            ["SourceConcat.ImportTitle"] = "拼接來源匯入",
            ["SourceConcat.ImportPrompt"] = "匯入藍光播放清單或 DVD 標題？\n\n取消：直接選擇多個影片來源檔，所選檔案將依選取順序加入拼接。\n確認：定位含 .mpls/.ifo/.xpl 的 BDMV PLAYLIST 資料夾，或含 IFO/VOB 的 DVD VIDEO_TS 資料夾，系統將依光碟順序把引用的媒體檔（m2ts/VOB）加入拼接。\n\n如果不確定要選哪個簇/cluster，就用重分集模式或播放器預覽確認",
            ["SourceConcat.SelectPlaylistFolder"] = "選擇 BDMV PLAYLIST 或 DVD VIDEO_TS 資料夾",
            ["SourceConcat.ImportScanFailed"] = "在 {0} 中未找到可用的藍光播放清單或 DVD 標題",
            ["SourceConcat.ChapterImportFailed"] = "讀取章節失敗：{0}",
            ["SourceConcat.ChapterSourcesMissing"] = "光碟來源未能解析出存在的影片來源檔。請確認播放清單或 DVD 標題引用的媒體檔（m2ts/VOB）存在",
            ["SourceConcat.DuplicateMediaWarning"] = "所選 DVD 標題引用了同一媒體檔案：{0}。一起匯入會重複該媒體檔案，並使章節位置不可靠。請每個媒體檔案只選擇一個標題後重試。",
            ["SourceConcat.OrderingTitle"] = "拼接順序",
            ["SourceConcat.RestoreOriginalQueue"] = "撤銷所有變更",
            ["SourceConcat.ExtensionMismatch"] = "拼接導入要求所有檔案副檔名一致。\n\n期望：{0}\n不匹配檔案：\n{1}",
            ["SourceConcat.Analyzed"] = "拼接影片源分析已完成，{0} 個檔案相容。\n\n所有字幕和字體軌道將被丟棄，步驟 6 支持添加字幕。",
            ["SourceConcat.IncompatibleVideo"] = "第 {0} 個拼接影片源與第一個影片源參數不一致。\n期望：{1}\n實際：{2}",
            ["SourceConcat.IncompatibleFrameRate"] = "第 {0} 個拼接影片源與第一個影片源幀率不一致。\n期望：{1}\n實際：{2}",
            ["SourceConcat.ResolutionMismatch"] = "第 {0} 個拼接影片源與第一個影片源解析度不一致。\n期望：{1}\n實際：{2}",
            ["SourceConcat.VariableFrameRate"] = "Concat 模式無法直接使用可變幀率（VFR），請在濾鏡編輯器（Filter Scribe）中補上 VFR→CFR 修復濾鏡。",

            ["Dialog.SelectTitle"] = "選擇 {0}",
            ["Dialog.ReplaceTitle"] = "替換 {0}",
            ["Dialog.Filter.All"] = "所有檔案 (*.*)|*.*",
            ["Dialog.Filter.Exe"] = "可執行檔 (*.exe)|*.exe",
            ["Dialog.Filter.Dll"] = "DLL 檔案 (*.dll)|*.dll",


            ["AutoImport.Title"] = "自動導入工具",
            ["AutoImport.FoundMessage"] = "發現以下已驗證的可執行文件，是否現在導入？\n\n{0}",
            ["AutoImport.NotFoundMessage"] = "未檢測到位於本軟件所在目錄下有可導入的工具。在設定中勾選「初始化模式 → 下次打開嘗試自動導入工具」即可複查。",
            ["AutoImport.Avx512Supported"] = "本機可能最高支持到 AVX-512 指令集，AVX-512 最佳化版 x265 可能相容。\n\n你可以嘗試手動導入附帶的 x265-...-avx512.exe",
            ["AutoImport.Avx512Unsupported"] = "本機不支持 AVX-512 指令集。\n\n你仍然可以嘗試手動導入附帶的 x265-...-avx512.exe",
            ["AutoImport.X265ManualImportRequired"] = "偵測到 x265，但其啟動時當機（退出代碼 0xC000001D，非法指令），通常是 AVX-512 版本執行在不支援 AVX-512 的機器上。由於無法從檔案名稱確定 x265 的編譯版本，已取消自動導入且不會改用其他版本，請手動導入 AVX2 版本。",

            ["ConfirmProvider.SuspiciousImportTitle"] = "導入內容對不上 {0}",
            ["ConfirmProvider.ProceedToRun"] = "繼續運行 {0} 以獲取其版本？",
            ["ConfirmProvider.WrongTool"] = "將 {0} 導入為 {1}？",

            ["Checklist.Tools.Upstream"] = "至少導入一個上遊程序",
            ["Checklist.Tools.Downstream"] = "至少導入一個下遊程序",
            ["Checklist.Tools.Analysis"] = "至少導入一個分析程序",
            ["Checklist.Tools.UpstreamPicked"] = "點選上遊程序",
            ["Checklist.Tools.DownstreamPicked"] = "點選下遊程序",
            ["Checklist.Tools.AnalysisPicked"] = "點選分析工具",
            ["Checklist.Tools.CompleteSourceAnalysis"] = "完成影片來源分析",
            ["Checklist.Tools.DependenciesPicked"] = "點選依賴程式",
            ["Checklist.Tools.VideoSourcePicked"] = "點選視訊來源或隊列",
            ["Checklist.Tools.ScriptSourcePicked"] = "選中 VS/AVS/SVFI 上游時點選腳本源",
            ["Checklist.Source1.Metadata"] = "元數據與 SEI 數據可讀",
            ["Checklist.Source1.Progressive"] = "逐行掃描影片幀 / 非隔行",
            ["Checklist.Source1.BitDepth"] = "位深小於 12bit（8 或 10，SVT-AV1 要求）",
            ["Checklist.Source1.BitDepth2"] = "位深小於 16bit",

            ["Checklist.Source2.Framerate"] = "幀率是否恆定/非可變幀率（VFR）",
            ["Checklist.Source2.AspectRatio"] = "是否以方形象素編碼 / 1:1 SAR（變寬比）",
            ["Checklist.Source2.ColorMetadata"] = "色彩矩陣、傳輸特性與原色色系資訊正常",
            ["Checklist.Source2.ChromaSubsampling"] = "無色度採樣或朝向 \u2190/\u2196 點位（SVT-AV1 要求）",

            ["Checklist.Enc1.NotOffGrid"] = "非離網 / 使用外接供電",
            ["Checklist.Enc1.DiskSpace"] = "磁碟空間充足",
            ["Checklist.Enc1.NumaCpuLoad"] = "目前 NUMA 節點的 CPU 占用低",

            ["Checklist.Enc2.OSFilename"] = "輸出檔案名相容操作系統",
            ["Checklist.Enc2.FTPFilename"] = "輸出檔案名可能相容 FTP（偽 UTF-8）",
            ["Checklist.Enc2.WritePermission"] = "輸出文件夾有寫入權限",
            ["Checklist.Enc2.Overwrite"] = "輸出不覆蓋現有文件",
            ["Checklist.Enc2.LsmashForAvs2Yuv"] = "AviSynth+ 路徑含 LSMASHSource.dll（Avs2Yuv）",

            ["Checklist.Best1.SlowDisk"] = "避免低速磁碟連接協議（USB2、藍牙等）",
            ["Checklist.Best1.DiskThrashing"] = "避免 HDD 磁頭尋道衝突（同盤讀寫或非機械盤）",
            ["Checklist.Best1.BiosDriver"] = "使用最新的 BIOS、晶片組驅動與磁碟韌體",
            ["Checklist.Best1.Temperature"] = "溫度：SSD、RAM 低於 75\u00B0C，HDD 低於 55\u00B0C",
            ["Checklist.Best1.SMR"] = "不寫入 SMR 硬碟",

            ["Checklist.Best2.EncoderVersion"] = "使用最新的編碼器版本",
            ["Checklist.Best2.FAT32"] = "不寫入 FAT32 分區",
            ["Checklist.Best2.DiskCompression"] = "輸出文件夾禁用文件系統磁碟壓縮",

            // FFProbeJsonUpdateResolver
            ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe JSON 為空。",
            ["FFProbeJsonUpdate.DimensionsNotPositive"] = "解析度尺寸必須為正值。",
            ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe JSON 根節點不是物件。",
            ["FFProbeJsonUpdate.NoVideoStream"] = "ffprobe JSON 中找不到視訊串流。",

            // FilenameScribeModal

            // Hints
            ["Hint.SVFIClipDisabled"] = "OneLineShotArgs 上游不支援取段打樣，已禁用取段打樣按鈕。",
            ["Hint.AnalyzeRunConditionDuration"] = "匯入影片後會自動執行分析（≈70～100 ms/源，重分集模式更慢）",
            ["Hint.NumaCpuCheckTrigger"] = "NUMA 節點 CPU 占用檢測會在滑鼠點擊或鍵盤輸入事件時更新。",
            ["Hint.FFmpegOptionalBut"] = "FFmpeg 可選，但影片幀預覽和自動 MKV 封裝功能需要它",
            ["Warn.SourceCheck"] = "來源檢查失敗",

            ["ScriptQueueImport.RejectedPrefix"] = "導入已拒絕：{0} 個基名不符，{1} 個路徑不符。",
            ["ScriptQueueImport.DetailsHeader"] = "詳細資料：",
            ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — 依基名找不到對應的影片來源",
            ["ScriptQueueImport.DetailNoScript"] = "'{0}' — 依基名找不到對應的腳本檔案",
            ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — 無法辨識腳本格式，無法驗證來源路徑",
            ["ScriptQueueImport.DetailMismatch"] = "'{0}' — 指向 \"{1}\"，但應為 \"{2}\"",
            ["ScriptQueueImport.MoreCount"] = "……以及另外 {0} 項。",
            ["ScriptQueueImport.CountMismatchTitle"] = "腳本源數量不一致",
            ["ScriptQueueImport.MissingSummary"] = "選定的上游缺少 {0}/{1} 個腳本。",
            ["ScriptQueueImport.MissingLabel"] = "缺少：",
            ["ScriptQueueImport.SourceMismatchTitle"] = "腳本源不一致",
            ["ScriptQueueImport.SourceMismatchSummary"] = "{0} 個腳本引用了不同的影片源。",
            ["Hint.QueueRouteSampleClipDisabled"] = "隊列/拼接影片源模式不支援取段打樣，已禁用取段打樣按鈕。",
            ["Hint.FilterScribeDisabled"] = "OneLineShotArgs 上游不支援腳本生成，已禁用腳本編輯器。",
            ["Hint.MinDurationFilter"] = "最短時長篩選（秒）:",
            ["Hint.DurationFilterAllFiltered"] = "所有影片均被時長篩選過濾。",
            ["Hint.DurationFilterCount"] = "已過濾 {0}/{1} 個影片。",

            // Heatmap
            ["Heatmap.Cold"] = "冷",
            ["Heatmap.Hot"] = "熱",

            ["SrcAnalysis.Completed"] = "影片源分析已完成。",
            ["SrcAnalysis.RunAfterReplace"] = "是否立即運行影片源檢查？",
            ["SrcAnalysis.Copied"] = "ffprobe 原生 JSON 已複製到剪貼簿。",

            ["ScriptGen.RunAfterReplace"] = "是否生成 AVS 與 VPY 腳本？",
            ["ScriptGen.ScriptsSaved"] = "腳本已儲存：\n{0}",

            // InspectSrcProblems modal texts
            ["SrcInspect.InfoTitle"] = "影片源檢查",
            ["SrcInspect.InfoMsg"] = "未發現明顯的源文件問題。",
            ["SrcInspect.ErrorTitle"] = "影片源嚴重問題",
            ["SrcInspect.WarnTitle"] = "影片源中等問題",
            ["SrcInspect.MetadataP1Text"] = "無法讀取影片源元數據。文件可能已經損壞，或本身不是影片文件；本工具依賴元數據選擇安全的壓制參數，因此無法繼續處理。",
            ["SrcInspect.ProgressiveP1Text"] = "本工具無法檢查幀間模式、識別原生隔行或 pulldown，也不能自動選擇 IVTC 濾鏡。可參考 https://iavoe.github.io/deint-ivtc-web-tutorial/HTML。",
            ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 不支援 12-bit 影片。若目前沒有選擇 SVT-AV1，此項會作為警告而不是錯誤處理，也不會禁用開始壓制按鈕。",
            ["SrcInspect.FramerateP1Text"] = "使用濾鏡編輯器添加 VFR→CFR 轉換濾鏡。直接壓制 VFR 可能隨著播放時間推進導致音畫不同步。",
            ["SrcInspect.AspectRatioP1Text"] = "無法補償非方形象素。繼續處理可能得到不符合預期的輸出寬高。若要修復，可用 ffmpeg 轉碼為 FFV1，並用 -aspect <目前 SAR> 保留目前 SAR。",
            ["SrcInspect.ColorMetadataP1Text"] = "播放器常在缺少色彩矩陣、傳輸特性或原色色系資訊時回退到 BT.709，但實際存在多組有效取值，且只有一組與源文件匹配。",
            ["SrcInspect.ChromaSubsamplingP1Text"] = "色度採樣位置錯誤可能讓彩色邊緣變糊，或偏離物體邊界。不同於 AVC 與 HEVC，AV1 只支援有限的色度採樣位置。"
        }
    };

    static UILangProvider()
    {
        AddFrench();
        AddSpanish();
        AddJapanese();
        AddRussian();
        AddGerman();
        AddKorean();
        AddPortuguese();
    }

    private static void AddFrench() => Data["fr"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "Importer/remplacer outils",
        ["Cards.SourceValidation"] = "Validation source vidéo",
        ["Cards.QueueSourceFilter"] = "Filtre file source",
        ["Cards.QueueSourceFilterSubtitle"] = "Assure la cohérence",
        ["Cards.ConcatSourceFilter"] = "Filtre concaténation",
        ["Cards.ConcatSourceFilterSubtitle"] = "Assure la cohérence concat",
        ["Cards.SrcIncompatOrCorrupted"] = "Incompatible / corrompu (rouge)",
        ["Cards.SrcQualityIssues"] = "Problèmes qualité (orange)",
        ["Cards.EncPrerequisites"] = "Prérequis d'encodage",
        ["Cards.EncHardware"] = "Matériel",
        ["Cards.EncSoftware"] = "Logiciel",
        ["Cards.BestPractices"] = "Bonnes pratiques",
        ["Cards.BestHardware"] = "Matériel (auto-test)",
        ["Cards.BestSoftware"] = "Logiciel (auto-test)",
        ["Cards.BestPracticesSubtitle"] = "Conseil — non bloquant",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "Usage & conformité",
        ["Buttons.Settings"] = "Réglages",
        ["Buttons.OneClickScriptGen"] = "Générer AVS/VS scripts",
        ["Buttons.FilterScribe"] = "Éditeur filtres",
        ["Buttons.ShowRawJSON"] = "Afficher JSON brut",
        ["Buttons.AnalyzeSrcVideo"] = "Analyser source",
        ["Buttons.Fork"] = "Fork",
        ["Buttons.RunSample"] = "Échant. clip",
        ["Buttons.QueueEditor"] = "Éditeur de file d'attente",
        ["Buttons.RepartEditor"] = "Ouvrir l'éditeur de répartition",
        ["Buttons.StartEncode"] = "Lancer enc.",
        ["Errors.ForkSnapshotLoadTitle"] = "Erreur d’état du fork",
        ["Errors.ForkSnapshotLoadMessage"] = "L’instance forkée n’a pas pu restaurer son état et va se fermer.\n\nDétails : {0}",
        ["RawAnalysis.DeleteTempTitle"] = "Supprimer le fichier temp",
        ["RawAnalysis.DeleteTempMessage"] = "Le JSON d’analyse a été enregistré dans :\n{0}\n\nAnnuler : le conserver\nConfirmer : le supprimer",
        ["Editor.WaitMessage"] = "Enregistrez les modifications dans l'éditeur, puis confirmez pour continuer.",
        ["EncInspect.InfoTitle"] = "Détails préchecks encodeur",
        ["EncInspect.InfoMsg"] = "Aucun problème précheck encodeur.",
        ["EncInspect.P1Title"] = "Contrôle batterie",
        ["EncInspect.P1Text"] = "Détecte via SystemInformation.PowerStatus si le PC est sur batterie pour réduire l'usure, éviter les arrêts et prévenir la baisse de qualité due à la limitation d'énergie.",
        ["EncInspect.P2Title"] = "Espace disque",
        ["EncInspect.P2Text"] = "Compare espace dispo. à taille source × 1,5 (repli : 1 Gio). Vérifie assez d'espace pour sortie d'encodage.",
        ["EncInspect.P3Title"] = "Droit écriture",
        ["EncInspect.P3Text"] = "Vérifie l'accès écriture au dossier sortie en listant les fichiers. Évite échecs d'encodage par permissions.",
        ["EncInspect.P4Title"] = "Écrasement",
        ["EncInspect.P4Text"] = "Vérifie si fichier sortie existe et rend l'écrasement plus difficile pour éviter perte accidentelle de données.",
        ["EncInspect.P5Title"] = "Plugin L-SMASH (Avs2Yuv)",
        ["EncInspect.P5Text"] = "Vérifie présence LSMASHSource.dll sous C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (pas libvslsmashsource.dll) pour lire images source.",
        ["EncInspect.P6Title"] = "Contrôle charge CPU NUMA",
        ["EncInspect.P6Text"] = "Vérifie que le noeud NUMA choisi pour l'encodeur a une faible charge CPU récente. Charge élevée = indicative, ne bloque pas.",


        ["Section.SelectUpstream"] = "1. Choisir outil amont",
        ["Section.SelectEncoder"] = "2. Choisir encodeur",
        ["Section.SelectDependencies"] = "3. Choisir dépendances",
        ["Section.ImportSrc"] = "4. Importer/créer source",
        ["Section.SelectAnalytics"] = "5. Choisir analyseur vidéo · Lancer l'analyse",
        ["Section.EncodingConfigs"] = "6. Configurations d'encodage",
        ["Section.StartEncoding"] = "7. Démarrer encodage",

        ["Import.NoSelection"] = "Aucune sélection",
        ["Import.VersionDetectTimeoutTitle"] = "Échec de l'import d'outil",
        ["Import.VersionDetectTimeoutMessage"] = "L'import a été rejeté car {0} n'a pas renvoyé d'informations de version sous 3 secondes.",
        ["Import.VersionDetectCrashTitle"] = "Échec de l'import d'outil",
        ["Import.VersionDetectCrashMessage"] = "L'import a été rejeté car {0} s'est terminé anormalement avec le code de sortie 0x{1}.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "L'import a été rejeté car {0} a planté avec 0xC000001D (instruction illégale). Ce fichier exige un jeu d'instructions non pris en charge par cette machine (par exemple une version AVX-512 de x265). Veuillez importer une version compatible avec cette machine.",

        // ItemCard separator
        ["ItemCard.Separator"] = " : ",

        // Tool card captions
        ["ToolField.Version"] = "Version",
        ["ToolField.Name"] = "Nom",
        ["ToolField.Mode"] = "Mode",
        ["ToolField.FileName"] = "Nom fichier",
        ["ToolField.NumaNodes"] = "Affinité NUMA", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "Threads", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "Valeur",
        ["ToolField.Strategy"] = "Stratégie",
        ["ToolField.MaxKeyframeGap"] = "Écart keyframe max",
        ["ToolField.OtherCustomParams"] = "Autres params",

        ["Tool.Source.VideoSrc"] = "▷ Source vidéo",
        ["Tool.Source.AviSynth"] = $"Source {LangProviderBase.AviSynth} .avs",
        ["Tool.Source.VapourSynth"] = $"Source {LangProviderBase.VapourSynth} .vpy",
        ["Tool.Source.Svfi"] = "Source SVFI .ini",
        ["Tool.Source.AviSynthQueue"] = $"📁 File d'attente {LangProviderBase.AVS}",
        ["Tool.Source.VapourSynthQueue"] = $"📁 File d'attente {LangProviderBase.VS}",
        ["Tool.Source.SvfiQueue"] = "📁 File d'attente SVFI",

        ["Tool.Enc.OutputSetting"] = "Nom/Chemin fichier sortie",
        ["Tool.Enc.Parallelism"] = "Parallélisme",
        ["Tool.Enc.EncParams"] = "Réglages encodeur",
        ["Tool.Enc.MuxTracks"] = "Ajouter sous-titres",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "Faut-il exécuter le filtrage pondéré ?",
        ["SourceQueue.FilterModeMessage"] = "Veuillez choisir selon la structure de la file d'attente\n\nAnnuler : exclure les intros BDMV/M3U et les bandes-annonces par vote pondéré\nConfirmer : sources de durée similaire, aucun filtrage nécessaire\nUne comparaison d'exclusion du premier flux sera exécutée pour garantir la cohérence du format\n\nPour les BDMV, utilisez BDInfo/ChapterTool pour gérer les épisodes sous ou sur-segmentés",
        ["SourceQueue.ImportTitle"] = "Import de la file de sources vidéo",
        ["SourceQueue.ImportPrompt"] = "Importer la playlist Blu-Ray ?\n\nAnnuler : sélectionner directement plusieurs fichiers source vidéo, les fichiers choisis seront ajoutés à la file dans l'ordre sélectionné.\nConfirmer : cibler le dossier PLAYLIST (.mpls/ifo/xpl), le système ajoutera les fichiers médias référencés (m2ts) dans la file dans l'ordre de la playlist.\n\nSi vous n'êtes pas sûr du cluster à sélectionner, utilisez le mode Repart ou un aperçu du lecteur pour confirmer",
        ["SourceQueue.SelectPlaylistFolder"] = "Sélectionner le dossier PLAYLIST BDMV",
        ["SourceQueue.SelectFilesTitle"] = "Sélectionner des fichiers source vidéo",
        ["SourceQueue.ImportScanFailed"] = "Aucune playlist MPLS exploitable trouvée dans : {0}",
        ["SourceQueue.ChapterImportFailed"] = "Échec de la lecture des chapitres de : {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "La playlist n'a pas résolu un fichier source vidéo existant. Vérifiez que les fichiers médias (m2ts) référencés par la playlist sont présents",
        ["SourceQueue.DuplicateMediaWarning"] = "Les titres DVD sélectionnés référencent le même fichier média : {0}. Les importer ensemble dupliquerait ce fichier média et rendrait les positions des chapitres peu fiables. Veuillez sélectionner un seul titre par fichier média et réessayer.",

        ["SourceConcat.SelectFilesTitle"] = "Sélectionner les fichiers vidéo à concaténer",
        ["SourceConcat.ImportTitle"] = "Import de la source concat",
        ["SourceConcat.ImportPrompt"] = "Importer la playlist Blu-Ray ?\n\nAnnuler : sélectionner directement plusieurs fichiers source vidéo, les fichiers choisis seront ajoutés au concat dans l'ordre sélectionné.\nConfirmer : cibler le dossier PLAYLIST (.mpls/ifo/xpl), le système ajoutera les fichiers médias référencés (m2ts) au concat dans l'ordre de la playlist.\n\nSi vous n'êtes pas sûr du cluster à sélectionner, utilisez le mode Repart ou un aperçu du lecteur pour confirmer",
        ["SourceConcat.SelectPlaylistFolder"] = "Sélectionner le dossier PLAYLIST BDMV",
        ["SourceConcat.ImportScanFailed"] = "Aucune playlist MPLS exploitable trouvée dans : {0}",
        ["SourceConcat.ChapterImportFailed"] = "Échec de la lecture des chapitres de : {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "La playlist n'a pas résolu un fichier source vidéo existant. Vérifiez que les fichiers médias (m2ts) référencés par la playlist sont présents",
        ["SourceConcat.DuplicateMediaWarning"] = "Les titres DVD sélectionnés référencent le même fichier média : {0}. Les importer ensemble dupliquerait ce fichier média et rendrait les positions des chapitres peu fiables. Veuillez sélectionner un seul titre par fichier média et réessayer.",
        ["SourceConcat.OrderingTitle"] = "Ordre concat",
        ["SourceConcat.RestoreOriginalQueue"] = "Annuler tous les changements",
        ["SourceConcat.ExtensionMismatch"] = "L'import concat exige que tous les fichiers aient la même extension.\n\nAttendue : {0}\nFichiers incompatibles :\n{1}",
        ["SourceConcat.Analyzed"] = "Analyse concat terminée. {0} fichier(s) compatibles.\n\nTous les sous-titres et fichiers de polices seront supprimés, l'étape 6 permet d'ajouter des sous-titres.",
        ["SourceConcat.IncompatibleVideo"] = "La source concat #{0} diffère de la première source vidéo.\nAttendu : {1}\nActuel : {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "La source concat #{0} a une fréquence d'images différente de la première source vidéo.\nAttendu : {1}\nActuel : {2}",
        ["SourceConcat.ResolutionMismatch"] = "La source concat #{0} a une résolution différente de la première source vidéo.\nAttendu : {1}\nActuel : {2}",
        ["SourceConcat.VariableFrameRate"] = "Le mode concat ne peut pas utiliser directement une cadence variable (VFR). Veuillez ajouter un filtre de réparation VFR→CFR dans Filter Scribe.",

        // Dialogs
        ["Dialog.SelectTitle"] = "Choisir {0}",
        ["Dialog.ReplaceTitle"] = "Remplacer {0}",
        ["Dialog.Filter.All"] = "Tous les fichiers (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "Exécutables (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "Import automatique d'outils",
        ["AutoImport.FoundMessage"] = "Fichiers exécutables vérifiés trouvés. Les importer maintenant ?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "Aucun outil importable n'a été détecté dans le dossier de l'application. Pour revérifier plus tard, activez Réglages → Mode initial → Importer outils au prochain démarrage.",
        ["AutoImport.Avx512Supported"] = "Cette machine prend probablement en charge le jeu d'instructions AVX-512. La version de x265 optimisée pour AVX-512 pourrait être compatible.\n\nVous pouvez essayer d'importer manuellement le fichier x265-...-avx512.exe inclus",
        ["AutoImport.Avx512Unsupported"] = "Cette machine ne prend PAS en charge le jeu d'instructions AVX-512.\n\nVous pouvez tout de même essayer d'importer manuellement le fichier x265-...-avx512.exe inclus",
        ["AutoImport.X265ManualImportRequired"] = "x265 a été détecté mais a planté au démarrage (code de sortie 0xC000001D, instruction illégale) — typiquement une version AVX-512 exécutée sur une machine sans AVX-512. Comme la version compilée de x265 ne peut pas être déterminée à partir du nom de fichier, elle n'a PAS été importée automatiquement et aucune autre version n'a été substituée. Veuillez importer manuellement une version AVX2.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "Import ne correspond pas à {0}",
        ["ConfirmProvider.ProceedToRun"] = "Exécuter {0} pour obtenir sa version ?",
        ["ConfirmProvider.WrongTool"] = "Importer {0} comme {1} ?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "Un programme amont importé",
        ["Checklist.Tools.Downstream"] = "Un programme aval importé",
        ["Checklist.Tools.Analysis"] = "Un analyseur importé",
        ["Checklist.Tools.UpstreamPicked"] = "Sélectionner un amont",
        ["Checklist.Tools.DownstreamPicked"] = "Sélectionner un aval",
        ["Checklist.Tools.AnalysisPicked"] = "Sélectionner un analyseur",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "Analyse source terminée",
        ["Checklist.Tools.DependenciesPicked"] = "Sélectionner dépendance",
        ["Checklist.Tools.VideoSourcePicked"] = "Sélectionner la source vidéo ou la file d'attente",
        ["Checklist.Tools.ScriptSourcePicked"] = "Sélectionner un script source (amont VS/AVS/SVFI)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "Métadonnées et SEI lisibles",
        ["Checklist.Source1.Progressive"] = "Image progressive / non entrelacée",
        ["Checklist.Source1.BitDepth"] = "Profondeur < 12 bits (8 ou 10, SVT-AV1)",
        ["Checklist.Source1.BitDepth2"] = "Profondeur < 16 bits",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "Cadence constante / non variable",
        ["Checklist.Source2.AspectRatio"] = "Pixels carrés / SAR 1:1",
        ["Checklist.Source2.ColorMetadata"] = "Matrice/transfert/primaires métadonnées normales",
        ["Checklist.Source2.ChromaSubsampling"] = "Aucun sous-échant. chroma ni ←/↖ orient. (SVT-AV1)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "Pas sur batterie",
        ["Checklist.Enc1.DiskSpace"] = "Espace disque suffisant",
        ["Checklist.Enc1.NumaCpuLoad"] = "Charge CPU NUMA faible",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "Nom sortie valide OS",
        ["Checklist.Enc2.FTPFilename"] = "Nom sortie possiblement valide FTP",
        ["Checklist.Enc2.WritePermission"] = "Droit écriture dossier sortie",
        ["Checklist.Enc2.Overwrite"] = "La sortie n'écrase rien",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll dans AviSynth+ (Avs2Yuv)",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "Éviter lien disque lent (USB2, Bluetooth, etc.)",
        ["Checklist.Best1.DiskThrashing"] = "Éviter lecture/écriture sur même HDD",
        ["Checklist.Best1.BiosDriver"] = "BIOS, chipset et firmware disque à jour",
        ["Checklist.Best1.Temperature"] = "°C (°F) : SSD/RAM <75 (167), HDD <55 (131)",
        ["Checklist.Best1.SMR"] = "Ne pas écrire sur HDD SMR",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "Encodeur à jour",
        ["Checklist.Best2.FAT32"] = "Ne pas écrire sur FAT32",
        ["Checklist.Best2.DiskCompression"] = "Compression disque désactivée en sortie",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "Le JSON ffprobe est vide.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Les dimensions de résolution doivent être positives.",
        ["FFProbeJsonUpdate.RootNotObject"] = "La racine du JSON ffprobe n'est pas un objet.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "Aucun flux vidéo trouvé dans le JSON ffprobe.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs ne prend pas en charge l'échantillonnage; bouton Échantillon désactivé.",
        ["Hint.AnalyzeRunConditionDuration"] = "L'analyse commence dès l'importation de la source (≈70～100 ms/src, le mode Repart est plus lent)",
        ["Hint.NumaCpuCheckTrigger"] = "La charge CPU du noeud NUMA se met à jour au clic souris ou à la saisie clavier.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg est facultatif, mais nécessaire pour l'aperçu des images vidéo et le multiplexage automatique MKV",
        ["Warn.SourceCheck"] = "Échec de la vérification de la source",

        ["ScriptQueueImport.RejectedPrefix"] = "Import rejeté : {0} nom(s) de base sans correspondance, {1} chemin(s) incorrect(s).",
        ["ScriptQueueImport.DetailsHeader"] = "Détails :",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — aucune source vidéo correspondante via le nom de base",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — aucun fichier de script correspondant via le nom de base",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — format de script non reconnu, impossible de vérifier le chemin source",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — pointe vers \"{1}\", attendu \"{2}\"",
        ["ScriptQueueImport.MoreCount"] = "...et {0} de plus.",
        ["ScriptQueueImport.CountMismatchTitle"] = "Nombre de scripts différent",
        ["ScriptQueueImport.MissingSummary"] = "{0} sur {1} scripts manquants pour l'amont choisi.",
        ["ScriptQueueImport.MissingLabel"] = "Manquants :",
        ["ScriptQueueImport.SourceMismatchTitle"] = "Source script différente",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} script(s) font référence à une autre source vidéo.",
        ["Hint.QueueRouteSampleClipDisabled"] = "Les modes file d'attente/concaténation de source vidéo ne prennent pas en charge l'échantillonnage; bouton Échantillon désactivé.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs ne prend pas en charge la génération de scripts; le Scribe de filtres est désactivé.",
        ["Hint.MinDurationFilter"] = "Filtrer durée min. (s) :",
        ["Hint.DurationFilterAllFiltered"] = "Toutes les vidéos filtrées par le filtre de durée.",
        ["Hint.DurationFilterCount"] = "{0} sur {1} vidéos filtrées.",

        // Heatmap
        ["Heatmap.Cold"] = "Froid",
        ["Heatmap.Hot"] = "Chaud",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "Analyse source terminée.",
        ["SrcAnalysis.RunAfterReplace"] = "Lancer l'analyse source maintenant ?",
        ["SrcAnalysis.Copied"] = "JSON ffprobe brut copié.",

        ["ScriptGen.RunAfterReplace"] = "Générer scripts AVS et VPY maintenant ?",
        ["ScriptGen.ScriptsSaved"] = "Scripts sauvegardés :\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "Contrôle source",
        ["SrcInspect.InfoMsg"] = "Aucun problème source évident.",
        ["SrcInspect.ErrorTitle"] = "Problèmes source graves",
        ["SrcInspect.WarnTitle"] = "Problèmes source moyens",
        ["SrcInspect.MetadataP1Text"] = "Métadonnées source illisibles. Fichier corrompu ou non vidéo ; l'outil utilise les métadonnées pour des paramètres sûrs, encodage impossible.",
        ["SrcInspect.ProgressiveP1Text"] = "Impossible d'analyser les motifs inter-images pour IVTC. Voir https://iavoe.github.io/deint-ivtc-web-tutorial/HTML.",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 ne supporte pas 12 bits. Si non sélectionné, c'est un avertissement et ne désactive pas le bouton Démarrer encodage.",
        ["SrcInspect.FramerateP1Text"] = "Utilisez l'éditeur de filtres pour ajouter filtre VFR→CFR. Encoder du VFR peut désynchroniser audio/vidéo.",
        ["SrcInspect.AspectRatioP1Text"] = "Impossible de compenser pixels non carrés. Dimensions inattendues possibles. Corrigez par transcodage FFV1 avec ffmpeg -aspect <SAR-actuel>.",
        ["SrcInspect.ColorMetadataP1Text"] = "Les lecteurs replient souvent sur BT.709 si les métadonnées de matrice, transfert ou primaires sont absentes, mais plusieurs valeurs existent et un seul ensemble est correct.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "Emplacement chroma incorrect peut flouter ou décaler les contours. Contrairement à AVC/HEVC, AV1 ne supporte qu'un ensemble limité d'emplacements chroma."
    };
    private static void AddSpanish() => Data["es"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "Importar/reemplazar herramientas",
        ["Cards.SourceValidation"] = "Validación de vídeo fuente",
        ["Cards.QueueSourceFilter"] = "Filtro cola fuente",
        ["Cards.QueueSourceFilterSubtitle"] = "Garantiza la cola",
        ["Cards.ConcatSourceFilter"] = "Filtro concatenación",
        ["Cards.ConcatSourceFilterSubtitle"] = "Garantiza la concatenación",
        ["Cards.SrcIncompatOrCorrupted"] = "Incompatible / corrupto (rojo)",
        ["Cards.SrcQualityIssues"] = "Problemas de calidad (naranja)",
        ["Cards.EncPrerequisites"] = "Requisitos de codificación",
        ["Cards.EncHardware"] = "Hardware",
        ["Cards.EncSoftware"] = "Software",
        ["Cards.BestPractices"] = "Buenas prácticas",
        ["Cards.BestHardware"] = "Hardware (autocomprobación)",
        ["Cards.BestSoftware"] = "Software (autocomprobación)",
        ["Cards.BestPracticesSubtitle"] = "Aviso — no bloquea",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "Uso y cumplimiento",
        ["Buttons.Settings"] = "Ajustes",
        ["Buttons.OneClickScriptGen"] = "Generar AVS/VS scripts",
        ["Buttons.FilterScribe"] = "Editor de filtros",
        ["Buttons.ShowRawJSON"] = "Mostrar JSON bruto",
        ["Buttons.AnalyzeSrcVideo"] = "Analizar fuente",
        ["Buttons.Fork"] = "Bifurcar",
        ["Buttons.RunSample"] = "Muestra clip",
        ["Buttons.QueueEditor"] = "Editor de cola de espera",
        ["Buttons.RepartEditor"] = "Abrir el editor de repartición",
        ["Buttons.StartEncode"] = "Iniciar cod.",
        ["Errors.ForkSnapshotLoadTitle"] = "Error de estado del fork",
        ["Errors.ForkSnapshotLoadMessage"] = "La instancia bifurcada no pudo restaurar su estado y se cerrará.\n\nDetalles: {0}",
        ["RawAnalysis.DeleteTempTitle"] = "Eliminar archivo temporal",
        ["RawAnalysis.DeleteTempMessage"] = "El JSON de análisis se guardó en:\n{0}\n\nCancelar: conservarlo\nConfirmar: eliminarlo",
        ["Editor.WaitMessage"] = "Guarda los cambios en el editor y confirma para continuar.",
        ["EncInspect.InfoTitle"] = "Detalles precheck codificador",
        ["EncInspect.InfoMsg"] = "Sin problemas de precheck.",
        ["EncInspect.P1Title"] = "Comprob. batería",
        ["EncInspect.P1Text"] = "Detecta mediante SystemInformation.PowerStatus si el PC funciona con batería para reducir desgaste, evitar apagados y pérdidas de calidad por limitación de energía.",
        ["EncInspect.P2Title"] = "Comp. esp. disco",
        ["EncInspect.P2Text"] = "Compara espacio disco disponible con tamaño fuente × 1,5 (reserva: 1 GiB). Garantiza espacio suficiente para salida.",
        ["EncInspect.P3Title"] = "Permiso escritura",
        ["EncInspect.P3Text"] = "Comprueba acceso escritura a carpeta salida listando archivos. Evita fallos de codificación por permisos.",
        ["EncInspect.P4Title"] = "Sobrescritura",
        ["EncInspect.P4Text"] = "Comprueba si archivo salida existe y dificulta iniciar sobrescritura para evitar pérdida accidental de datos.",
        ["EncInspect.P5Title"] = "Complemento L-SMASH (Avs2Yuv)",
        ["EncInspect.P5Text"] = "Comprueba si LSMASHSource.dll existe en C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (no libvslsmashsource.dll) para leer fotogramas fuente.",
        ["EncInspect.P6Title"] = "Carga CPU nodo NUMA",
        ["EncInspect.P6Text"] = "Comprueba si el nodo NUMA seleccionado tiene baja carga CPU reciente. Carga alta solo informativa, no bloquea.",


        ["Section.SelectUpstream"] = "1. Elegir herramienta aguas arriba",
        ["Section.SelectEncoder"] = "2. Elegir codificador",
        ["Section.SelectDependencies"] = "3. Elegir dependencias",
        ["Section.ImportSrc"] = "4. Importar/crear fuente",
        ["Section.SelectAnalytics"] = "5. Elegir analizador · Ejecutar análisis",
        ["Section.EncodingConfigs"] = "6. Configuración de codificación",
        ["Section.StartEncoding"] = "7. Iniciar codificación",

        ["Import.NoSelection"] = "Sin selección",
        ["Import.VersionDetectTimeoutTitle"] = "Error al importar herramienta",
        ["Import.VersionDetectTimeoutMessage"] = "Se rechazó la importación porque {0} no devolvió información de versión en 3 segundos.",
        ["Import.VersionDetectCrashTitle"] = "Error al importar herramienta",
        ["Import.VersionDetectCrashMessage"] = "Se rechazó la importación porque {0} terminó de forma anormal con el código de salida 0x{1}.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "Se rechazó la importación porque {0} falló con 0xC000001D (instrucción ilegal). Este ejecutable requiere un conjunto de instrucciones no compatible con esta máquina (por ejemplo, una versión AVX-512 de x265). Importe una versión compatible con esta máquina.",

        // ItemCard separator
        ["ItemCard.Separator"] = ": ",

        // Tool card captions
        ["ToolField.Version"] = "Versión",
        ["ToolField.Name"] = "Nombre",
        ["ToolField.Mode"] = "Modo",
        ["ToolField.FileName"] = "Archivo",
        ["ToolField.NumaNodes"] = "Afinidad NUMA", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "Hilos", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "Valor",
        ["ToolField.Strategy"] = "Estrategia",
        ["ToolField.MaxKeyframeGap"] = "Máx. intervalo keyframe",
        ["ToolField.OtherCustomParams"] = "Otros parámetros",

        ["Tool.Source.VideoSrc"] = "▷ Fuente de vídeo",
        ["Tool.Source.AviSynth"] = $"Fuente {LangProviderBase.AviSynth} .avs",
        ["Tool.Source.VapourSynth"] = $"Fuente {LangProviderBase.VapourSynth} .vpy",
        ["Tool.Source.Svfi"] = "Fuente SVFI .ini",
        ["Tool.Source.AviSynthQueue"] = $"📁 Cola {LangProviderBase.AVS}",
        ["Tool.Source.VapourSynthQueue"] = $"📁 Cola {LangProviderBase.VS}",
        ["Tool.Source.SvfiQueue"] = "📁 Cola SVFI",

        ["Tool.Enc.OutputSetting"] = "Nom. y ruta archivo salida",
        ["Tool.Enc.Parallelism"] = "Paralelismo",
        ["Tool.Enc.EncParams"] = "Ajustes del codificador",
        ["Tool.Enc.MuxTracks"] = "Añadir subtítulos",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "¿Ejecutar el filtrado ponderado de la cola?",
        ["SourceQueue.FilterModeMessage"] = "Por favor, elija según la estructura de la cola\n\nCancelar: excluir intros BDMV/M3U y tráileres por voto ponderado\nConfirmar: fuentes de duración similar, sin necesidad de filtrado\nSe ejecutará una comparación de exclusión del primer flujo para garantizar la coherencia del formato\n\nPara BDMV, use BDInfo/ChapterTool para manejar episodios subsegmentados o sobresegmentados",
        ["SourceQueue.ImportTitle"] = "Importación de cola de fuentes de vídeo",
        ["SourceQueue.ImportPrompt"] = "¿Importar lista Blu-Ray?\n\nCancelar: seleccionar directamente varios archivos fuente de video, y los archivos elegidos se añadirán a la cola en el orden seleccionado.\nConfirmar: ubicar carpeta PLAYLIST (.mpls/ifo/xpl), el sistema añadirá los archivos multimedia referenciados (m2ts) a la cola en el orden de la lista.\n\nSi no está seguro de qué clúster seleccionar, use el modo Repart o una vista previa del reproductor para confirmar",
        ["SourceQueue.SelectPlaylistFolder"] = "Seleccionar carpeta PLAYLIST de BDMV",
        ["SourceQueue.SelectFilesTitle"] = "Seleccionar archivos fuente de video",
        ["SourceQueue.ImportScanFailed"] = "No se encontraron listas MPLS utilizables en: {0}",
        ["SourceQueue.ChapterImportFailed"] = "Error al leer capítulos de: {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "La lista no resolvió un archivo de video fuente existente. Asegúrese de que los archivos multimedia (m2ts) referenciados por la lista estén presentes",
        ["SourceQueue.DuplicateMediaWarning"] = "Los títulos DVD seleccionados referencian el mismo archivo multimedia: {0}. Importarlos juntos duplicaría ese archivo multimedia y haría poco fiables las posiciones de los capítulos. Seleccione un solo título por archivo multimedia e inténtelo de nuevo.",

        ["SourceConcat.SelectFilesTitle"] = "Seleccionar archivos de vídeo para concatenar",
        ["SourceConcat.ImportTitle"] = "Importación de fuente concat",
        ["SourceConcat.ImportPrompt"] = "¿Importar lista Blu-Ray?\n\nCancelar: seleccionar directamente varios archivos fuente de video, y los archivos elegidos se añadirán al concat en el orden seleccionado.\nConfirmar: ubicar carpeta PLAYLIST (.mpls/ifo/xpl), el sistema añadirá los archivos multimedia referenciados (m2ts) al concat en el orden de la lista.\n\nSi no está seguro de qué clúster seleccionar, use el modo Repart o una vista previa del reproductor para confirmar",
        ["SourceConcat.SelectPlaylistFolder"] = "Seleccionar carpeta PLAYLIST de BDMV",
        ["SourceConcat.ImportScanFailed"] = "No se encontraron listas MPLS utilizables en: {0}",
        ["SourceConcat.ChapterImportFailed"] = "Error al leer capítulos de: {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "La lista no resolvió un archivo de video fuente existente. Asegúrese de que los archivos multimedia (m2ts) referenciados por la lista estén presentes",
        ["SourceConcat.DuplicateMediaWarning"] = "Los títulos DVD seleccionados referencian el mismo archivo multimedia: {0}. Importarlos juntos duplicaría ese archivo multimedia y haría poco fiables las posiciones de los capítulos. Seleccione un solo título por archivo multimedia e inténtelo de nuevo.",
        ["SourceConcat.OrderingTitle"] = "Orden concat",
        ["SourceConcat.RestoreOriginalQueue"] = "Deshacer todos los cambios",
        ["SourceConcat.ExtensionMismatch"] = "La importación concat requiere que todos los archivos tengan la misma extensión.\n\nEsperada: {0}\nArchivos no coincidentes:\n{1}",
        ["SourceConcat.Analyzed"] = "Análisis concat completado. {0} archivo(s) compatibles.\n\nSe eliminarán todos los subtítulos y archivos de fuentes, el paso 6 permite añadir subtítulos.",
        ["SourceConcat.IncompatibleVideo"] = "La fuente concat #{0} difiere de la primera fuente de vídeo.\nEsperado: {1}\nActual: {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "La fuente concat #{0} tiene una velocidad de fotogramas distinta de la primera fuente de vídeo.\nEsperado: {1}\nActual: {2}",
        ["SourceConcat.ResolutionMismatch"] = "La fuente concat #{0} tiene una resolución distinta de la primera fuente de vídeo.\nEsperado: {1}\nActual: {2}",
        ["SourceConcat.VariableFrameRate"] = "El modo concat no puede usar directamente velocidad de fotogramas variable (VFR). Añade un filtro de reparación VFR→CFR en Filter Scribe.",

        // Dialogs
        ["Dialog.SelectTitle"] = "Elegir {0}",
        ["Dialog.ReplaceTitle"] = "Reemplazar {0}",
        ["Dialog.Filter.All"] = "Todos los archivos (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "Ejecutables (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "Importación automática",
        ["AutoImport.FoundMessage"] = "Se encontraron estos ejecutables verificados. ¿Importarlos ahora?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "No se detectaron herramientas importables en la carpeta de la aplicación. Para revisar de nuevo, active Ajustes → Modo inicial → Auto-importar herramientas al inicio.",
        ["AutoImport.Avx512Supported"] = "Es probable que este equipo admita el conjunto de instrucciones AVX-512. La compilación de x265 optimizada para AVX-512 podría ser compatible.\n\nPuedes intentar importar manualmente el archivo x265-...-avx512.exe incluido",
        ["AutoImport.Avx512Unsupported"] = "Este equipo NO admite el conjunto de instrucciones AVX-512.\n\nAún puedes intentar importar manualmente el archivo x265-...-avx512.exe incluido",
        ["AutoImport.X265ManualImportRequired"] = "Se detectó x265 pero falló al iniciarse (código de salida 0xC000001D, instrucción ilegal), normalmente una versión AVX-512 ejecutándose en una máquina sin AVX-512. Como la versión compilada de x265 no puede determinarse a partir del nombre del archivo, NO se importó automáticamente ni se sustituyó por otra versión. Importe manualmente una versión AVX2.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "Importación no coincide con {0}",
        ["ConfirmProvider.ProceedToRun"] = "¿Ejecutar {0} para obtener versión?",
        ["ConfirmProvider.WrongTool"] = "¿Importar {0} como {1}?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "Un programa aguas arriba importado",
        ["Checklist.Tools.Downstream"] = "Un programa aguas abajo importado",
        ["Checklist.Tools.Analysis"] = "Un analizador importado",
        ["Checklist.Tools.UpstreamPicked"] = "Seleccionar aguas arriba",
        ["Checklist.Tools.DownstreamPicked"] = "Seleccionar aguas abajo",
        ["Checklist.Tools.AnalysisPicked"] = "Seleccionar analizador",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "Análisis de fuente completo",
        ["Checklist.Tools.DependenciesPicked"] = "Seleccionar dependencia",
        ["Checklist.Tools.VideoSourcePicked"] = "Seleccionar fuente de video o cola",
        ["Checklist.Tools.ScriptSourcePicked"] = "Seleccionar script fuente (upstream VS/AVS/SVFI)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "Metadatos y SEI legibles",
        ["Checklist.Source1.Progressive"] = "Fotogramas progresivos / no entrelazado",
        ["Checklist.Source1.BitDepth"] = "Profundidad de bits inferior a 12 (SVT-AV1)",
        ["Checklist.Source1.BitDepth2"] = "Profundidad de bits inferior a 16",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "FPS constante / no variable",
        ["Checklist.Source2.AspectRatio"] = "Píxel cuadrado / SAR 1:1",
        ["Checklist.Source2.ColorMetadata"] = "Matriz/transferencia/primarios metados normales",
        ["Checklist.Source2.ChromaSubsampling"] = "Sin submuestreo chroma o hacia ←/↖ (SVT-AV1)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "No en batería",
        ["Checklist.Enc1.DiskSpace"] = "Espacio suficiente",
        ["Checklist.Enc1.NumaCpuLoad"] = "Carga NUMA baja",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "Nombre válido para el SO",
        ["Checklist.Enc2.FTPFilename"] = "Nombre posiblemente válido para FTP",
        ["Checklist.Enc2.WritePermission"] = "Permiso de escritura",
        ["Checklist.Enc2.Overwrite"] = "La salida no sobrescribe",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll en AviSynth+",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "Evitar conexión de disco lento (USB2, Bluetooth, etc.)",
        ["Checklist.Best1.DiskThrashing"] = "Evitar golpeteo de disco (L/E en el mismo HDD)",
        ["Checklist.Best1.BiosDriver"] = "Usar BIOS, chipset y firmware de disco más recientes",
        ["Checklist.Best1.Temperature"] = "°C (°F): SSD/RAM <75 (167), HDD <55 (131)",
        ["Checklist.Best1.SMR"] = "No escribir en un HDD SMR",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "Usar la versión más reciente del codificador",
        ["Checklist.Best2.FAT32"] = "No escribir en un volumen FAT32",
        ["Checklist.Best2.DiskCompression"] = "Carpeta de salida desactiva compresión de disco",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "El JSON de ffprobe está vacío.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Las dimensiones de resolución deben ser positivas.",
        ["FFProbeJsonUpdate.RootNotObject"] = "La raíz del JSON de ffprobe no es un objeto.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "No se encontró flujo de video en el JSON de ffprobe.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs no admite recorte de muestra; botón Muestra desactivado.",
        ["Hint.AnalyzeRunConditionDuration"] = "El análisis comienza tras la importación de la fuente (≈70～100 ms/fuente, el modo Repart tarda más)",
        ["Hint.NumaCpuCheckTrigger"] = "El uso de CPU del nodo NUMA se actualiza con clic de ratón o entrada de teclado.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg es opcional, pero se necesita para previsualizar fotogramas de video y el multiplexado automático MKV",
        ["Warn.SourceCheck"] = "Error en la comprobación de la fuente",

        ["ScriptQueueImport.RejectedPrefix"] = "Importación rechazada: {0} nombre(s) base sin coincidencia, {1} ruta(s) con discrepancia.",
        ["ScriptQueueImport.DetailsHeader"] = "Detalles:",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — no hay vídeo fuente que coincida por nombre base",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — no hay archivo de script que coincida por nombre base",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — formato de script no reconocido, no se puede verificar la ruta de origen",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — apunta a \"{1}\", se esperaba \"{2}\"",
        ["ScriptQueueImport.MoreCount"] = "...y {0} más.",
        ["ScriptQueueImport.CountMismatchTitle"] = "Número de scripts distinto",
        ["ScriptQueueImport.MissingSummary"] = "Faltan {0} de {1} scripts para el upstream elegido.",
        ["ScriptQueueImport.MissingLabel"] = "Faltan:",
        ["ScriptQueueImport.SourceMismatchTitle"] = "Fuente de script distinta",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} script(s) usan una fuente de vídeo distinta.",
        ["Hint.QueueRouteSampleClipDisabled"] = "Los modos cola/concat. de fuente de vídeo no admiten recorte de muestra; botón Muestra desactivado.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs no admite la generación de scripts; Scribe de filtros desactivado.",
        ["Hint.MinDurationFilter"] = "Filtro duración mín. (s):",
        ["Hint.DurationFilterAllFiltered"] = "Todos los videos filtrados por el filtro de duración.",
        ["Hint.DurationFilterCount"] = "{0} de {1} videos filtrados.",

        // Heatmap
        ["Heatmap.Cold"] = "Frío",
        ["Heatmap.Hot"] = "Caliente",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "Análisis de fuente completado.",
        ["SrcAnalysis.RunAfterReplace"] = "¿Ejecutar análisis de fuente ahora?",
        ["SrcAnalysis.Copied"] = "JSON ffprobe bruto copiado al portapapeles.",

        ["ScriptGen.RunAfterReplace"] = "¿Generar scripts AVS y VPY ahora?",
        ["ScriptGen.ScriptsSaved"] = "Scripts guardados:\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "Comprobación fuente",
        ["SrcInspect.InfoMsg"] = "No se hallaron problemas evidentes.",
        ["SrcInspect.ErrorTitle"] = "Problemas graves fuente",
        ["SrcInspect.WarnTitle"] = "Problemas medios fuente",
        ["SrcInspect.MetadataP1Text"] = "No se pueden leer metadatos fuente. Archivo corrupto o no vídeo; la herramienta usa metadatos para parámetros seguros, codificación no puede continuar.",
        ["SrcInspect.ProgressiveP1Text"] = "No puede inspeccionar patrones entre fotogramas para IVTC. Consulte https://iavoe.github.io/deint-ivtc-web-tutorial/HTML.",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 no admite vídeo 12 bits. Si no seleccionado, es advertencia y no desactiva botón Iniciar cod.",
        ["SrcInspect.FramerateP1Text"] = "Use editor filtros para añadir filtro VFR→CFR. Codificar VFR directamente puede desincronizar audio/video.",
        ["SrcInspect.AspectRatioP1Text"] = "No puede compensar píxeles no cuadrados. Dimensiones inesperadas posibles. Corrija transcodificando a FFV1 con ffmpeg -aspect <SAR-actual>.",
        ["SrcInspect.ColorMetadataP1Text"] = "Los reproductores suelen volver a BT.709 si faltan metadatos de matriz, transferencia o primarios; existen muchos valores válidos y solo un conjunto es correcto.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "Ubicación croma incorrecta puede difuminar o desplazar bordes. A diferencia de AVC/HEVC, AV1 solo admite ubicaciones croma limitadas."
    };
    private static void AddJapanese() => Data["ja"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "ツールの取込/置換",
        ["Cards.SourceValidation"] = "ソース動画検証",
        ["Cards.QueueSourceFilter"] = "ソースキュー絞込",
        ["Cards.QueueSourceFilterSubtitle"] = "キュー整合を維持",
        ["Cards.ConcatSourceFilter"] = "連結源絞込",
        ["Cards.ConcatSourceFilterSubtitle"] = "連結整合を維持",
        ["Cards.SrcIncompatOrCorrupted"] = "非互換 / 破損 (赤)",
        ["Cards.SrcQualityIssues"] = "品質問題 (橙)",
        ["Cards.EncPrerequisites"] = "エンコード前提",
        ["Cards.EncHardware"] = "ハードウェア",
        ["Cards.EncSoftware"] = "ソフトウェア",
        ["Cards.BestPractices"] = "推奨事項",
        ["Cards.BestHardware"] = "ハードウェア (自己チェック)",
        ["Cards.BestSoftware"] = "ソフトウェア (自己チェック)",
        ["Cards.BestPracticesSubtitle"] = "推奨事項 — ブロックしません",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "使用法と準拠",
        ["Buttons.Settings"] = "設定",
        ["Buttons.OneClickScriptGen"] = "AVS/VS スクリプト生成",
        ["Buttons.FilterScribe"] = "フィルタ編集",
        ["Buttons.ShowRawJSON"] = "生 JSON を表示",
        ["Buttons.AnalyzeSrcVideo"] = "ソース解析",
        ["Buttons.Fork"] = "フォーク",
        ["Buttons.RunSample"] = "クリップ試作",
        ["Buttons.QueueEditor"] = "キューエディター",
        ["Buttons.RepartEditor"] = "再分割エディターを開く",
        ["Buttons.StartEncode"] = "エンコード開始",
        ["Errors.ForkSnapshotLoadTitle"] = "フォーク状態エラー",
        ["Errors.ForkSnapshotLoadMessage"] = "フォークしたインスタンスの状態を復元できないため、終了します。\n\n詳細：{0}",
        ["RawAnalysis.DeleteTempTitle"] = "一時ファイルの削除",
        ["RawAnalysis.DeleteTempMessage"] = "分析 JSON は保存されました：\n{0}\n\nキャンセル：保持\n確認：削除",
        ["Editor.WaitMessage"] = "エディターで変更を保存してから、確認を押して続行してください。",
        ["EncInspect.InfoTitle"] = "エンコーダ事前チェック詳細",
        ["EncInspect.InfoMsg"] = "事前チェック問題はありません。",
        ["EncInspect.P1Title"] = "バッテリー駆動チェック",
        ["EncInspect.P1Text"] = "SystemInformation.PowerStatus により、コンピューターがバッテリー駆動中かどうかを検出します。バッテリー消耗の軽減、予期しないシャットダウンの防止、省電力スロットリングによる圧縮率や画質の低下回避に使います。",
        ["EncInspect.P2Title"] = "ディスク空き容量チェック",
        ["EncInspect.P2Text"] = "使用可能なディスク容量をソースファイルサイズ × 1.5（フォールバック：1 GiB）と比較し、エンコード出力に十分な空き容量があることを確認します。",
        ["EncInspect.P3Title"] = "書き込み権限チェック",
        ["EncInspect.P3Text"] = "ファイル一覧の取得を試みて出力ディレクトリへの書き込み権限を確認し、権限エラーによるエンコード失敗を防ぎます。",
        ["EncInspect.P4Title"] = "上書きチェック",
        ["EncInspect.P4Text"] = "出力ファイルが既に存在するかを確認し、誤ったデータ損失を防ぐため、上書き開始を動的に難しくします。",
        ["EncInspect.P5Title"] = "L-SMASH プラグインチェック (Avs2Yuv)",
        ["EncInspect.P5Text"] = "ソース動画フレームを読み込むため、C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ に LSMASHSource.dll が存在するかを確認します（libvslsmashsource.dll ではありません）。",
        ["EncInspect.P6Title"] = "NUMA ノード CPU 負荷チェック",
        ["EncInspect.P6Text"] = "現在エンコーダーに選択されている NUMA ノードの最近の CPU 負荷が低いかを確認します。高負荷は参考情報のみで、エンコードはブロックしません。",


        ["Section.SelectUpstream"] = "1. 上流ツール選択",
        ["Section.SelectEncoder"] = "2. エンコーダ選択",
        ["Section.SelectDependencies"] = "3. 依存ファイル選択",
        ["Section.ImportSrc"] = "4. ソース取込/作成",
        ["Section.SelectAnalytics"] = "5. 解析ツール選択 · 解析を実行",
        ["Section.EncodingConfigs"] = "6. エンコード設定",
        ["Section.StartEncoding"] = "7. エンコード開始",

        ["Import.NoSelection"] = "未選択",
        ["Import.VersionDetectTimeoutTitle"] = "ツール取込失敗",
        ["Import.VersionDetectTimeoutMessage"] = "{0} が 3 秒以内にバージョン情報を返さなかったため、取込を拒否しました。",
        ["Import.VersionDetectCrashTitle"] = "ツール取込失敗",
        ["Import.VersionDetectCrashMessage"] = "{0} が終了コード 0x{1} で異常終了したため、取込を拒否しました。",
        ["Import.VersionDetectIllegalInstructionMessage"] = "{0} が 0xC000001D（不正命令）でクラッシュしたため、取込を拒否しました。このファイルはこのマシンが対応していない命令セットを必要とします（例：AVX-512 ビルドの x265）。このマシンに適合するビルドを取込してください。",

        // ItemCard separator
        ["ItemCard.Separator"] = "：",

        // Tool card captions
        ["ToolField.Version"] = "バージョン",
        ["ToolField.Name"] = "名前",
        ["ToolField.Mode"] = "モード",
        ["ToolField.FileName"] = "ファイル名",
        ["ToolField.NumaNodes"] = "NUMA 親和性", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "スレッド", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "値",
        ["ToolField.Strategy"] = "戦略",
        ["ToolField.MaxKeyframeGap"] = "最大キーフレーム間隔",
        ["ToolField.OtherCustomParams"] = "その他のカスタムパラメータ",

        ["Tool.Source.VideoSrc"] = "▷ 動画ソース",
        ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs ソース",
        ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy ソース",
        ["Tool.Source.Svfi"] = "SVFI .ini ソース",
        ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS} スクリプトキュー",
        ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS} スクリプトキュー",
        ["Tool.Source.SvfiQueue"] = "📁 SVFI スクリプトキュー",

        ["Tool.Enc.OutputSetting"] = "出力ファイル名とパス",
        ["Tool.Enc.Parallelism"] = "並列スケジューリング",
        ["Tool.Enc.EncParams"] = "エンコード設定",
        ["Tool.Enc.MuxTracks"] = "字幕を追加",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "キューの重み付きフィルタを実行しますか？",
        ["SourceQueue.FilterModeMessage"] = "キューの構造に従って選択してください\n\nキャンセル：BDMV/M3U のイントロ・予告編を重み付き投票で除外します\n確認：各ソースの再生時間が近く、フィルタは不要です\n先頭ストリームの比較除外を常に実行し、形式の整合性を保ちます\n\nBDMV の場合：BDInfo/ChapterTool を使用して、セグメント分割不足/過剰のエピソードを処理します",
        ["SourceQueue.ImportTitle"] = "ビデオソースキューのインポート",
        ["SourceQueue.ImportPrompt"] = "BD プレイリストをインポート？\n\nキャンセル：複数の動画ソースファイルを直接選択すると、選択順にキューへ追加します。\n確認：.mpls/ifo/xpl を含む PLAYLIST フォルダを指定、プレイリスト順で参照メディアファイル（m2ts）をキューに追加します。\n\nどのクラスターを選べばいいか分からない場合、重分集モードまたはプレイヤープレビューで確認してください",
        ["SourceQueue.SelectPlaylistFolder"] = "BDMV PLAYLIST フォルダを選択",
        ["SourceQueue.SelectFilesTitle"] = "動画ソースファイルを選択",
        ["SourceQueue.ImportScanFailed"] = "{0} に使用可能な MPLS プレイリストが見つかりません",
        ["SourceQueue.ChapterImportFailed"] = "チャプターの読み込みに失敗：{0}",
        ["SourceQueue.ChapterSourcesMissing"] = "プレイリストから既存のビデオソースファイルを解決できませんでした。プレイリストが参照するメディアファイル（m2ts）が存在することを確認してください",
        ["SourceQueue.DuplicateMediaWarning"] = "選択した DVD タイトルが同じメディアファイルを参照しています：{0}。一緒にインポートするとそのメディアファイルが重複し、チャプター位置が信頼できなくなります。各メディアファイルについてタイトルを 1 つだけ選択して再試行してください。",

        ["SourceConcat.SelectFilesTitle"] = "連結する動画ファイルを選択",
        ["SourceConcat.ImportTitle"] = "連結ソースのインポート",
        ["SourceConcat.ImportPrompt"] = "BD プレイリストをインポート？\n\nキャンセル：複数の動画ソースファイルを直接選択すると、選択順に連結へ追加します。\n確認：.mpls/ifo/xpl を含む PLAYLIST フォルダを指定、プレイリスト順で参照メディアファイル（m2ts）を連結に追加します。\n\nどのクラスターを選べばいいか分からない場合、重分集モードまたはプレイヤープレビューで確認してください",
        ["SourceConcat.SelectPlaylistFolder"] = "BDMV PLAYLIST フォルダを選択",
        ["SourceConcat.ImportScanFailed"] = "{0} に使用可能な MPLS プレイリストが見つかりません",
        ["SourceConcat.ChapterImportFailed"] = "チャプターの読み込みに失敗：{0}",
        ["SourceConcat.ChapterSourcesMissing"] = "プレイリストから既存のビデオソースファイルを解決できませんでした。プレイリストが参照するメディアファイル（m2ts）が存在することを確認してください",
        ["SourceConcat.DuplicateMediaWarning"] = "選択した DVD タイトルが同じメディアファイルを参照しています：{0}。一緒にインポートするとそのメディアファイルが重複し、チャプター位置が信頼できなくなります。各メディアファイルについてタイトルを 1 つだけ選択して再試行してください。",
        ["SourceConcat.OrderingTitle"] = "連結順序",
        ["SourceConcat.RestoreOriginalQueue"] = "すべての変更を取り消す",
        ["SourceConcat.ExtensionMismatch"] = "連結インポートでは、すべてのファイル拡張子が同一である必要があります。\n\n想定：{0}\n不一致ファイル:\n{1}",
        ["SourceConcat.Analyzed"] = "連結ソース解析が完了しました。{0} 個のファイルは互換です。\n\nすべての字幕とフォントファイルはドロップされます。ステップ 6 で字幕の追加が可能です。",
        ["SourceConcat.IncompatibleVideo"] = "連結ソース #{0} は最初の動画ソースとパラメータが異なります。\n想定：{1}\n実際：{2}",
        ["SourceConcat.IncompatibleFrameRate"] = "連結ソース #{0} は最初の動画ソースとフレームレートが異なります。\n想定：{1}\n実際：{2}",
        ["SourceConcat.ResolutionMismatch"] = "連結ソース #{0} は最初の動画ソースと解像度が異なります。\n想定：{1}\n実際：{2}",
        ["SourceConcat.VariableFrameRate"] = "連結モードでは可変フレームレート (VFR) を直接使用できません。Filter Scribe で VFR→CFR 修復フィルタを追加してください。",

        // Dialogs
        ["Dialog.SelectTitle"] = "{0} を選択",
        ["Dialog.ReplaceTitle"] = "{0} を置換",
        ["Dialog.Filter.All"] = "すべてのファイル (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "実行ファイル (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL ファイル (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "ツール自動取込",
        ["AutoImport.FoundMessage"] = "検証済みの実行ファイルが見つかりました。今すぐ取り込みますか？\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "このアプリのフォルダに取込可能なツールは見つかりませんでした。再確認するには、設定 → 初期化モード → 次回起動時にツールを自動取込 を有効にしてください。",
        ["AutoImport.Avx512Supported"] = "このコンピュータは AVX-512 命令セットをサポートしている可能性があります。AVX-512 最適化版 x265 ビルドに互換性がある場合があります。\n\n付属の x265-...-avx512.exe を手動でインポートしてみてください",
        ["AutoImport.Avx512Unsupported"] = "このコンピュータは AVX-512 命令セットをサポートしていません。\n\nそれでも、付属の x265-...-avx512.exe を手動でインポートしてみることができます",
        ["AutoImport.X265ManualImportRequired"] = "x265 を検出しましたが、起動時にクラッシュしました（終了コード 0xC000001D、不正命令）。多くの場合、AVX-512 非対応マシンで AVX-512 ビルドを実行したためです。x265 のコンパイル版はファイル名から判別できないため、自動取込は行わず、別のビルドへの置き換えも行いません。AVX2 ビルドを手動で取込してください。",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "インポート内容が {0} と一致しません",
        ["ConfirmProvider.ProceedToRun"] = "{0} を実行してバージョンを取得しますか？",
        ["ConfirmProvider.WrongTool"] = "{0} を {1} としてインポートしますか？",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "上流プログラム取込済み",
        ["Checklist.Tools.Downstream"] = "下流プログラム取込済み",
        ["Checklist.Tools.Analysis"] = "解析プログラム取込済み",
        ["Checklist.Tools.UpstreamPicked"] = "上流プログラムを選択",
        ["Checklist.Tools.DownstreamPicked"] = "下流プログラムを選択",
        ["Checklist.Tools.AnalysisPicked"] = "解析プログラムを選択",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "ソース解析完了",
        ["Checklist.Tools.DependenciesPicked"] = "依存プログラムを選択",
        ["Checklist.Tools.VideoSourcePicked"] = "ビデオソースまたはキューを選択",
        ["Checklist.Tools.ScriptSourcePicked"] = "VS/AVS/SVFI 上流のスクリプトソースを選択",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "メタデータと SEI が読取可能",
        ["Checklist.Source1.Progressive"] = "プログレッシブ / 非インタレ",
        ["Checklist.Source1.BitDepth"] = "ビット深度が 12 未満（8 または 10、SVT-AV1 要件）",
        ["Checklist.Source1.BitDepth2"] = "ビット深度が 16 未満",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "固定フレームレート",
        ["Checklist.Source2.AspectRatio"] = "正方形ピクセル / SAR 1:1",
        ["Checklist.Source2.ColorMetadata"] = "マトリックス、伝達特性、プライマリが正常",
        ["Checklist.Source2.ChromaSubsampling"] = "クロマサブサンプリングなし、または ←/↖（SVT-AV1）",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "バッテリー駆動ではない",
        ["Checklist.Enc1.DiskSpace"] = "ディスク容量十分",
        ["Checklist.Enc1.NumaCpuLoad"] = "選択した NUMA ノードの CPU 負荷が低い",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "出力ファイル名が OS で有効",
        ["Checklist.Enc2.FTPFilename"] = "出力ファイル名が FTP で有効かもしれない（疑似 UTF-8）",
        ["Checklist.Enc2.WritePermission"] = "出力先に書込権限あり",
        ["Checklist.Enc2.Overwrite"] = "既存ファイルを上書きしない",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "AviSynth+ パスに LSMASHSource.dll が存在（Avs2Yuv）",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "低速ディスク接続を避ける (USB2, Bluetooth 等)",
        ["Checklist.Best1.DiskThrashing"] = "ディスクスラッシングを避ける (同 HDD で R&W)",
        ["Checklist.Best1.BiosDriver"] = "最新の BIOS、チップセット、HDD ファームウェアを使用",
        ["Checklist.Best1.Temperature"] = "°C (°F): SSD/RAM <75 (167), HDD <55 (131)",
        ["Checklist.Best1.SMR"] = "SMR HDD に書き込まない",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "最新のエンコーダーバージョンを使用",
        ["Checklist.Best2.FAT32"] = "FAT32 ボリュームに書き込まない",
        ["Checklist.Best2.DiskCompression"] = "出力フォルダでファイル圧縮を無効化",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe JSON が空です。",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "解像度の値は正の数でなければなりません。",
        ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe JSON のルートがオブジェクトではありません。",
        ["FFProbeJsonUpdate.NoVideoStream"] = "ffprobe JSON に映像ストリームが見つかりません。",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs はサンプル切り出し非対応のため、サンプル実行を無効化しました。",
        ["Hint.AnalyzeRunConditionDuration"] = "分析はソースインポート時に開始されます（≈70～100 ms/ソース、Repartモードはより時間がかかります）",
        ["Hint.NumaCpuCheckTrigger"] = "NUMA ノード CPU 使用率は、マウスクリックまたはキー入力時に更新されます。",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg は任意ですが、動画フレームのプレビューと自動 MKV マージングには必要です",
        ["Warn.SourceCheck"] = "ソースチェックに失敗しました",

        ["ScriptQueueImport.RejectedPrefix"] = "取込を拒否しました：ベース名不一致 {0} 件、パス不一致 {1} 件。",
        ["ScriptQueueImport.DetailsHeader"] = "詳細：",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — ベース名に一致する動画ソースがありません",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — ベース名に一致するスクリプトファイルがありません",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — スクリプト形式を認識できず、ソースパスを確認できません",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — \"{1}\" を参照していますが、想定は \"{2}\" です",
        ["ScriptQueueImport.MoreCount"] = "...他 {0} 件",
        ["ScriptQueueImport.CountMismatchTitle"] = "スクリプト数が不一致",
        ["ScriptQueueImport.MissingSummary"] = "選択した上流で {0}/{1} 個のスクリプトが不足しています。",
        ["ScriptQueueImport.MissingLabel"] = "不足：",
        ["ScriptQueueImport.SourceMismatchTitle"] = "スクリプト元不一致",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} 個のスクリプトが別の動画ソースを参照しています。",
        ["Hint.QueueRouteSampleClipDisabled"] = "動画ソースキュー/連結モードはサンプル切り出し非対応のため、サンプル実行を無効化しました。",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs はスクリプト生成非対応のため、フィルタースクライブを無効化しました。",
        ["Hint.MinDurationFilter"] = "最小時間フィルター（秒）:",
        ["Hint.DurationFilterAllFiltered"] = "すべての動画が時間フィルターで除外されました。",
        ["Hint.DurationFilterCount"] = "{0}/{1} の動画を除外しました。",

        // Heatmap
        ["Heatmap.Cold"] = "低温",
        ["Heatmap.Hot"] = "高温",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "ソース解析が完了しました。",
        ["SrcAnalysis.RunAfterReplace"] = "今すぐソース解析を実行しますか？",
        ["SrcAnalysis.Copied"] = "ffprobe の生 JSON をクリップボードにコピーしました。",

        ["ScriptGen.RunAfterReplace"] = "AVS と VPY スクリプトを今すぐ生成しますか？",
        ["ScriptGen.ScriptsSaved"] = "スクリプトを保存しました：\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "ソースチェック",
        ["SrcInspect.InfoMsg"] = "明らかなソース問題はありません。",
        ["SrcInspect.ErrorTitle"] = "ソース重大問題",
        ["SrcInspect.WarnTitle"] = "ソース中程度問題",
        ["SrcInspect.MetadataP1Text"] = "ソースのメタデータを読み取れません。ファイルが破損しているか、動画ファイルではない可能性があります。このツールはメタデータに基づいて安全なエンコードパラメータを選択するため、エンコードを続行できません。",
        ["SrcInspect.ProgressiveP1Text"] = "このツールはフレーム間パターンを解析して IVTC フィルタを設定することができません。詳細は https://iavoe.github.io/deint-ivtc-web-tutorial/HTML を参照してください。",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 は 12bit 動画をサポートしていません。SVT-AV1 が選択されていない場合、この問題は警告として処理され、エンコード開始ボタンは無効になりません。",
        ["SrcInspect.FramerateP1Text"] = "フィルタエディタを使用して VFR→CFR 変換フィルタを追加してください。VFR のままエンコードすると、時間経過とともに音声と映像の同期がずれる可能性があります。",
        ["SrcInspect.AspectRatioP1Text"] = "このツールは非正方形ピクセルを補正できません。続行すると予期しない映像サイズになる可能性があります。ソースを修正するには、ffmpeg で -aspect <現在の SAR> を指定して FFV1 にトランスコードしてください。",
        ["SrcInspect.ColorMetadataP1Text"] = "カラーマトリックス、伝達特性、カラープライマリのメタデータがない場合、プレーヤーは多くの場合 BT.709 にフォールバックしますが、有効な値は複数あり、ソースに対して正しい組み合わせは 1 つだけです。",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "クロマサンプル位置が正しくない場合、カラーボーダーがぼやけるか、オブジェクトの境界からずれることがあります。AVC や HEVC とは異なり、AV1 は限定的なクロマサンプル位置のみをサポートしています。"
    };
    private static void AddRussian() => Data["ru"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "Импорт/замена инструментов",
        ["Cards.SourceValidation"] = "Проверка исходного видео",
        ["Cards.QueueSourceFilter"] = "Фильтр очереди",
        ["Cards.QueueSourceFilterSubtitle"] = "Сохраняет согласованность",
        ["Cards.ConcatSourceFilter"] = "Фильтр конкатенации",
        ["Cards.ConcatSourceFilterSubtitle"] = "Сохраняет согласованность конкатенации",
        ["Cards.SrcIncompatOrCorrupted"] = "Несовместимо / повреждено (красн.)",
        ["Cards.SrcQualityIssues"] = "Проблемы качества (оранж.)",
        ["Cards.EncPrerequisites"] = "Условия кодирования",
        ["Cards.EncHardware"] = "Аппаратное",
        ["Cards.EncSoftware"] = "Программное",
        ["Cards.BestPractices"] = "Рекомендации",
        ["Cards.BestHardware"] = "Аппаратное (самопроверка)",
        ["Cards.BestSoftware"] = "Программное (самопроверка)",
        ["Cards.BestPracticesSubtitle"] = "Рекомендация — не блокирует",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "Исп. и соблюд.",
        ["Buttons.Settings"] = "Настройки",
        ["Buttons.OneClickScriptGen"] = "Генерация AVS/VS скриптов",
        ["Buttons.FilterScribe"] = "Редактор фильтров",
        ["Buttons.ShowRawJSON"] = "Показать исходный JSON",
        ["Buttons.AnalyzeSrcVideo"] = "Анализ источника",
        ["Buttons.Fork"] = "Форк",
        ["Buttons.RunSample"] = "Пробный клип",
        ["Buttons.QueueEditor"] = "Редактор очереди",
        ["Buttons.RepartEditor"] = "Открыть редактор разбиения",
        ["Buttons.StartEncode"] = "Нач. кодир.",
        ["Errors.ForkSnapshotLoadTitle"] = "Ошибка состояния форка",
        ["Errors.ForkSnapshotLoadMessage"] = "Не удалось восстановить состояние экземпляра форка. Он будет закрыт.\n\nПодробности: {0}",
        ["RawAnalysis.DeleteTempTitle"] = "Удалить временный файл",
        ["RawAnalysis.DeleteTempMessage"] = "JSON анализа сохранён в:\n{0}\n\nОтмена: оставить\nПодтвердить: удалить",
        ["Editor.WaitMessage"] = "Сохраните изменения в редакторе, затем нажмите «Подтвердить», чтобы продолжить.",
        ["EncInspect.InfoTitle"] = "Детали предпроверки кодера",
        ["EncInspect.InfoMsg"] = "Проблем предпроверки нет.",
        ["EncInspect.P1Title"] = "Пров. пит. от батареи",
        ["EncInspect.P1Text"] = "Определяет через SystemInformation.PowerStatus, работает ли ПК от батареи, уменьшая износ, предотвращая выключения и ухудшение качества из-за троттлинга.",
        ["EncInspect.P2Title"] = "Место на диске",
        ["EncInspect.P2Text"] = "Сравнивает место на диске с размером файла × 1,5 (резерв: 1 GiB). Проверяет достаточно места для результата.",
        ["EncInspect.P3Title"] = "Проверка права записи",
        ["EncInspect.P3Text"] = "Проверяет доступ записи в каталог вывода, получая список файлов. Предотвращает сбои из-за прав.",
        ["EncInspect.P4Title"] = "Перезапись",
        ["EncInspect.P4Text"] = "Проверяет, существует ли выходной файл, и динамически усложняет запуск перезаписи, чтобы предотвратить случайную потерю данных.",
        ["EncInspect.P5Title"] = "Плагин L-SMASH (Avs2Yuv)",
        ["EncInspect.P5Text"] = "Проверяет наличие LSMASHSource.dll в C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (не libvslsmashsource.dll) для чтения кадров.",
        ["EncInspect.P6Title"] = "Загрузка CPU NUMA-узла",
        ["EncInspect.P6Text"] = "Проверяет низкую загрузку CPU у NUMA-узла кодера. Высокая загрузка справочная, не блокирует.",


        ["Section.SelectUpstream"] = "1. Выбор апстрима",
        ["Section.SelectEncoder"] = "2. Выбор кодера",
        ["Section.SelectDependencies"] = "3. Выбор зависимостей",
        ["Section.ImportSrc"] = "4. Импорт/создание источника",
        ["Section.SelectAnalytics"] = "5. Выбор анализатора · Анализ выполнения",
        ["Section.EncodingConfigs"] = "6. Настройки кодирования",
        ["Section.StartEncoding"] = "7. Запуск кодирования",

        ["Import.NoSelection"] = "Не выбрано",
        ["Import.VersionDetectTimeoutTitle"] = "Не удалось импортировать инструмент",
        ["Import.VersionDetectTimeoutMessage"] = "Импорт отклонен: {0} не вернул сведения о версии за 3 секунды.",
        ["Import.VersionDetectCrashTitle"] = "Не удалось импортировать инструмент",
        ["Import.VersionDetectCrashMessage"] = "Импорт отклонен: {0} аварийно завершился с кодом выхода 0x{1}.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "Импорт отклонен: {0} аварийно завершился с кодом 0xC000001D (недопустимая инструкция). Этому файлу требуется набор инструкций, не поддерживаемый данным компьютером (например, сборка x265 для AVX-512). Импортируйте сборку, совместимую с этим компьютером.",

        // ItemCard separator
        ["ItemCard.Separator"] = ": ",

        // Tool card captions
        ["ToolField.Version"] = "Версия",
        ["ToolField.Name"] = "Имя",
        ["ToolField.Mode"] = "Режим",
        ["ToolField.FileName"] = "Файл",
        ["ToolField.NumaNodes"] = "Привязка NUMA", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "Потоки", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "Значение",
        ["ToolField.Strategy"] = "Стратегия",
        ["ToolField.MaxKeyframeGap"] = "Макс. интервал ключ. кадров",
        ["ToolField.OtherCustomParams"] = "Другие пользовательские параметры",

        ["Tool.Source.VideoSrc"] = "▷ Видеоисточник",
        ["Tool.Source.AviSynth"] = $"Источник {LangProviderBase.AviSynth} .avs",
        ["Tool.Source.VapourSynth"] = $"Источник {LangProviderBase.VapourSynth} .vpy",
        ["Tool.Source.Svfi"] = "Источник SVFI .ini",
        ["Tool.Source.AviSynthQueue"] = $"📁 Очередь {LangProviderBase.AVS}",
        ["Tool.Source.VapourSynthQueue"] = $"📁 Очередь {LangProviderBase.VS}",
        ["Tool.Source.SvfiQueue"] = "📁 Очередь SVFI",

        ["Tool.Enc.OutputSetting"] = "Имя и путь файла вывода",
        ["Tool.Enc.Parallelism"] = "Параллелизм",
        ["Tool.Enc.EncParams"] = "Параметры кодера",
        ["Tool.Enc.MuxTracks"] = "Добавить субтитры",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "Выполнить взвешенную фильтрацию очереди?",
        ["SourceQueue.FilterModeMessage"] = "Пожалуйста, выберите на основе структуры очереди\n\nОтмена: исключить интро и трейлеры BDMV/M3U взвешенным голосованием\nПодтвердить: источники схожей длительности, фильтрация не требуется\nСравнение исключения первого потока будет выполнено для обеспечения согласованности формата\n\nДля BDMV используйте BDInfo/ChapterTool для обработки эпизодов с недостаточной/избыточной сегментацией",
        ["SourceQueue.ImportTitle"] = "Импорт очереди видеоисточников",
        ["SourceQueue.ImportPrompt"] = "Импорт плейлиста Blu-Ray?\n\nОтмена: напрямую выберите несколько видеоисточников, и выбранные файлы будут добавлены в очередь в порядке выбора.\nПодтвердить: папку PLAYLIST с .mpls/ifo/xpl, система добавит ссылаемые медиафайлы (m2ts) в очередь в порядке плейлиста.\n\nЕсли не уверены, какой кластер выбрать, используйте режим Repart или предпросмотр плеера для подтверждения",
        ["SourceQueue.SelectPlaylistFolder"] = "Выберите папку BDMV PLAYLIST",
        ["SourceQueue.SelectFilesTitle"] = "Выберите файлы видеоисточника",
        ["SourceQueue.ImportScanFailed"] = "В {0} не найдено пригодных MPLS-плейлистов",
        ["SourceQueue.ChapterImportFailed"] = "Не удалось прочитать главы из: {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "Плейлист не разрешился в существующий файл видеоисточника. Убедитесь, что медиафайлы (m2ts), на которые ссылается плейлист, присутствуют",
        ["SourceQueue.DuplicateMediaWarning"] = "Выбранные DVD-титулы ссылаются на один и тот же медиафайл: {0}. Их совместный импорт продублирует этот медиафайл и сделает позиции глав ненадёжными. Выберите по одному титулу для каждого медиафайла и повторите попытку.",

        ["SourceConcat.SelectFilesTitle"] = "Выберите видеофайлы для конкатенации",
        ["SourceConcat.ImportTitle"] = "Импорт источника конкатенации",
        ["SourceConcat.ImportPrompt"] = "Импорт плейлиста Blu-Ray?\n\nОтмена: напрямую выберите несколько видеоисточников, и выбранные файлы будут добавлены в конкатенацию в порядке выбора.\nПодтвердить: папку PLAYLIST с .mpls/ifo/xpl, система добавит ссылаемые медиафайлы (m2ts) в конкатенацию в порядке плейлиста.\n\nЕсли не уверены, какой кластер выбрать, используйте режим Repart или предпросмотр плеера для подтверждения",
        ["SourceConcat.SelectPlaylistFolder"] = "Выберите папку BDMV PLAYLIST",
        ["SourceConcat.ImportScanFailed"] = "В {0} не найдено пригодных MPLS-плейлистов",
        ["SourceConcat.ChapterImportFailed"] = "Не удалось прочитать главы из: {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "Плейлист не разрешился в существующий файл видеоисточника. Убедитесь, что медиафайлы (m2ts), на которые ссылается плейлист, присутствуют",
        ["SourceConcat.DuplicateMediaWarning"] = "Выбранные DVD-титулы ссылаются на один и тот же медиафайл: {0}. Их совместный импорт продублирует этот медиафайл и сделает позиции глав ненадёжными. Выберите по одному титулу для каждого медиафайла и повторите попытку.",
        ["SourceConcat.OrderingTitle"] = "Порядок concat",
        ["SourceConcat.RestoreOriginalQueue"] = "Отменить все изменения",
        ["SourceConcat.ExtensionMismatch"] = "Для импорта конкатенации все файлы должны иметь одинаковое расширение.\n\nОжидается: {0}\nНесовпадающие файлы:\n{1}",
        ["SourceConcat.Analyzed"] = "Анализ конкатенации завершён. Совместимых файлов: {0}.\n\nВсе субтитры и файлы шрифтов будут удалены, на шаге 6 можно добавить субтитры.",
        ["SourceConcat.IncompatibleVideo"] = "Источник конкатенации #{0} отличается от первого видеоисточника.\nОжидается: {1}\nФактически: {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "Источник конкатенации #{0} имеет другую частоту кадров, чем первый видеоисточник.\nОжидается: {1}\nФактически: {2}",
        ["SourceConcat.ResolutionMismatch"] = "Источник конкатенации #{0} имеет другое разрешение, чем первый видеоисточник.\nОжидается: {1}\nФактически: {2}",
        ["SourceConcat.VariableFrameRate"] = "Режим concat не может напрямую использовать переменную частоту кадров (VFR). Добавьте фильтр исправления VFR→CFR в Filter Scribe.",

        // Dialogs
        ["Dialog.SelectTitle"] = "Выбрать {0}",
        ["Dialog.ReplaceTitle"] = "Заменить {0}",
        ["Dialog.Filter.All"] = "Все файлы (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "Исполняемые файлы (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL-файлы (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "Автоимпорт инструментов",
        ["AutoImport.FoundMessage"] = "Найдены проверенные исполняемые файлы. Импортировать сейчас?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "В папке приложения не найдены инструменты для импорта. Чтобы проверить снова, включите Настр. → Режим инициализации → Автоимпорт инструментов при запуске.",
        ["AutoImport.Avx512Supported"] = "Этот компьютер, вероятно, поддерживает набор инструкций AVX-512. Сборка x265, оптимизированная под AVX-512, может быть совместима.\n\nВы можете попробовать вручную импортировать входящий в комплект x265-...-avx512.exe",
        ["AutoImport.Avx512Unsupported"] = "Этот компьютер НЕ поддерживает набор инструкций AVX-512.\n\nВы все равно можете попробовать вручную импортировать входящий в комплект x265-...-avx512.exe",
        ["AutoImport.X265ManualImportRequired"] = "x265 обнаружен, но аварийно завершился при запуске (код выхода 0xC000001D, недопустимая инструкция) — обычно это сборка AVX-512 на компьютере без AVX-512. Поскольку скомпилированный вариант x265 невозможно определить по имени файла, он НЕ был импортирован автоматически и не заменен другой сборкой. Импортируйте сборку AVX2 вручную.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "Импорт не соответствует {0}",
        ["ConfirmProvider.ProceedToRun"] = "Запустить {0}, чтобы получить версию?",
        ["ConfirmProvider.WrongTool"] = "Импортировать {0} как {1}?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "Один апстрим импортирован",
        ["Checklist.Tools.Downstream"] = "Один даунстрим импортирован",
        ["Checklist.Tools.Analysis"] = "Один анализатор импортирован",
        ["Checklist.Tools.UpstreamPicked"] = "Выбрать программу-апстрим",
        ["Checklist.Tools.DownstreamPicked"] = "Выбрать программу-даунстрим",
        ["Checklist.Tools.AnalysisPicked"] = "Выбрать анализатор",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "Завершить анализ источника",
        ["Checklist.Tools.DependenciesPicked"] = "Выбрать зависимость",
        ["Checklist.Tools.VideoSourcePicked"] = "Выбрать видеоисточник или очередь",
        ["Checklist.Tools.ScriptSourcePicked"] = "Выбрать скрипт-источник (апстрим VS/AVS/SVFI)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "Метаданные и SEI читаются",
        ["Checklist.Source1.Progressive"] = "Прогрессивное видео / не чересстрочное",
        ["Checklist.Source1.BitDepth"] = "Битность менее 12 (8/10, треб. SVT-AV1)",
        ["Checklist.Source1.BitDepth2"] = "Битовая глубина меньше 16",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "Постоянная частота кадров",
        ["Checklist.Source2.AspectRatio"] = "Квадратные пиксели / SAR 1:1",
        ["Checklist.Source2.ColorMetadata"] = "Матрица/передача/осн. цветов в норме",
        ["Checklist.Source2.ChromaSubsampling"] = "Нет субдискр. хромы или ←/↖ (треб. SVT-AV1)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "Не от батареи / от сети",
        ["Checklist.Enc1.DiskSpace"] = "Достаточно места на диске",
        ["Checklist.Enc1.NumaCpuLoad"] = "Загрузка CPU выбранного NUMA-узла низкая",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "Имя выходного файла допустимо для ОС",
        ["Checklist.Enc2.FTPFilename"] = "Имя выходного файла возможно допустимо для FTP (псевдо-UTF-8)",
        ["Checklist.Enc2.WritePermission"] = "Есть право записи",
        ["Checklist.Enc2.Overwrite"] = "Выходной файл не перезаписывает существующий",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll в папке AviSynth+ (Avs2Yuv)",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "Избегать медленного подключения диска (USB2, Bluetooth и т.д.)",
        ["Checklist.Best1.DiskThrashing"] = "Избегать thrashing (Ч/З на одном HDD)",
        ["Checklist.Best1.BiosDriver"] = "Использовать последние BIOS, чипсет и прошивку диска",
        ["Checklist.Best1.Temperature"] = "°C (°F): SSD/RAM <75 (167), HDD <55 (131)",
        ["Checklist.Best1.SMR"] = "Не писать на SMR HDD",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "Использовать последнюю версию кодера",
        ["Checklist.Best2.FAT32"] = "Не писать на том FAT32",
        ["Checklist.Best2.DiskCompression"] = "В папке вывода отключено сжатие диска",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "JSON ffprobe пуст.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Размеры разрешения должны быть положительными.",
        ["FFProbeJsonUpdate.RootNotObject"] = "Корень JSON ffprobe не является объектом.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "Видеопоток не найден в JSON ffprobe.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs не поддерживает пробный отрезок; кнопка пробы отключена.",
        ["Hint.AnalyzeRunConditionDuration"] = "Анализ начинается при импорте источника (≈70～100 мс/источник, режим Repart занимает больше времени",
        ["Hint.NumaCpuCheckTrigger"] = "Загрузка CPU NUMA-узла обновляется при клике мыши или вводе с клавиатуры.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg необязателен, но нужен для предпросмотра кадров видео и автоматического мультиплексирования MKV",
        ["Warn.SourceCheck"] = "Ошибка проверки источника",

        ["ScriptQueueImport.RejectedPrefix"] = "Импорт отклонён: {0} несовпадений по базовому имени, {1} несовпадений пути.",
        ["ScriptQueueImport.DetailsHeader"] = "Детали:",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — нет подходящего видеоисточника по базовому имени",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — нет подходящего файла скрипта по базовому имени",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — нераспознанный формат скрипта, нельзя проверить путь источника",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — указывает на \"{1}\", ожидалось \"{2}\"",
        ["ScriptQueueImport.MoreCount"] = "...и еще {0}.",
        ["ScriptQueueImport.CountMismatchTitle"] = "Число скриптов не совпадает",
        ["ScriptQueueImport.MissingSummary"] = "Для выбранного upstream не хватает {0} из {1} скриптов.",
        ["ScriptQueueImport.MissingLabel"] = "Не хватает:",
        ["ScriptQueueImport.SourceMismatchTitle"] = "Разная source скрипта",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} скрипт(ов) ссылаются на другой video source.",
        ["Hint.QueueRouteSampleClipDisabled"] = "Режим очереди/конкатенации видеоисточников не поддерживает пробный отрезок; кнопка пробы отключена.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs не поддерживает генерацию скриптов; редактор фильтров отключен.",
        ["Hint.MinDurationFilter"] = "Фильтр мин. длительности (с):",
        ["Hint.DurationFilterAllFiltered"] = "Все видео отфильтрованы фильтром длительности.",
        ["Hint.DurationFilterCount"] = "Отфильтровано {0} из {1} видео.",

        // Heatmap
        ["Heatmap.Cold"] = "Холодно",
        ["Heatmap.Hot"] = "Горячо",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "Анализ источника завершен.",
        ["SrcAnalysis.RunAfterReplace"] = "Запустить анализ источника сейчас?",
        ["SrcAnalysis.Copied"] = "Сырой JSON ffprobe скопирован в буфер обмена.",

        ["ScriptGen.RunAfterReplace"] = "Сгенерировать скрипты AVS и VPY сейчас?",
        ["ScriptGen.ScriptsSaved"] = "Скрипты сохранены:\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "Проверка источника",
        ["SrcInspect.InfoMsg"] = "Явных проблем источника нет.",
        ["SrcInspect.ErrorTitle"] = "Серьезные проблемы источника",
        ["SrcInspect.WarnTitle"] = "Средние проблемы источника",
        ["SrcInspect.MetadataP1Text"] = "Метаданные не читаются. Файл повреждён или не видео; инструмент использует метаданные для безопасных параметров, кодирование невозможно.",
        ["SrcInspect.ProgressiveP1Text"] = "Не может проанализировать межкадровые паттерны для IVTC. См. https://iavoe.github.io/deint-ivtc-web-tutorial/HTML.",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 не поддерживает 12-бит. видео. Если не выбран, это предупреждение, не отключает кнопку «Нач. кодир.».",
        ["SrcInspect.FramerateP1Text"] = "Используйте редактор фильтров для добавления фильтра VFR→CFR. Кодирование VFR может вызвать рассинхронизацию.",
        ["SrcInspect.AspectRatioP1Text"] = "Не может компенсировать неквадратные пиксели. Возможны неожиданные размеры. Исправьте транскодированием в FFV1 с ffmpeg -aspect <текущий SAR>.",
        ["SrcInspect.ColorMetadataP1Text"] = "Проигрыватели часто переходят на BT.709 при отсутствии метаданных матрицы, передачи или основных цветов; допустимых значений много, и только один набор правильный для источника.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "Неверное расположение выборки хромы размывает или сдвигает края. В отличие от AVC/HEVC, AV1 поддерживает ограниченный набор расположений."
    };
    private static void AddGerman() => Data["de"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "Tools importieren/ersetzen",
        ["Cards.SourceValidation"] = "Quellvideo-Validierung",
        ["Cards.QueueSourceFilter"] = "Warteschlangen-Filter",
        ["Cards.QueueSourceFilterSubtitle"] = "Sorgt für Konsistenz",
        ["Cards.ConcatSourceFilter"] = "Concat-Filter",
        ["Cards.ConcatSourceFilterSubtitle"] = "Sorgt für Concat-Konsistenz",
        ["Cards.SrcIncompatOrCorrupted"] = "Inkompatibel / beschädigt (rot)",
        ["Cards.SrcQualityIssues"] = "Qualitätsprobleme (orange)",
        ["Cards.EncPrerequisites"] = "Kodierungsvoraussetzungen",
        ["Cards.EncHardware"] = "Hardware",
        ["Cards.EncSoftware"] = "Software",
        ["Cards.BestPractices"] = "Empfehlungen",
        ["Cards.BestHardware"] = "Hardware (Selbstprüfung)",
        ["Cards.BestSoftware"] = "Software (Selbstprüfung)",
        ["Cards.BestPracticesSubtitle"] = "Empfehlung — nicht blockierend",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "Nutzung & Compliance",
        ["Buttons.Settings"] = "Einstellungen",
        ["Buttons.OneClickScriptGen"] = "AVS/VS Skript generieren",
        ["Buttons.FilterScribe"] = "Filter-Editor",
        ["Buttons.ShowRawJSON"] = "Roh-JSON anzeigen",
        ["Buttons.AnalyzeSrcVideo"] = "Quelle analysieren",
        ["Buttons.Fork"] = "Fork",
        ["Buttons.RunSample"] = "Clip-Abtastung",
        ["Buttons.QueueEditor"] = "Warteschlangen-Editor",
        ["Buttons.RepartEditor"] = "Neuteilungs-Editor öffnen",
        ["Buttons.StartEncode"] = "Kodierung starten",
        ["Errors.ForkSnapshotLoadTitle"] = "Fehler beim Fork-Zustand",
        ["Errors.ForkSnapshotLoadMessage"] = "Der Fork konnte seinen Zustand nicht wiederherstellen und wird geschlossen.\n\nDetails: {0}",
        ["RawAnalysis.DeleteTempTitle"] = "Temporäre Datei löschen",
        ["RawAnalysis.DeleteTempMessage"] = "Analyse-JSON gespeichert unter:\n{0}\n\nAbbrechen: behalten\nBestätigen: löschen",
        ["Editor.WaitMessage"] = "Speichern Sie die Änderungen im Editor und bestätigen Sie dann, um fortzufahren.",
        ["EncInspect.InfoTitle"] = "Encoder-Vorprüfungsdetails",
        ["EncInspect.InfoMsg"] = "Keine Vorprüfungsprobleme.",
        ["EncInspect.P1Title"] = "Batterieprüfung",
        ["EncInspect.P1Text"] = "Erkennt via SystemInformation.PowerStatus, ob der PC auf Batterie läuft, um Verschleiß zu reduzieren, Abschaltungen zu verhindern und Qualitätsverluste durch Energie-Drosselung zu vermeiden.",
        ["EncInspect.P2Title"] = "Speicherplatz",
        ["EncInspect.P2Text"] = "Vergibt verfügbaren Speicherplatz mit Quellgröße × 1,5 (Fallback: 1 GiB). Stellt ausreichend Platz für Ausgabe sicher.",
        ["EncInspect.P3Title"] = "Schreibrecht",
        ["EncInspect.P3Text"] = "Prüft Schreibzugriff auf Ausgabeordner durch Auflistung von Dateien. Verhindert Kodierungsfehler durch Berechtigungen.",
        ["EncInspect.P4Title"] = "Überschreiben",
        ["EncInspect.P4Text"] = "Prüft, ob Ausgabedatei existiert, und erschwert dynamisch das Überschreiben, um versehentlichen Datenverlust zu vermeiden.",
        ["EncInspect.P5Title"] = "L-SMASH-Plugin (Avs2Yuv)",
        ["EncInspect.P5Text"] = "Prüft Vorhandensein von LSMASHSource.dll unter C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (nicht libvslsmashsource.dll) zum Lesen von Quellframes.",
        ["EncInspect.P6Title"] = "NUMA-Knutzen-CPU-Auslastung",
        ["EncInspect.P6Text"] = "Prüft niedrige CPU-Auslastung des NUMA-Knotens des Encoders. Hohe Auslastung nur informativ, blockiert nicht.",


        ["Section.SelectUpstream"] = "1. Upstream-Tool wählen",
        ["Section.SelectEncoder"] = "2. Encoder wählen",
        ["Section.SelectDependencies"] = "3. Abhängigkeiten wählen",
        ["Section.ImportSrc"] = "4. Quelle importieren/erstellen",
        ["Section.SelectAnalytics"] = "5. Video-Analyzer wählen · Analyse starten",
        ["Section.EncodingConfigs"] = "6. Kodierungseinstellungen",
        ["Section.StartEncoding"] = "7. Kodierung starten",

        ["Import.NoSelection"] = "Keine Auswahl",
        ["Import.VersionDetectTimeoutTitle"] = "Tool-Import fehlgeschlagen",
        ["Import.VersionDetectTimeoutMessage"] = "Import abgelehnt: {0} hat keine Versionsinformationen innerhalb von 3 Sekunden zurückgegeben.",
        ["Import.VersionDetectCrashTitle"] = "Tool-Import fehlgeschlagen",
        ["Import.VersionDetectCrashMessage"] = "Import abgelehnt: {0} wurde unerwartet mit Exitcode 0x{1} beendet.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "Import abgelehnt: {0} ist mit 0xC000001D (ungültige Anweisung) abgestürzt. Diese Datei benötigt einen Befehlssatz, den dieser Rechner nicht unterstützt (z. B. eine AVX-512-Version von x265). Bitte eine mit diesem Rechner kompatible Version importieren.",

        // ItemCard separator
        ["ItemCard.Separator"] = ": ",

        // Tool card captions
        ["ToolField.Version"] = "Version",
        ["ToolField.Name"] = "Name",
        ["ToolField.Mode"] = "Modus",
        ["ToolField.FileName"] = "Dateiname",
        ["ToolField.NumaNodes"] = "NUMA-Affinität", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "Threads", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "Wert",
        ["ToolField.Strategy"] = "Strategie",
        ["ToolField.MaxKeyframeGap"] = "Max. Keyframe-Abstand",
        ["ToolField.OtherCustomParams"] = "Sonstige Parameter",

        ["Tool.Source.VideoSrc"] = "▷ Videoquelle",
        ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs-Quelle",
        ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy-Quelle",
        ["Tool.Source.Svfi"] = "SVFI .ini-Quelle",
        ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS}-Skript-Wart.",
        ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS}-Skript-Wart.",
        ["Tool.Source.SvfiQueue"] = "📁 SVFI-Skript-Wart.",

        ["Tool.Enc.OutputSetting"] = "Ausgabedatei Name & Pfad",
        ["Tool.Enc.Parallelism"] = "Parallelismus",
        ["Tool.Enc.EncParams"] = "Encoder-Einstellungen",
        ["Tool.Enc.MuxTracks"] = "Untertitel hinzufügen",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "Gewichtete Filterung ausführen?",
        ["SourceQueue.FilterModeMessage"] = "Bitte nach Struktur der Warteschlange wählen\n\nAbbrechen: BDMV/M3U-Intros und Trailergewichtet per Voting ausschließen\nBestätigen: Quellen ähnlicher Dauer, kein Filter nötig\nEin Vergleichsausschluss des ersten Streams wird zur Formatkonsistenz ausgeführt\n\nFür BDMV: BDInfo/ChapterTool verwenden zur Behandlung von unter-/übersegmentierten Episoden",
        ["SourceQueue.ImportTitle"] = "Videoquellen-Warteschlange importieren",
        ["SourceQueue.ImportPrompt"] = "BD-Playlist importieren?\n\nAbbrechen: mehrere Videoquellen direkt auswählen, die gewählten Dateien werden in der Auswahlreihenfolge zur Warteschlange hinzugefügt.\nBestätigen: PLAYLIST-Ordner (.mpls/ifo/xpl) auswählen, System fügt referenzierte Mediendateien (m2ts) in Playlist-Reihenfolge ein.\n\nBei Unsicherheit: Neuteilungsmodus oder Player-Vorschau zur Bestätigung verwenden",
        ["SourceQueue.SelectPlaylistFolder"] = "BDMV-PLAYLIST-Ordner wählen",
        ["SourceQueue.SelectFilesTitle"] = "Videoquelldateien wählen",
        ["SourceQueue.ImportScanFailed"] = "Keine nutzbaren MPLS-Playlists gefunden in: {0}",
        ["SourceQueue.ChapterImportFailed"] = "Kapitel lesen fehlgeschlagen: {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "Playlist konnte keine vorhandene Quelldatei auflösen. Stellen Sie sicher, dass die referenzierten Mediendateien (m2ts) vorhanden sind",
        ["SourceQueue.DuplicateMediaWarning"] = "Die ausgewählten DVD-Titel verweisen auf dieselbe Mediendatei: {0}. Der gemeinsame Import würde diese Mediendatei duplizieren und die Kapitelpositionen unzuverlässig machen. Bitte wählen Sie nur einen Titel pro Mediendatei und versuchen Sie es erneut.",

        ["SourceConcat.SelectFilesTitle"] = "Videodateien zur Konkatenation wählen",
        ["SourceConcat.ImportTitle"] = "Concat-Quelle importieren",
        ["SourceConcat.ImportPrompt"] = "BD-Playlist importieren?\n\nAbbrechen: mehrere Videoquellen direkt auswählen, die gewählten Dateien werden in der Auswahlreihenfolge dem Concat hinzugefügt.\nBestätigen: PLAYLIST-Ordner (.mpls/ifo/xpl) auswählen, System fügt referenzierte Mediendateien (m2ts) in Playlist-Reihenfolge dem Concat hinzu.\n\nBei Unsicherheit: Neuteilungsmodus oder Player-Vorschau zur Bestätigung verwenden",
        ["SourceConcat.SelectPlaylistFolder"] = "BDMV-PLAYLIST-Ordner wählen",
        ["SourceConcat.ImportScanFailed"] = "Keine nutzbaren MPLS-Playlists gefunden in: {0}",
        ["SourceConcat.ChapterImportFailed"] = "Kapitel lesen fehlgeschlagen: {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "Playlist konnte keine vorhandene Quelldatei auflösen. Stellen Sie sicher, dass die referenzierten Mediendateien (m2ts) vorhanden sind",
        ["SourceConcat.DuplicateMediaWarning"] = "Die ausgewählten DVD-Titel verweisen auf dieselbe Mediendatei: {0}. Der gemeinsame Import würde diese Mediendatei duplizieren und die Kapitelpositionen unzuverlässig machen. Bitte wählen Sie nur einen Titel pro Mediendatei und versuchen Sie es erneut.",
        ["SourceConcat.OrderingTitle"] = "Concat-Reihenfolge",
        ["SourceConcat.RestoreOriginalQueue"] = "Alle Änderungen rückgängig machen",
        ["SourceConcat.ExtensionMismatch"] = "Concat-Import erfordert gleiche Dateierweiterung.\n\nErwartet: {0}\nNicht übereinstimmende Dateien:\n{1}",
        ["SourceConcat.Analyzed"] = "Concat-Analyse abgeschlossen. {0} Datei(en) kompatibel.\n\nAlle Untertitel und Schriftdateien werden entfernt, Schritt 6 unterstützt das Hinzufügen von Untertiteln.",
        ["SourceConcat.IncompatibleVideo"] = "Concat-Quelle #{0} weicht von der ersten Videoquelle ab.\nErwartet: {1}\nTatsächlich: {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "Concat-Quelle #{0} hat andere Bildrate als die erste Videoquelle.\nErwartet: {1}\nTatsächlich: {2}",
        ["SourceConcat.ResolutionMismatch"] = "Concat-Quelle #{0} hat andere Auflösung als die erste Videoquelle.\nErwartet: {1}\nTatsächlich: {2}",
        ["SourceConcat.VariableFrameRate"] = "Concat-Modus kann VFR nicht direkt verwenden. Bitte VFR→CFR-Reparaturfilter im Filter-Scribe hinzufügen.",

        // Dialogs
        ["Dialog.SelectTitle"] = "{0} wählen",
        ["Dialog.ReplaceTitle"] = "{0} ersetzen",
        ["Dialog.Filter.All"] = "Alle Dateien (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "Ausführbare Dateien (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL-Dateien (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "Automatischer Tool-Import",
        ["AutoImport.FoundMessage"] = "Verifizierte ausführbare Dateien gefunden. Jetzt importieren?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "Keine importierbaren Tools im Anwendungsordner erkannt. Zum späteren Prüfen: Einstellungen → Initialisierungsmodus → Tools beim nächsten Start automatisch importieren aktivieren.",
        ["AutoImport.Avx512Supported"] = "Dieser Computer unterstützt wahrscheinlich den AVX-512-Befehlssatz. Der AVX-512-optimierte x265-Build ist möglicherweise kompatibel.\n\nSie können versuchen, die mitgelieferte x265-...-avx512.exe manuell zu importieren",
        ["AutoImport.Avx512Unsupported"] = "Dieser Computer unterstützt den AVX-512-Befehlssatz NICHT.\n\nSie können dennoch versuchen, die mitgelieferte x265-...-avx512.exe manuell zu importieren",
        ["AutoImport.X265ManualImportRequired"] = "x265 wurde erkannt, ist aber beim Start abgestürzt (Exitcode 0xC000001D, ungültige Anweisung) — typischerweise eine AVX-512-Version auf einem Rechner ohne AVX-512. Da sich die kompilierte Version von x265 nicht am Dateinamen ablesen lässt, wurde sie NICHT automatisch importiert und keine andere Version ersetzt. Bitte die AVX2-Version manuell importieren.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "Import stimmt nicht mit {0} überein",
        ["ConfirmProvider.ProceedToRun"] = "{0} ausführen, um Version zu erhalten?",
        ["ConfirmProvider.WrongTool"] = "{0} als {1} importieren?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "Ein Upstream-Programm importiert",
        ["Checklist.Tools.Downstream"] = "Ein Downstream-Programm importiert",
        ["Checklist.Tools.Analysis"] = "Ein Analyseprogramm importiert",
        ["Checklist.Tools.UpstreamPicked"] = "Upstream-Programm auswählen",
        ["Checklist.Tools.DownstreamPicked"] = "Downstream-Programm auswählen",
        ["Checklist.Tools.AnalysisPicked"] = "Analyseprogramm auswählen",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "Quellanalyse abgeschlossen",
        ["Checklist.Tools.DependenciesPicked"] = "Abhängigkeit auswählen",
        ["Checklist.Tools.VideoSourcePicked"] = "Videoquelle oder Warteschlange auswählen",
        ["Checklist.Tools.ScriptSourcePicked"] = "Skriptquelle wählen (VS/AVS/SVFI-Upstream)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "Metadaten und SEI lesbar",
        ["Checklist.Source1.Progressive"] = "Progressiv / nicht interlaced",
        ["Checklist.Source1.BitDepth"] = "Bittiefe < 12 (8 oder 10, SVT-AV1)",
        ["Checklist.Source1.BitDepth2"] = "Bittiefe < 16",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "Konstante Bildrate / nicht variabel",
        ["Checklist.Source2.AspectRatio"] = "Quadratische Pixel / SAR 1:1",
        ["Checklist.Source2.ColorMetadata"] = "Matrix/Übertragung/Primärfarben-Metadaten normal",
        ["Checklist.Source2.ChromaSubsampling"] = "Kein Chroma-Subsampling oder ←/↖ orientiert (SVT-AV1)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "Nicht auf Batterie",
        ["Checklist.Enc1.DiskSpace"] = "Ausreichend Speicherplatz",
        ["Checklist.Enc1.NumaCpuLoad"] = "NUMA-Knoten CPU-Auslastung niedrig",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "Ausgabedateiname OS-gültig",
        ["Checklist.Enc2.FTPFilename"] = "Ausgabedateiname möglicherweise FTP-gültig",
        ["Checklist.Enc2.WritePermission"] = "Schreibrecht im Ausgabeordner",
        ["Checklist.Enc2.Overwrite"] = "Ausgabe überschreibt nichts",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll im AviSynth+-Pfad (Avs2Yuv)",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "Langsame Datenträgerverbindung vermeiden (USB2, Bluetooth etc.)",
        ["Checklist.Best1.DiskThrashing"] = "Disk-Thrashing vermeiden (L&S auf derselben HDD)",
        ["Checklist.Best1.BiosDriver"] = "Neueste BIOS-, Chipsatz- und Firmware-Treiber verwenden",
        ["Checklist.Best1.Temperature"] = "°C (°F): SSD/RAM <75 (167), HDD <55 (131)",
        ["Checklist.Best1.SMR"] = "Nicht auf SMR-HDD schreiben",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "Neueste Encoder-Version verwenden",
        ["Checklist.Best2.FAT32"] = "Nicht auf FAT32-Volume schreiben",
        ["Checklist.Best2.DiskCompression"] = "Ausgabeordner deaktiviert Dateisystem-Kompression",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe-JSON ist leer.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Auflösungsdimensionen müssen positiv sein.",
        ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe-JSON-Wurzel ist kein Objekt.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "Kein Videostream in ffprobe-JSON gefunden.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs unterstützt keine Probenentnahme; Probe-Schaltfläche deaktiviert.",
        ["Hint.AnalyzeRunConditionDuration"] = "Die Analyse beginnt beim Import der Quelle (≈70～100 ms/Quelle, der Repart-Modus dauert länger)",
        ["Hint.NumaCpuCheckTrigger"] = "NUMA-Knutzen-CPU-Auslastung wird bei Mausklick oder Tastatureingabe aktualisiert.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg ist optional, aber für Videobildvorschau und automatisches MKV-Muxing benötigt",
        ["Warn.SourceCheck"] = "Quellenprüfung fehlgeschlagen",

        ["ScriptQueueImport.RejectedPrefix"] = "Import abgelehnt: {0} Basisname(n) ohne Treffer, {1} Pfad(e) inkorrekt.",
        ["ScriptQueueImport.DetailsHeader"] = "Details:",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — keine passende Videoquelle nach Basisname",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — keine passende Skriptdatei nach Basisname",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — Skriptformat nicht erkannt, Quellpfad kann nicht geprüft werden",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — verweist auf \"{1}\", erwartet \"{2}\"",
        ["ScriptQueueImport.MoreCount"] = "...und {0} weitere.",
        ["ScriptQueueImport.CountMismatchTitle"] = "Anzahl der Stimmen abweichend",
        ["ScriptQueueImport.MissingSummary"] = "{0} von {1} Skripten fehlen für den gewählten Upstream.",
        ["ScriptQueueImport.MissingLabel"] = "Fehlend:",
        ["ScriptQueueImport.SourceMismatchTitle"] = "Skriptquelle abweichend",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} Skript(e) verweisen auf eine andere Videoquelle.",
        ["Hint.QueueRouteSampleClipDisabled"] = "Warteschlange/Concat-Quellmodus unterstützt keine Probenentnahme; Probe-Schaltfläche deaktiviert.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs unterstützt keine Skriptgenerierung; Filter-Scribe deaktiviert.",
        ["Hint.MinDurationFilter"] = "Mindestdauer-Filter (s):",
        ["Hint.DurationFilterAllFiltered"] = "Alle Videos wurden durch den Dauerfilter gefiltert.",
        ["Hint.DurationFilterCount"] = "{0} von {1} Videos gefiltert.",

        // Heatmap
        ["Heatmap.Cold"] = "Kalt",
        ["Heatmap.Hot"] = "Heiß",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "Quellanalyse abgeschlossen.",
        ["SrcAnalysis.RunAfterReplace"] = "Quellanalyse jetzt ausführen?",
        ["SrcAnalysis.Copied"] = "Roh-JSON ffprobe in Zwischenablage kopiert.",

        ["ScriptGen.RunAfterReplace"] = "AVS- und VPY-Skripte jetzt generieren?",
        ["ScriptGen.ScriptsSaved"] = "Skripte gespeichert:\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "Quellprüfung",
        ["SrcInspect.InfoMsg"] = "Keine offensichtlichen Quellprobleme.",
        ["SrcInspect.ErrorTitle"] = "Schwere Quellprobleme",
        ["SrcInspect.WarnTitle"] = "Mittlere Quellprobleme",
        ["SrcInspect.MetadataP1Text"] = "Quell-Metadaten nicht lesbar. Datei beschädigt oder kein Video; Tool nutzt Metadaten für sichere Parameter, Kodierung nicht möglich.",
        ["SrcInspect.ProgressiveP1Text"] = "Kann keine inter-Frame-Muster für IVTC analysieren. Siehe https://iavoe.github.io/deint-ivtc-web-tutorial/HTML.",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 unterstützt 12 Bit nicht. Falls nicht gewählt, ist es eine Warnung und deaktiviert nicht die Start-Schaltfläche.",
        ["SrcInspect.FramerateP1Text"] = "Filter-Editor verwenden, um VFR→CFR-Filter hinzuzufügen. VFR direkt kodieren kann Audio/Video-Desync verursachen.",
        ["SrcInspect.AspectRatioP1Text"] = "Kann nicht-quadratische Pixel nicht kompensieren. Unerwartete Abmessungen möglich. Behebung durch FFV1-Transkodierung mit ffmpeg -aspect <aktueller SAR>.",
        ["SrcInspect.ColorMetadataP1Text"] = "Player fallen oft auf BT.709 zurück, wenn Matrix/Übertragung/Primärfarben-Metadaten fehlen; mehrere gültige Werte existieren, nur ein Satz ist korrekt.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "Falsche Chroma-Probenposition kann farbige Kanten verwischen oder versetzen. Anders als AVC/HEVC unterstützt AV1 nur begrenzte Chroma-Probenpositionen."
    };
    private static void AddKorean() => Data["ko"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "도구 가져오기/교체",
        ["Cards.SourceValidation"] = "소스 영상 검증",
        ["Cards.QueueSourceFilter"] = "큐 소스 필터",
        ["Cards.QueueSourceFilterSubtitle"] = "큐 일관성 유지",
        ["Cards.ConcatSourceFilter"] = "연결 소스 필터",
        ["Cards.ConcatSourceFilterSubtitle"] = "연결 일관성 유지",
        ["Cards.SrcIncompatOrCorrupted"] = "호환 안 됨 / 손상됨 (빨강)",
        ["Cards.SrcQualityIssues"] = "품질 문제 (노랑 - 주황)",
        ["Cards.EncPrerequisites"] = "인코딩 전제조건",
        ["Cards.EncHardware"] = "하드웨어",
        ["Cards.EncSoftware"] = "소프트웨어",
        ["Cards.BestPractices"] = "권장 사항",
        ["Cards.BestHardware"] = "하드웨어 (자가 점검)",
        ["Cards.BestSoftware"] = "소프트웨어 (자가 점검)",
        ["Cards.BestPracticesSubtitle"] = "안내 - 차단하지 않음",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "사용 및 준수",
        ["Buttons.Settings"] = "설정",
        ["Buttons.OneClickScriptGen"] = "AVS/VS 스크립트 생성",
        ["Buttons.FilterScribe"] = "필터 편집기 열기",
        ["Buttons.ShowRawJSON"] = "원본 JSON 표시",
        ["Buttons.AnalyzeSrcVideo"] = "소스 분석 실행",
        ["Buttons.Fork"] = "포크",
        ["Buttons.RunSample"] = "클립 샘플",
        ["Buttons.QueueEditor"] = "대기열 편집기",
        ["Buttons.RepartEditor"] = "재분할 편집기 열기",
        ["Buttons.StartEncode"] = "인코딩 시작",
        ["Errors.ForkSnapshotLoadTitle"] = "포크 상태 오류",
        ["Errors.ForkSnapshotLoadMessage"] = "포크 인스턴스의 상태를 복원하지 못해 종료합니다.\n\n세부 정보: {0}",
        ["RawAnalysis.DeleteTempTitle"] = "임시 파일 삭제",
        ["RawAnalysis.DeleteTempMessage"] = "분석 JSON이 저장되었습니다:\n{0}\n\n취소: 유지\n확인: 삭제",
        ["Editor.WaitMessage"] = "편집기에서 변경 내용을 저장한 뒤 확인을 눌러 계속하세요.",
        ["EncInspect.InfoTitle"] = "인코더 사전 점검 상세",
        ["EncInspect.InfoMsg"] = "인코더 사전 점검에서 문제가 발견되지 않았습니다.",
        ["EncInspect.P1Title"] = "배터리 점검",
        ["EncInspect.P1Text"] = "SystemInformation.PowerStatus 로 PC 가 배터리로 동작 중인지 확인해 마모를 줄이고, 예기치 않은 종료를 막고, 전원 제한으로 인한 화질 저하를 피합니다.",
        ["EncInspect.P2Title"] = "디스크 공간 점검",
        ["EncInspect.P2Text"] = "사용 가능한 디스크 공간과 소스 파일 크기 × 1.5(대체: 1 GiB) 를 비교합니다. 인코딩 출력에 충분한 공간이 있는지 확인합니다.",
        ["EncInspect.P3Title"] = "쓰기 권한 점검",
        ["EncInspect.P3Text"] = "파일 목록을 시도해 출력 폴더 쓰기 권한을 확인합니다. 권한 오류로 인한 인코딩 실패를 막습니다.",
        ["EncInspect.P4Title"] = "덮어쓰기 점검",
        ["EncInspect.P4Text"] = "출력 파일이 이미 존재하는지 확인하고, 실수로 데이터를 잃지 않도록 덮어쓰기 시작을 더 어렵게 만듭니다.",
        ["EncInspect.P5Title"] = "L-SMASH 플러그인 점검 (Avs2Yuv)",
        ["EncInspect.P5Text"] = "LSMASHSource.dll 이 C:\\Program Files (x86)\\AviSynth+\\plugins64+\\에 있는지 확인합니다 (libvslsmashsource.dll 아님). 소스 프레임을 읽기 위해 필요합니다.",
        ["EncInspect.P6Title"] = "NUMA 노드 CPU 부하 점검",
        ["EncInspect.P6Text"] = "선택한 NUMA 노드의 최근 CPU 부하가 낮은지 확인합니다. 높은 부하는 안내용이며 인코딩을 막지 않습니다.",


        ["Section.SelectUpstream"] = "1. 업스트림 도구 선택",
        ["Section.SelectEncoder"] = "2. 인코더 선택",
        ["Section.SelectDependencies"] = "3. 의존성 선택",
        ["Section.ImportSrc"] = "4. 소스 파일 가져오기/생성",
        ["Section.SelectAnalytics"] = "5. 비디오 분석기 선택 · 분석 실행",
        ["Section.EncodingConfigs"] = "6. 인코딩 설정",
        ["Section.StartEncoding"] = "7. 인코딩 시작",

        ["Import.NoSelection"] = "선택 없음",
        ["Import.VersionDetectTimeoutTitle"] = "도구 가져오기 실패",
        ["Import.VersionDetectTimeoutMessage"] = "{0}이 (가) 3 초 내에 버전 정보를 반환하지 않아 가져오기를 거부했습니다.",
        ["Import.VersionDetectCrashTitle"] = "도구 가져오기 실패",
        ["Import.VersionDetectCrashMessage"] = "{0}이 (가) 종료 코드 0x{1}(으)로 비정상 종료되어 가져오기를 거부했습니다.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "{0}이 (가) 0xC000001D(잘못된 명령) 오류로 크래시하여 가져오기를 거부했습니다. 이 파일은 이 컴퓨터가 지원하지 않는 명령어 집합이 필요합니다(예: AVX-512 빌드의 x265). 이 컴퓨터와 호환되는 빌드를 가져오세요.",

        // ItemCard separator
        ["ItemCard.Separator"] = "：",

        // Tool card captions
        ["ToolField.Version"] = "버전",
        ["ToolField.Name"] = "이름",
        ["ToolField.Mode"] = "모드",
        ["ToolField.FileName"] = "파일명",
        ["ToolField.NumaNodes"] = "NUMA 친화성", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "스레드", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "값",
        ["ToolField.Strategy"] = "전략",
        ["ToolField.MaxKeyframeGap"] = "최대 키프레임 간격",
        ["ToolField.OtherCustomParams"] = "기타 사용자 지정 매개변수",

        ["Tool.Source.VideoSrc"] = "▷ 비디오 소스",
        ["Tool.Source.AviSynth"] = $"{LangProviderBase.AviSynth} .avs 소스",
        ["Tool.Source.VapourSynth"] = $"{LangProviderBase.VapourSynth} .vpy 소스",
        ["Tool.Source.Svfi"] = "SVFI .ini 소스",
        ["Tool.Source.AviSynthQueue"] = $"📁 {LangProviderBase.AVS} 스크립트 큐",
        ["Tool.Source.VapourSynthQueue"] = $"📁 {LangProviderBase.VS} 스크립트 큐",
        ["Tool.Source.SvfiQueue"] = "📁 SVFI 스크립트 큐",

        ["Tool.Enc.OutputSetting"] = "출력 파일명 및 경로",
        ["Tool.Enc.Parallelism"] = "병렬 처리 제어",
        ["Tool.Enc.EncParams"] = "인코딩 설정",
        ["Tool.Enc.MuxTracks"] = "자막 추가",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "큐 가중 필터를 실행하시겠습니까?",
        ["SourceQueue.FilterModeMessage"] = "큐 구조에 따라 선택하세요\n\n취소: BDMV/M3U 도입부와 트레일러를 가중 투표로 제외\n확인: 비슷한 길이의 소스, 필터 불필요\n형식 일관성을 위해 첫 번째 스트림 비교 제외는 항상 실행됩니다\n\nBDMV 는 BDInfo/ChapterTool로 과소/과대 분절 에피소드를 처리하세요",
        ["SourceQueue.ImportTitle"] = "비디오 소스 큐 가져오기",
        ["SourceQueue.ImportPrompt"] = "블루레이 플레이리스트를 가져올까요?\n\n취소: 여러 비디오 소스 파일을 직접 선택하면 선택한 순서대로 큐에 추가됩니다.\n확인: PLAYLIST 폴더 (.mpls/ifo/xpl) 를 지정하면, 시스템이 참조된 미디어 파일 (m2ts) 을 플레이리스트 순서대로 큐에 추가합니다.\n\n어떤 클러스터를 선택할지 확실하지 않으면 Repart 모드나 플레이어 미리보기로 확인하세요",
        ["SourceQueue.SelectPlaylistFolder"] = "BDMV PLAYLIST 폴더 선택",
        ["SourceQueue.SelectFilesTitle"] = "비디오 소스 파일 선택",
        ["SourceQueue.ImportScanFailed"] = "다음 위치에서 사용 가능한 MPLS 플레이리스트를 찾지 못했습니다: {0}",
        ["SourceQueue.ChapterImportFailed"] = "다음에서 챕터 읽기 실패: {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "플레이리스트가 기존 비디오 소스 파일을 찾지 못했습니다. 플레이리스트가 참조하는 미디어 파일 (m2ts) 이 있는지 확인하세요",
        ["SourceQueue.DuplicateMediaWarning"] = "선택한 DVD 제목이 동일한 미디어 파일을 참조합니다: {0}. 함께 가져오면 해당 미디어 파일이 중복되고 챕터 위치가 신뢰할 수 없어집니다. 각 미디어 파일마다 제목을 하나만 선택한 다음 다시 시도하세요.",

        ["SourceConcat.SelectFilesTitle"] = "연결할 비디오 파일 선택",
        ["SourceConcat.ImportTitle"] = "연결 소스 가져오기",
        ["SourceConcat.ImportPrompt"] = "블루레이 플레이리스트를 가져올까요?\n\n취소: 여러 비디오 소스 파일을 직접 선택하면 선택한 순서대로 연결에 추가됩니다.\n확인: PLAYLIST 폴더 (.mpls/ifo/xpl) 를 지정하면, 시스템이 참조된 미디어 파일 (m2ts) 을 플레이리스트 순서대로 연결에 추가합니다.\n\n어떤 클러스터를 선택할지 확실하지 않으면 Repart 모드나 플레이어 미리보기로 확인하세요",
        ["SourceConcat.SelectPlaylistFolder"] = "BDMV PLAYLIST 폴더 선택",
        ["SourceConcat.ImportScanFailed"] = "다음 위치에서 사용 가능한 MPLS 플레이리스트를 찾지 못했습니다: {0}",
        ["SourceConcat.ChapterImportFailed"] = "다음에서 챕터 읽기 실패: {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "플레이리스트가 기존 비디오 소스 파일을 찾지 못했습니다. 플레이리스트가 참조하는 미디어 파일 (m2ts) 이 있는지 확인하세요",
        ["SourceConcat.DuplicateMediaWarning"] = "선택한 DVD 제목이 동일한 미디어 파일을 참조합니다: {0}. 함께 가져오면 해당 미디어 파일이 중복되고 챕터 위치가 신뢰할 수 없어집니다. 각 미디어 파일마다 제목을 하나만 선택한 다음 다시 시도하세요.",
        ["SourceConcat.OrderingTitle"] = "연결 순서",
        ["SourceConcat.RestoreOriginalQueue"] = "모든 변경 취소",
        ["SourceConcat.ExtensionMismatch"] = "연결 가져오기는 모든 파일의 확장자가 같아야 합니다.\n\n예상: {0}\n불일치 파일:\n{1}",
        ["SourceConcat.Analyzed"] = "연결 소스 분석 완료. 호환되는 파일은 {0}개입니다.\n\n모든 자막과 글꼴 파일이 제거되며, 6 단계에서 자막을 추가할 수 있습니다.",
        ["SourceConcat.IncompatibleVideo"] = "연결 소스 #{0}는 첫 번째 비디오 소스와 다릅니다.\n예상: {1}\n실제: {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "연결 소스 #{0}는 첫 번째 비디오 소스와 프레임레이트가 다릅니다.\n예상: {1}\n실제: {2}",
        ["SourceConcat.ResolutionMismatch"] = "연결 소스 #{0}는 첫 번째 비디오 소스와 해상도가 다릅니다.\n예상: {1}\n실제: {2}",
        ["SourceConcat.VariableFrameRate"] = "연결 모드는 가변 프레임레이트 (VFR) 를 직접 사용할 수 없습니다. Filter Scribe 에서 VFR→CFR 복구 필터를 추가하세요.",

        // Dialogs
        ["Dialog.SelectTitle"] = "{0} 선택",
        ["Dialog.ReplaceTitle"] = "{0} 바꾸기",
        ["Dialog.Filter.All"] = "모든 파일 (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "실행 파일 (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "DLL 파일 (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "도구 자동 가져오기",
        ["AutoImport.FoundMessage"] = "다음 검증된 실행 파일을 찾았습니다. 지금 가져올까요?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "애플리케이션 폴더에서 가져올 수 있는 도구를 찾지 못했습니다. 나중에 다시 검사하려면 설정 → 초기화 모드 → 다음 실행 시 도구 자동 가져오기를 켜세요.",
        ["AutoImport.Avx512Supported"] = "이 컴퓨터는 AVX-512 명령어 집합을 지원할 가능성이 있습니다. AVX-512 최적화 x265 빌드가 호환될 수 있습니다.\n\n포함된 x265-...-avx512.exe를 수동으로 가져와 볼 수 있습니다",
        ["AutoImport.Avx512Unsupported"] = "이 컴퓨터는 AVX-512 명령어 집합을 지원하지 않습니다.\n\n그럼에도 포함된 x265-...-avx512.exe를 수동으로 가져와 시도해 볼 수 있습니다",
        ["AutoImport.X265ManualImportRequired"] = "x265가 감지되었지만 시작 시 크래시가 발생했습니다(종료 코드 0xC000001D, 잘못된 명령) — 보통 AVX-512를 지원하지 않는 컴퓨터에서 AVX-512 빌드를 실행한 경우입니다. x265의 컴파일된 빌드는 파일 이름으로 판별할 수 없으므로 자동으로 가져오지 않았고 다른 빌드로 대체하지도 않았습니다. AVX2 빌드를 수동으로 가져오세요.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "가져오기가 {0}과 일치하지 않습니다",
        ["ConfirmProvider.ProceedToRun"] = "버전을 확인하려면 {0}을 (를) 실행할까요?",
        ["ConfirmProvider.WrongTool"] = "{0}을 (를) {1}로 가져올까요?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "업스트림 프로그램 1 개 가져옴",
        ["Checklist.Tools.Downstream"] = "다운스트림 프로그램 1 개 가져옴",
        ["Checklist.Tools.Analysis"] = "분석 프로그램 1 개 가져옴",
        ["Checklist.Tools.UpstreamPicked"] = "업스트림 프로그램 선택",
        ["Checklist.Tools.DownstreamPicked"] = "다운스트림 프로그램 선택",
        ["Checklist.Tools.AnalysisPicked"] = "분석 프로그램 선택",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "소스 분석 완료",
        ["Checklist.Tools.DependenciesPicked"] = "의존성 프로그램 선택",
        ["Checklist.Tools.VideoSourcePicked"] = "비디오 소스 또는 큐 선택",
        ["Checklist.Tools.ScriptSourcePicked"] = "스크립트 소스 선택 (VS/AVS/SVFI 업스트림)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "메타데이터 및 SEI 데이터 읽기 가능",
        ["Checklist.Source1.Progressive"] = "프로그레시브 프레임 / 비인터레이스",
        ["Checklist.Source1.BitDepth"] = "비트 깊이 12 미만 (8 또는 10, SVT-AV1 요구)",
        ["Checklist.Source1.BitDepth2"] = "비트 깊이 16 미만",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "프레임레이트가 고정 / 비가변",
        ["Checklist.Source2.AspectRatio"] = "정사각 픽셀 / 1:1 SAR",
        ["Checklist.Source2.ColorMetadata"] = "색상 매트릭스, 전송 특성, 원색 메타데이터 정상",
        ["Checklist.Source2.ChromaSubsampling"] = "크로마 서브샘플링 없음 또는 ←/↖ 방향 (SVT-AV1 요구)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "배터리 사용 아님",
        ["Checklist.Enc1.DiskSpace"] = "디스크 공간 충분",
        ["Checklist.Enc1.NumaCpuLoad"] = "선택한 NUMA 노드 CPU 부하 낮음",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "출력 파일명이 OS 에서 유효함",
        ["Checklist.Enc2.FTPFilename"] = "출력 파일명이 FTP 에서 유효할 수도 있음",
        ["Checklist.Enc2.WritePermission"] = "출력 폴더 쓰기 권한 있음",
        ["Checklist.Enc2.Overwrite"] = "출력이 기존 파일을 덮어쓰지 않음",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "AviSynth+ 경로에 LSMASHSource.dll 존재 (Avs2Yuv)",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "느린 디스크 연결 (USB2, Bluetooth 등) 피하기",
        ["Checklist.Best1.DiskThrashing"] = "디스크 스래싱 피하기 (같은 HDD 의 읽기/쓰기)",
        ["Checklist.Best1.BiosDriver"] = "최신 BIOS, 칩셋 드라이버, 디스크 펌웨어 사용",
        ["Checklist.Best1.Temperature"] = "온도: SSD/RAM 75(167) 미만, HDD 55(131) 미만",
        ["Checklist.Best1.SMR"] = "SMR HDD 에 쓰지 않음",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "최신 인코더 버전 사용",
        ["Checklist.Best2.FAT32"] = "FAT32 볼륨에 쓰지 않음",
        ["Checklist.Best2.DiskCompression"] = "출력 폴더 파일 시스템 압축 비활성화",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "ffprobe JSON 이 비어 있습니다.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "해상도 값은 양수여야 합니다.",
        ["FFProbeJsonUpdate.RootNotObject"] = "ffprobe JSON 루트가 객체가 아닙니다.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "ffprobe JSON 에서 비디오 스트림을 찾지 못했습니다.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs 는 샘플 클리핑을 지원하지 않으므로, 샘플 실행을 비활성화했습니다.",
        ["Hint.AnalyzeRunConditionDuration"] = "분석은 소스 가져오기 시 시작됩니다 (≈70～100 ms/소스, Repart 모드는 더 오래 걸립니다)",
        ["Hint.NumaCpuCheckTrigger"] = "NUMA 노드 CPU 사용량은 마우스 클릭 또는 키보드 입력 이벤트 시 업데이트됩니다.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg 는 선택 사항이지만, 비디오 프레임 미리보기와 자동 MKV 멀티플렉싱에 필요합니다",
        ["Warn.SourceCheck"] = "소스 검사 실패",

        ["ScriptQueueImport.RejectedPrefix"] = "가져오기가 거부되었습니다: 일치하지 않는 기본 이름 {0}개, 경로 불일치 {1}개.",
        ["ScriptQueueImport.DetailsHeader"] = "세부 정보:",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — 기본 이름으로 일치하는 비디오 소스를 찾을 수 없습니다",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — 기본 이름으로 일치하는 스크립트 파일을 찾을 수 없습니다",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — 인식할 수 없는 스크립트 형식이며, 소스 경로를 확인할 수 없습니다",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — \"{1}\"을 가리키며, 예상값은 \"{2}\"입니다",
        ["ScriptQueueImport.MoreCount"] = "...외 {0}개 더.",
        ["ScriptQueueImport.CountMismatchTitle"] = "스크립트 수 불일치",
        ["ScriptQueueImport.MissingSummary"] = "선택한 업스트림에 필요한 스크립트 {0}/{1}개가 누락되었습니다.",
        ["ScriptQueueImport.MissingLabel"] = "누락:",
        ["ScriptQueueImport.SourceMismatchTitle"] = "스크립트 소스 불일치",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0}개의 스크립트가 다른 비디오 소스를 참조합니다.",
        ["Hint.QueueRouteSampleClipDisabled"] = "비디오 소스 큐/연결 모드는 샘플 클리핑을 지원하지 않습니다. 샘플 실행이 비활성화되었습니다.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs 는 스크립트 생성을 지원하지 않으므로, Filter Scribe 를 비활성화했습니다.",
        ["Hint.MinDurationFilter"] = "최소 길이 필터 (초):",
        ["Hint.DurationFilterAllFiltered"] = "모든 비디오가 길이 필터로 걸러졌습니다.",
        ["Hint.DurationFilterCount"] = "{0}/{1}개의 비디오가 걸러졌습니다.",

        // Heatmap
        ["Heatmap.Cold"] = "차가움",
        ["Heatmap.Hot"] = "뜨거움",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "소스 분석 완료.",
        ["SrcAnalysis.RunAfterReplace"] = "지금 소스 분석을 실행할까요?",
        ["SrcAnalysis.Copied"] = "원본 ffprobe JSON 이 클립보드에 복사되었습니다.",

        ["ScriptGen.RunAfterReplace"] = "지금 AVS 및 VPY 스크립트를 생성할까요?",
        ["ScriptGen.ScriptsSaved"] = "저장된 스크립트:\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "소스 점검",
        ["SrcInspect.InfoMsg"] = "눈에 띄는 소스 문제가 없습니다.",
        ["SrcInspect.ErrorTitle"] = "소스 심각 문제",
        ["SrcInspect.WarnTitle"] = "소스 중간 문제",
        ["SrcInspect.MetadataP1Text"] = "소스 메타데이터를 읽을 수 없습니다. 파일이 손상되었거나 비디오 파일이 아닐 수 있으며, 이 도구는 안전한 인코딩 설정을 위해 메타데이터에 의존하므로 계속할 수 없습니다.",
        ["SrcInspect.ProgressiveP1Text"] = "이 도구는 프레임 간 패턴을 검사하여 IVTC 필터를 구성할 수 없습니다. 안내: https://iavoe.github.io/deint-ivtc-web-tutorial/HTML",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 은 12 비트 비디오를 지원하지 않습니다. SVT-AV1 이 선택되지 않았다면 경고로 처리되며 인코딩 시작 버튼은 비활성화되지 않습니다.",
        ["SrcInspect.FramerateP1Text"] = "Filter Scribe 편집기로 VFR→CFR 변환 필터를 추가하세요. VFR 을 직접 인코딩하면 오디오/비디오 싱크가 어긋날 수 있습니다.",
        ["SrcInspect.AspectRatioP1Text"] = "이 도구는 비정사각 픽셀을 보정할 수 없습니다. 계속하면 예상치 못한 영상 크기가 나올 수 있습니다. 소스를 고치려면 ffmpeg 로 FFV1 으로 트랜스코드하고 -aspect <현재 SAR>를 사용하세요.",
        ["SrcInspect.ColorMetadataP1Text"] = "색상 매트릭스, 전송 특성, 원색 메타데이터가 없으면 플레이어는 BT.709 로 되돌아가는 경우가 많지만, 유효한 값은 여러 개이며 소스에 맞는 조합은 하나뿐입니다.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "크로마 샘플 위치가 잘못되면 색 경계가 번지거나 객체 경계에서 어긋날 수 있습니다. AVC/HEVC와 달리 AV1 은 제한된 크로마 샘플 위치만 지원합니다."
    };
    private static void AddPortuguese() => Data["pt-br"] = new(Data["en"])
    {
        // Cards section headers
        ["Cards.ToolsImport"] = "Importar/substituir ferramentas",
        ["Cards.SourceValidation"] = "Validação do vídeo fonte",
        ["Cards.QueueSourceFilter"] = "Filtro de fila de fontes",
        ["Cards.QueueSourceFilterSubtitle"] = "Garante consistência da fila",
        ["Cards.ConcatSourceFilter"] = "Filtro de concatenação de fontes",
        ["Cards.ConcatSourceFilterSubtitle"] = "Garante consistência da concatenação",
        ["Cards.SrcIncompatOrCorrupted"] = "Incompatível / Corrompido (vermelho)",
        ["Cards.SrcQualityIssues"] = "Problemas de qualidade (amarelo-alaranjado)",
        ["Cards.EncPrerequisites"] = "Pré-requisitos de codificação",
        ["Cards.EncHardware"] = "Hardware",
        ["Cards.EncSoftware"] = "Software",
        ["Cards.BestPractices"] = "Boas práticas",
        ["Cards.BestHardware"] = "Hardware (auto-verificação)",
        ["Cards.BestSoftware"] = "Software (auto-verificação)",
        ["Cards.BestPracticesSubtitle"] = "Consultivo — não bloqueante",

        // Main buttons
        ["Buttons.UsageAndCompliance"] = "Uso e conformidade",
        ["Buttons.Settings"] = "Configurações",
        ["Buttons.OneClickScriptGen"] = "Gerador AVS/VS Script",
        ["Buttons.FilterScribe"] = "Abrir editor de filtros",
        ["Buttons.ShowRawJSON"] = "Mostrar JSON bruto",
        ["Buttons.AnalyzeSrcVideo"] = "Executar análise da fonte",
        ["Buttons.Fork"] = "Bifurcar",
        ["Buttons.RunSample"] = "Amostra clipe",
        ["Buttons.QueueEditor"] = "Editor de fila de espera",
        ["Buttons.RepartEditor"] = "Abrir editor de repartição",
        ["Buttons.StartEncode"] = "Iniciar codificação",
        ["Errors.ForkSnapshotLoadTitle"] = "Erro de estado do fork",
        ["Errors.ForkSnapshotLoadMessage"] = "A instância bifurcada não pôde restaurar seu estado e será fechada.\n\nDetalhes: {0}",
        ["RawAnalysis.DeleteTempTitle"] = "Excluir arquivo temporário",
        ["RawAnalysis.DeleteTempMessage"] = "O JSON de análise foi salvo em:\n{0}\n\nCancelar: manter\nConfirmar: excluir",
        ["Editor.WaitMessage"] = "Salve as alterações no editor e confirme para continuar.",
        ["EncInspect.InfoTitle"] = "Detalhes da pré-verificação do codificador",
        ["EncInspect.InfoMsg"] = "Nenhum problema de pré-verificação do codificador foi encontrado.",
        ["EncInspect.P1Title"] = "Verificação de energia",
        ["EncInspect.P1Text"] = "Detecta se o computador está funcionando na energia da bateria via SystemInformation.PowerStatus para reduzir o desgaste da bateria, prevenir desligamento inesperado e evitar queda de compressão/qualidade causada por limitação de energia.",
        ["EncInspect.P2Title"] = "Verificação de espaço em disco",
        ["EncInspect.P2Text"] = "Compara o espaço disponível em disco com o tamanho do arquivo fonte × 1.5 (fallback: 1 GiB). Garante espaço suficiente para a saída de codificação.",
        ["EncInspect.P3Title"] = "Verificação de permissão de escrita",
        ["EncInspect.P3Text"] = "Verifica o acesso de escrita no diretório de saída tentando listar arquivos. Previne falha de codificação devido a erros de permissão.",
        ["EncInspect.P4Title"] = "Verificação de sobrescrita",
        ["EncInspect.P4Text"] = "Verifica se o arquivo de saída já existe e torna a iniciação da sobrescrita dinamicamente mais difícil para prevenir perda acidental de dados.",
        ["EncInspect.P5Title"] = "Verificação do plugin L-SMASH (Avs2Yuv)",
        ["EncInspect.P5Text"] = "Verifica se LSMASHSource.dll existe em C:\\Program Files (x86)\\AviSynth+\\plugins64+\\ (não libvslsmashsource.dll) para ler quadros do vídeo fonte.",
        ["EncInspect.P6Title"] = "Verificação de carga da CPU do nó NUMA",
        ["EncInspect.P6Text"] = "Verifica se o nó NUMA atualmente selecionado para o codificador tem baixa carga recente de CPU. Carga alta é apenas consultiva e não bloqueia a codificação.",


        ["Section.SelectUpstream"] = "1. Selecionar ferramenta upstream",
        ["Section.SelectEncoder"] = "2. Selecionar codificador",
        ["Section.SelectDependencies"] = "3. Selecionar dependências",
        ["Section.ImportSrc"] = "4. Importar ou criar arquivo fonte",
        ["Section.SelectAnalytics"] = "5. Selecionar analisador de vídeo · Executar análise",
        ["Section.EncodingConfigs"] = "6. Configurações de codificação",
        ["Section.StartEncoding"] = "7. Iniciar codificação",

        ["Import.NoSelection"] = "Nenhuma seleção",
        ["Import.VersionDetectTimeoutTitle"] = "Falha na importação da ferramenta",
        ["Import.VersionDetectTimeoutMessage"] = "A importação foi rejeitada porque {0} não retornou informações de versão em 3 segundos.",
        ["Import.VersionDetectCrashTitle"] = "Falha na importação da ferramenta",
        ["Import.VersionDetectCrashMessage"] = "A importação foi rejeitada porque {0} terminou de forma anormal com o código de saída 0x{1}.",
        ["Import.VersionDetectIllegalInstructionMessage"] = "A importação foi rejeitada porque {0} falhou com 0xC000001D (instrução ilegal). Este executável exige um conjunto de instruções não suportado por esta máquina (por exemplo, uma versão AVX-512 do x265). Importe uma versão compatível com esta máquina.",

        // ItemCard separator
        ["ItemCard.Separator"] = ": ",

        // Tool card captions
        ["ToolField.Version"] = "Versão",
        ["ToolField.Name"] = "Nome",
        ["ToolField.Mode"] = "Modo",
        ["ToolField.FileName"] = "Nome do arquivo",
        ["ToolField.NumaNodes"] = "Afinidade NUMA", // i.e., upstream from node 0 to encoder at node 1 gives “0 → 1”
        ["ToolField.Threads"] = "Threads", // Value: int thread count, with ToolField.EncThreadClamp On/Off
        ["ToolField.Value"] = "Valor",
        ["ToolField.Strategy"] = "Estratégia",
        ["ToolField.MaxKeyframeGap"] = "Intervalo máx. de quadros-chave",
        ["ToolField.OtherCustomParams"] = "Outros parâmetros personalizados",

        ["Tool.Source.VideoSrc"] = "▷ Fonte de vídeo",
        ["Tool.Source.AviSynth"] = $"Fonte {LangProviderBase.AviSynth} .avs",
        ["Tool.Source.VapourSynth"] = $"Fonte {LangProviderBase.VapourSynth} .vpy",
        ["Tool.Source.Svfi"] = "Fonte SVFI .ini",
        ["Tool.Source.AviSynthQueue"] = $"📁 Fila de scripts {LangProviderBase.AVS}",
        ["Tool.Source.VapourSynthQueue"] = $"📁 Fila de scripts {LangProviderBase.VS}",
        ["Tool.Source.SvfiQueue"] = "📁 Fila de scripts SVFI",

        ["Tool.Enc.OutputSetting"] = "Nome & caminho arquivo saída",
        ["Tool.Enc.Parallelism"] = "Controle de paralelismo",
        ["Tool.Enc.EncParams"] = "Configurações de codificação",
        ["Tool.Enc.MuxTracks"] = "Adicionar legendas",

        // Source queue card
        ["SourceQueue.FilterModeTitle"] = "Executar filtro ponderado da fila?",
        ["SourceQueue.FilterModeMessage"] = "Escolha com base na estrutura da fila\n\nCancelar: Excl. introduções/trailers BDMV/M3U por votação ponderada\nConfirmar: fontes consistentes em duração similar\nUma exclusão por comparação com o primeiro stream será executada para garantir a consistência de formato\n\nPara BDMV, use BDInfo/ChapterTool para lidar com episódios sub/sobre-segmentados",
        ["SourceQueue.ImportTitle"] = "Importação da fila de fontes de vídeo",
        ["SourceQueue.ImportPrompt"] = "Importar playlist BluRay?\n\nCancelar: selecione diretamente vários arquivos de fonte de vídeo, e os arquivos escolhidos serão adicionados à fila na ordem selecionada.\nConfirmar: localize a pasta PLAYLIST com .mpls/ifo/xpl, o sistema adicionará os arquivos de mídia referenciados (m2ts) à fila na ordem da playlist.\n\nSe não tem certeza qual cluster selecionar, use o modo Repart ou uma visualização no player para confirmar",
        ["SourceQueue.SelectPlaylistFolder"] = "Selecionar a pasta BDMV PLAYLIST",
        ["SourceQueue.SelectFilesTitle"] = "Selecionar arquivos de fonte de vídeo",
        ["SourceQueue.ImportScanFailed"] = "Nenhuma playlist MPLS utilizável foi encontrada em: {0}",
        ["SourceQueue.ChapterImportFailed"] = "Falha ao ler capítulos de: {0}",
        ["SourceQueue.ChapterSourcesMissing"] = "A playlist não resolveu um arquivo de fonte de vídeo existente. Certifique-se de que os arquivos de mídia (m2ts) referenciados pela playlist estão presentes",
        ["SourceQueue.DuplicateMediaWarning"] = "Os títulos de DVD selecionados referenciam o mesmo arquivo de mídia: {0}. Importá-los juntos duplicaria esse arquivo de mídia e tornaria as posições dos capítulos não confiáveis. Selecione apenas um título por arquivo de mídia e tente novamente.",

        ["SourceConcat.SelectFilesTitle"] = "Selecionar arquivos de vídeo para concatenação",
        ["SourceConcat.ImportTitle"] = "Importação da fonte de concatenação",
        ["SourceConcat.ImportPrompt"] = "Importar playlist BluRay?\n\nCancelar: selecione diretamente vários arquivos de fonte de vídeo, e os arquivos escolhidos serão adicionados à concatenação na ordem selecionada.\nConfirmar: localize a pasta PLAYLIST com .mpls/ifo/xpl, o sistema adicionará os arquivos de mídia referenciados (m2ts) à concatenação na ordem da playlist.\n\nSe não tem certeza qual cluster selecionar, use o modo Repart ou uma visualização no player para confirmar",
        ["SourceConcat.SelectPlaylistFolder"] = "Selecionar a pasta BDMV PLAYLIST",
        ["SourceConcat.ImportScanFailed"] = "Nenhuma playlist MPLS utilizável foi encontrada em: {0}",
        ["SourceConcat.ChapterImportFailed"] = "Falha ao ler capítulos de: {0}",
        ["SourceConcat.ChapterSourcesMissing"] = "A playlist não resolveu um arquivo de fonte de vídeo existente. Certifique-se de que os arquivos de mídia (m2ts) referenciados pela playlist estão presentes",
        ["SourceConcat.DuplicateMediaWarning"] = "Os títulos de DVD selecionados referenciam o mesmo arquivo de mídia: {0}. Importá-los juntos duplicaria esse arquivo de mídia e tornaria as posições dos capítulos não confiáveis. Selecione apenas um título por arquivo de mídia e tente novamente.",
        ["SourceConcat.OrderingTitle"] = "Ordem de concatenação",
        ["SourceConcat.RestoreOriginalQueue"] = "Desfazer todas as alterações",
        ["SourceConcat.ExtensionMismatch"] = "A importação por concatenação requer que todos os arquivos tenham a mesma extensão.\n\nEsperado: {0}\nArquivos incompatíveis:\n{1}",
        ["SourceConcat.Analyzed"] = "Análise da fonte de concatenação concluída. {0} arquivo(s) compatível(is).\n\nTodas as legendas e arquivos de fonte serão descartados, a etapa 6 permite adicionar legendas.",
        ["SourceConcat.IncompatibleVideo"] = "A fonte de concatenação #{0} difere da primeira fonte de vídeo.\nEsperado: {1}\nAtual: {2}",
        ["SourceConcat.IncompatibleFrameRate"] = "A fonte de concatenação #{0} tem uma taxa de quadros diferente da primeira fonte de vídeo.\nEsperado: {1}\nAtual: {2}",
        ["SourceConcat.ResolutionMismatch"] = "A fonte de concatenação #{0} tem uma resolução diferente da primeira fonte de vídeo.\nEsperado: {1}\nAtual: {2}",
        ["SourceConcat.VariableFrameRate"] = "O modo Concat não pode usar taxa de quadros variável (VFR) diretamente. Adicione um filtro de reparo VFR→CFR no editor de filtros.",

        // Dialogs
        ["Dialog.SelectTitle"] = "Selecionar {0}",
        ["Dialog.ReplaceTitle"] = "Substituir {0}",
        ["Dialog.Filter.All"] = "Todos os arquivos (*.*)|*.*",
        ["Dialog.Filter.Exe"] = "Arquivos executáveis (*.exe)|*.exe",
        ["Dialog.Filter.Dll"] = "Arquivos DLL (*.dll)|*.dll",

        // Confirmation dialog texts

        // Auto tool import
        ["AutoImport.Title"] = "Importação automática de ferramentas",
        ["AutoImport.FoundMessage"] = "Detectados os seguintes arquivos executáveis verificados. Importá-los agora?\n\n{0}",
        ["AutoImport.NotFoundMessage"] = "Nenhuma ferramenta importável foi detectada no diretório deste aplicativo. Para verificar posteriormente, habilite Configurações → Modo de Inicialização → Auto-importar ferramentas na próxima execução.",
        ["AutoImport.Avx512Supported"] = "Este computador provavelmente suporta o conjunto de instruções AVX-512. A compilação do x265 otimizada para AVX-512 pode ser compatível.\n\nVocê pode tentar importar manualmente o x265-...-avx512.exe incluído",
        ["AutoImport.Avx512Unsupported"] = "Este computador NÃO suporta o conjunto de instruções AVX-512.\n\nAinda assim, você pode tentar importar manualmente o x265-...-avx512.exe incluído",
        ["AutoImport.X265ManualImportRequired"] = "O x265 foi detectado, mas falhou ao iniciar (código de saída 0xC000001D, instrução ilegal) — normalmente um build AVX-512 sendo executado em uma máquina sem AVX-512. Como o build compilado do x265 não pode ser determinado pelo nome do arquivo, ele NÃO foi importado automaticamente e nenhum outro build foi substituído. Importe manualmente um build AVX2.",

        // Confirmation provider messages (with {0} / {1} format placeholders)
        ["ConfirmProvider.SuspiciousImportTitle"] = "A importação não corresponde a {0}",
        ["ConfirmProvider.ProceedToRun"] = "Prosseguir para executar {0} para obter sua versão?",
        ["ConfirmProvider.WrongTool"] = "Importar {0} como {1}?",

        // Checklist - Tools
        ["Checklist.Tools.Upstream"] = "Um programa upstream importado",
        ["Checklist.Tools.Downstream"] = "Um programa downstream importado",
        ["Checklist.Tools.Analysis"] = "Um programa de análise importado",
        ["Checklist.Tools.UpstreamPicked"] = "Clique para selecionar um programa upstream",
        ["Checklist.Tools.DownstreamPicked"] = "Clique para selecionar um programa downstream",
        ["Checklist.Tools.AnalysisPicked"] = "Clique para selecionar um programa de análise",
        ["Checklist.Tools.CompleteSourceAnalysis"] = "Completar análise da fonte",
        ["Checklist.Tools.DependenciesPicked"] = "Clique para selecionar um programa de dependência",
        ["Checklist.Tools.VideoSourcePicked"] = "Clique para selecionar fonte de vídeo ou fila",
        ["Checklist.Tools.ScriptSourcePicked"] = "Clique para selecionar uma fonte de script (upstream VS/AVS/SVFI)",

        // Checklist - Source Validation 1 (Severe)
        ["Checklist.Source1.Metadata"] = "Metadados e dados SEI são legíveis",
        ["Checklist.Source1.Progressive"] = "Quadros de vídeo progressivos / não entrelaçados",
        ["Checklist.Source1.BitDepth"] = "Profundidade de bits é menor que 12 (8 ou 10, requisito SVT-AV1)",
        ["Checklist.Source1.BitDepth2"] = "Profundidade de bits é menor que 16",

        // Checklist - Source Validation 2 (Moderate)
        ["Checklist.Source2.Framerate"] = "Taxa de quadros é constante / não variável",
        ["Checklist.Source2.AspectRatio"] = "Proporção de pixel quadrado / 1:1 SAR",
        ["Checklist.Source2.ColorMetadata"] = "Matriz de cor, transferência, metadados de primários estão normais",
        ["Checklist.Source2.ChromaSubsampling"] = "Sem subamostragem de croma ou em direção \u2190/\u2196 (requisito SVT-AV1)",

        // Checklist - Encoding Prerequisites 1 (Hardware)
        ["Checklist.Enc1.NotOffGrid"] = "Não está fora da rede / ligado à tomada",
        ["Checklist.Enc1.DiskSpace"] = "Disponibilidade suficiente de espaço em disco",
        ["Checklist.Enc1.NumaCpuLoad"] = "Carga da CPU do nó NUMA selecionado está baixa",

        // Checklist - Encoding Prerequisites 2 (Software)
        ["Checklist.Enc2.OSFilename"] = "Nome do arquivo de saída é válido para o SO",
        ["Checklist.Enc2.FTPFilename"] = "Nome do arquivo de saída pode ser válido para FTP (Pseudo-UTF-8)",
        ["Checklist.Enc2.WritePermission"] = "Permissão de escrita na pasta de saída",
        ["Checklist.Enc2.Overwrite"] = "Saída não sobrescreve arquivo existente",
        ["Checklist.Enc2.LsmashForAvs2Yuv"] = "LSMASHSource.dll no caminho do AviSynth+ (Avs2Yuv)",

        // Checklist - Best Practices 1 (Hardware)
        ["Checklist.Best1.SlowDisk"] = "Evitar conexão de disco lenta (USB2, Bluetooth, etc.)",
        ["Checklist.Best1.DiskThrashing"] = "Evitar thrashing de disco (leitura e gravação no mesmo HDD)",
        ["Checklist.Best1.BiosDriver"] = "Usar BIOS, driver do chipset e firmware do disco mais recentes",
        ["Checklist.Best1.Temperature"] = "°C (°F): SSD, RAM abaixo de 75 (167), HDD abaixo de 55 (131)",
        ["Checklist.Best1.SMR"] = "Não gravar em um HDD SMR",

        // Checklist - Best Practices 2 (Software)
        ["Checklist.Best2.EncoderVersion"] = "Usar versão mais recente do codificador",
        ["Checklist.Best2.FAT32"] = "Não gravar em um volume FAT32",
        ["Checklist.Best2.DiskCompression"] = "A pasta de saída desabilita a compressão de disco do sistema de arquivos",

        // FilterScribeModal

        // FFProbeJsonUpdateResolver
        ["FFProbeJsonUpdate.JsonEmpty"] = "JSON do ffprobe está vazio.",
        ["FFProbeJsonUpdate.DimensionsNotPositive"] = "Dimensões de resolução devem ser positivas.",
        ["FFProbeJsonUpdate.RootNotObject"] = "Raiz do JSON do ffprobe não é um objeto.",
        ["FFProbeJsonUpdate.NoVideoStream"] = "Nenhum stream de vídeo encontrado no JSON do ffprobe.",

        // FilenameScribeModal

        // Hints
        ["Hint.SVFIClipDisabled"] = "OneLineShotArgs não suporta clipping de amostra; botão Executar Amostra desabilitado.",
        ["Hint.AnalyzeRunConditionDuration"] = "A análise começa na importação da fonte (≈70～100 ms/fonte, o modo Repart é mais demorado)",
        ["Hint.NumaCpuCheckTrigger"] = "O uso da CPU do nó NUMA é atualizado em eventos de clique do mouse ou entrada do teclado.",
        ["Hint.FFmpegOptionalBut"] = "FFmpeg é opcional, mas necessário para visualização de quadros de vídeo e muxing automático de MKV",
        ["Warn.SourceCheck"] = "Falha na verificação da fonte",

        ["ScriptQueueImport.RejectedPrefix"] = "Importação rejeitada: {0} nome(s) base sem correspondência, {1} caminho(s) incompatível(is).",
        ["ScriptQueueImport.DetailsHeader"] = "Detalhes:",
        ["ScriptQueueImport.DetailNoMatch"] = "'{0}' — nenhuma fonte de vídeo correspondente pelo nome base",
        ["ScriptQueueImport.DetailNoScript"] = "'{0}' — nenhum arquivo de script correspondente pelo nome base",
        ["ScriptQueueImport.DetailUnreadable"] = "'{0}' — formato de script não reconhecido, não é possível verificar o caminho da fonte",
        ["ScriptQueueImport.DetailMismatch"] = "'{0}' — refere \"{1}\", esperado \"{2}\"",
        ["ScriptQueueImport.MoreCount"] = "...e {0} mais.",
        ["ScriptQueueImport.CountMismatchTitle"] = "Contagem de scripts incompatível",
        ["ScriptQueueImport.MissingSummary"] = "{0} de {1} scripts estão ausentes para o upstream selecionado.",
        ["ScriptQueueImport.MissingLabel"] = "Ausentes:",
        ["ScriptQueueImport.SourceMismatchTitle"] = "Fonte de script incompatível",
        ["ScriptQueueImport.SourceMismatchSummary"] = "{0} script(s) referencia(m) uma fonte de vídeo diferente.",
        ["Hint.QueueRouteSampleClipDisabled"] = "Os modos de fila/concatenação de fontes de vídeo não suportam clipping de amostra. Executar Amostra foi desabilitado.",
        ["Hint.FilterScribeDisabled"] = "OneLineShotArgs não suporta geração de scripts; o editor de filtros está desabilitado.",
        ["Hint.MinDurationFilter"] = "Filtro de duração mínima (s):",
        ["Hint.DurationFilterAllFiltered"] = "Todos os vídeos filtrados pelo filtro de duração.",
        ["Hint.DurationFilterCount"] = "{0} de {1} vídeos filtrados.",

        // Heatmap
        ["Heatmap.Cold"] = "Frio",
        ["Heatmap.Hot"] = "Quente",

        // Source analysis result ConfirmationModal
        ["SrcAnalysis.Completed"] = "Análise da fonte concluída.",
        ["SrcAnalysis.RunAfterReplace"] = "Executar análise da fonte agora?",
        ["SrcAnalysis.Copied"] = "JSON bruto do ffprobe copiado para a área de transferência.",

        ["ScriptGen.RunAfterReplace"] = "Gerar scripts AVS e VPY agora?",
        ["ScriptGen.ScriptsSaved"] = "Scripts salvos:\n{0}",

        // InspectSrcProblems modal texts
        ["SrcInspect.InfoTitle"] = "Verificação da fonte",
        ["SrcInspect.InfoMsg"] = "Nenhum problema óbvio da fonte foi encontrado.",
        ["SrcInspect.ErrorTitle"] = "Problemas graves da fonte",
        ["SrcInspect.WarnTitle"] = "Problemas moderados da fonte",
        ["SrcInspect.MetadataP1Text"] = "Os metadados da fonte não podem ser lidos. O arquivo pode estar corrompido ou não é um arquivo de vídeo; a codificação não pode continuar porque esta ferramenta depende de metadados para escolher parâmetros de codificação seguros.",
        ["SrcInspect.ProgressiveP1Text"] = "Esta ferramenta não pode inspecionar padrões entre quadros para configurar filtros IVTC. Consulte https://iavoe.github.io/deint-ivtc-web-tutorial/HTML para orientação.",
        ["SrcInspect.BitDepthP1Text"] = "SVT-AV1 não suporta vídeo de 12 bits. Se SVT-AV1 não estiver selecionado, este problema é tratado como um aviso e não desabilita o botão Iniciar Codificação.",
        ["SrcInspect.FramerateP1Text"] = "Use o editor de filtros para adicionar filtro de conversão VFR→CFR. Codificar VFR diretamente pode causar dessincronização áudio/vídeo ao longo do tempo.",
        ["SrcInspect.AspectRatioP1Text"] = "Esta ferramenta não pode compensar pixels não quadrados. Continuar pode produzir dimensões de vídeo inesperadas. Para corrigir a fonte, transcodifique para FFV1 com ffmpeg via -aspect <SAR-atual>.",
        ["SrcInspect.ColorMetadataP1Text"] = "Players frequentemente recorrem a BT.709 quando os metadados de matriz de cor, características de transferência ou primárias de cor estão ausentes, mas existem múltiplos valores válidos e apenas um conjunto está correto para a fonte.",
        ["SrcInspect.ChromaSubsamplingP1Text"] = "Local de amostra de croma incorreto pode desfocar bordas coloridas ou afastá-las das bordas dos objetos. Diferente de AVC e HEVC, AV1 suporta apenas um conjunto limitado de locais de amostra de croma."
    };

    [Conditional("DEBUG")]
    public void ValidateMissingTranslations()
        => ValidateMissingTranslations(LanguageCode);

    [Conditional("DEBUG")]
    public static void ValidateMissingTranslations(string languageCode)
    {
        Dictionary<string, string> baseline = Data["en"];
        string resolvedLanguageCode = Data.ContainsKey(languageCode) ? languageCode : "en";
        if (string.Equals(resolvedLanguageCode, "en", StringComparison.OrdinalIgnoreCase)) return;

        Dictionary<string, string> target = Data[resolvedLanguageCode];

        foreach (string key in baseline.Keys)
        {
            if (!target.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
                throw new MissingTranslationException(nameof(UILangProvider), resolvedLanguageCode, key);
        }
    }

    public UILangProvider(string languageCode) : base(languageCode, Data)
    {
        bool hasChanged = Current is null ||
            !string.Equals(Current.LanguageCode, LanguageCode, StringComparison.OrdinalIgnoreCase);
        Current = this;
        if (hasChanged) CurrentChanged?.Invoke();
    }

    public static void SetLanguage(string languageCode) => _ = new UILangProvider(languageCode);
}
