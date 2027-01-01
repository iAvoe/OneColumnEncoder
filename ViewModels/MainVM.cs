using OneColumnEncoder.Commands.SaveLoad;
using OneColumnEncoder.ConcatManagement;
using OneColumnEncoder.Models.Analysis;
using OneColumnEncoder.Models.Encoding;
using OneColumnEncoder.QueueManagement;
using OneColumnEncoder.RepartManagement;
using OneColumnEncoder.ScriptGeneration;
using OneColumnEncoder.ToolManagement;
using OneColumnEncoder.Validation;
using System.Collections.Specialized;
using System.IO;
using static OneColumnEncoder.Models.JsonProviderM;
// Important: No string matching. Expect all strings changes eventually, match the key instead
namespace OneColumnEncoder.ViewModels;

public class MainVM : BaseVM
{
    private static string ForkButtonText => UICaptionProvider.Buttons.Fork;
    private readonly AppDataM _appDataM;
    private readonly AppConfM _appConfM;
    private readonly ModalNavS _modalNavS;
    private readonly VideoAnalysisM _srcVideoAnalysis = new();
    private readonly ToolItemCardVM? _outputSettingCard;
    private readonly ToolItemCardVM? _muxTracksCard;
    private readonly SrcQueueState _SrcQueue;
    private readonly SrcConcatState _SrcConcat;
    private readonly SrcRepartState _SrcRepart;
    private readonly Dictionary<string, List<MuxTrackM>> _muxTracksBySource = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxResolutionDimension = 65535;
    private string _scriptScribeFFmpegFilterArgs = string.Empty;
    private string _repartAvsFilterInput = string.Empty;
    private string _repartVpyFilterInput = string.Empty;
    private bool _isDurationFilterEnabled;
    private int _minVideoDurationSeconds = 30;
    #region MiniItemCard state
    private bool _isMiniUpstreamsZone;
    private bool _isMiniEncodersZone;
    private bool _isMiniAnalyticsZone;
    private bool _isMiniDependenciesZone;
    private bool _isMiniVideoSrcImportZone;
    private bool _isMiniScriptSrcImportZone;
    private bool _isMiniEncodingConfZone;
    private bool _isMiniBestPracticesCard;
    private bool _isMiniToolsImportCard;
    private bool _isMiniStartEncodingZone;

    #endregion
    private string _upstreamsZoneSelectedPath = string.Empty;
    private string _encodersZoneSelectedPath = string.Empty;
    private string _analyticsZoneSelectedPath = string.Empty;
    private string _dependenciesZoneSelectedPath = string.Empty;
    private string _videoSrcImportZoneSelectedPath = string.Empty;
    private string _activeScriptSrcImportZoneSelectedPath = string.Empty;
    private string _encodingConfZoneSelectedPath = string.Empty;

    // Groups of Card or other element UIs
    public ObservableCollection<ToolItemCardVM> UpstreamsZone { get; }
    public ObservableCollection<ToolItemCardVM> EncodersZone { get; }
    public ObservableCollection<ToolItemCardVM> AnalyticsZone { get; } // A-D separated for dual single-select
    public ObservableCollection<ToolItemCardVM> DependenciesZone { get; }
    public ObservableCollection<ToolItemCardVM> VideoSrcImportZone { get; } // V-S separated for dual single-select
    public ObservableCollection<ToolItemCardVM> ScriptSrcImportZone { get; }
    public ObservableCollection<ToolItemCardVM> QueueScriptSrcImportZone { get; }
    public ObservableCollection<ToolItemCardVM> EncodingConfZone { get; }
    private ObservableCollection<ToolItemCardVM> _activeScriptSrcImportZone = null!;
    public ObservableCollection<ToolItemCardVM> ActiveScriptSrcImportZone
    {
        get => _activeScriptSrcImportZone;
        private set
        {
            ObservableCollection<ToolItemCardVM>? previousZone = _activeScriptSrcImportZone;
            if (!SetProperty(ref _activeScriptSrcImportZone, value)) return;

            // The first assignment happens before all startup state is ready; only rewire after a previous zone exists.
            if (previousZone != null)
            {
                UnsubZoneItemsCollectionChanged(previousZone);
                SubZoneItemsCollectionChanged(value);
                RefreshAllZoneSelectedPaths();
            }
        }
    }
    // Cmds and buttons
    public OpenUsagesCmd OpenUsages { get; }
    public OpenAppConfCmd OpenAppConf { get; }
    #region MiniItemCard Commands
    public ActionCmd ToggleMiniUpstreamsZoneCmd { get; }
    public ActionCmd ToggleMiniEncodersZoneCmd { get; }
    public ActionCmd ToggleMiniAnalyticsZoneCmd { get; }
    public ActionCmd ToggleMiniDependenciesZoneCmd { get; }
    public ActionCmd ToggleMiniVideoSrcImportZoneCmd { get; }
    public ActionCmd ToggleMiniScriptSrcImportZoneCmd { get; }
    public ActionCmd ToggleMiniEncodingConfZoneCmd { get; }
    public ActionCmd ToggleMiniBestPracticesCardCmd { get; }
    public ActionCmd ToggleMiniToolsImportCardCmd { get; }
    public ActionCmd ToggleMiniStartEncodingZoneCmd { get; }
    #endregion
    public OneClickScriptGenCmd OneClickScriptGen { get; }
    public OpenFilterScribeCmd OpenFilterScribe { get; }
    public OpenMuxTracksCmd OpenMuxTracks { get; }
    public static string MuxTracksText => MuxLangProvider.Current["MuxTracks.WindowButton"];
    public OpenRawAnalysisCmd OpenRawAnalysis { get; } // Open (ffprobe JSON) in defined text editor, fallback to notepad
    public AnalyzeSrcVideoCmd AnalyzeSrcVideo { get; } // Maybe add mediaInfo analysis in future, but ffprobe alone will do
    public OpenSampleClipCmd SampleClip { get; }
    public StartEncCmd StartEncode { get; }
    public SelectToolCmd SelectTool { get; } // ItemCard select on click
    public ButtonGroupVM OpenAppConfButtons { get; } // OpenUsages & OpenAppConf
    public ButtonGroupVM FilterScbButtons { get; } // OneClickScriptGen, OpenFilterScribe, OpenQueueEditor
    public ButtonGroupVM AnalyzeSrcButtons { get; } // AnalyzeSrcVideo & ShowRawJSON
    public ButtonGroupVM EncStartButtons { get; }
    public ValidationActionGroupVM SrcValGroup { get; private set; } = null!;
    public ValidationActionGroupVM EncTermsValGroup { get; private set; } = null!;
    private bool _importedToolZonesSubscribed;
    // Checklist Card UIs
    public ToolsImportCardVM ToolsImportCard { get; }
    public SrcCheckCardVM SrcValCard { get; } = new(); // SrcValGroup
    public EncTermsCardVM EncTermsValCard { get; } = new(); // EncTermsValGroup
    public QueueSrcFilterCardVM QueueSrcFilterCard { get; } = new();
    public ConcatCheckCardVM ConcatCheckCard { get; } = new();
    public RepartCheckCardVM RepartCheckCard { get; } = new();
    public BestPracsSelfCheckCardVM BestPracticesCard { get; } = new();
    private SrcCheckCardVM _activeSrcValidationCard = null!;
    public SrcCheckCardVM ActiveSrcValidationCard
    {
        get => _activeSrcValidationCard;
        private set
        {
            if (!SetProperty(ref _activeSrcValidationCard, value)) return;
            if (SrcValGroup != null) SrcValGroup.Card = value;
        }
    }

    // SectionHeader refreshes this dynamic lookup when the global language changes.
    private readonly LocalizedTextLookup _sectionTexts = new(new Dictionary<string, Func<string>>
    {
        ["SelectUpstream"] = () => UICaptionProvider.Sections.SelectUpstream,
        ["SelectEncoder"] = () => UICaptionProvider.Sections.SelectEncoder,
        ["SelectAnalytics"] = () => UICaptionProvider.Sections.SelectAnalytics,
        ["SelectDependencies"] = () => UICaptionProvider.Sections.SelectDependencies,
        ["ImportSource"] = () => UICaptionProvider.Sections.ImportSource,
        ["EncodingConfigs"] = () => UICaptionProvider.Sections.EncodingConfigs,
        ["StartEncoding"] = () => UICaptionProvider.Sections.StartEncoding
    });

    public LocalizedTextLookup SectionTexts => _sectionTexts;

    public static string SVFIClipDisabledHintText => UICaptionProvider.Hints.SVFIClipDisabled;
    public static string AnalyzeNeedsSrcText => UICaptionProvider.Hints.AnalyzeNeedsSource;
    public static string NumaCpuCheckHintText => UICaptionProvider.Hints.NumaCpuCheckTrigger;
    public static string FfmpegOptionalHintText => UICaptionProvider.Hints.FfmpegOptional;
    private string _minDurationFilterText = "";
    public string MinDurationFilterText
    {
        get => _minDurationFilterText;
        set => SetProperty(ref _minDurationFilterText, value);
    }

    public sealed class LocalizedTextLookup(IReadOnlyDictionary<string, Func<string>> getters)
    {
        private readonly IReadOnlyDictionary<string, Func<string>> _getters = getters;

        public string this[string key] => _getters.TryGetValue(key, out Func<string>? getter)
            ? getter()
            : key;
    }
    private bool _isOverlayVisible;
    private int _overlayBlockCount;
    public bool IsOverlayVisible
    {
        get => _isOverlayVisible;
        set => SetProperty(ref _isOverlayVisible, value);
    }
    private bool _isEncoding;
    public bool IsEncoding
    {
        get => _isEncoding;
        set => SetProperty(ref _isEncoding, value);
    }
    // Hide SVFI hint when unselected
    private bool _svfiClipDisabledHintVisible;
    public bool SVFIClipDisabledHintVisible
    {
        get => _svfiClipDisabledHintVisible;
        set => SetProperty(ref _svfiClipDisabledHintVisible, value);
    }

    #region MiniItemCard Properties
    public bool IsMiniUpstreamsZone
    {
        get => _isMiniUpstreamsZone;
        set => SetProperty(ref _isMiniUpstreamsZone, value);
    }

    public string ToggleMiniUpstreamsZoneText =>
        IsMiniUpstreamsZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public bool IsMiniEncodersZone
    {
        get => _isMiniEncodersZone;
        set => SetProperty(ref _isMiniEncodersZone, value);
    }

    public bool IsMiniAnalyticsZone
    {
        get => _isMiniAnalyticsZone;
        set => SetProperty(ref _isMiniAnalyticsZone, value);
    }

    public bool IsMiniDependenciesZone
    {
        get => _isMiniDependenciesZone;
        set => SetProperty(ref _isMiniDependenciesZone, value);
    }

    public bool IsMiniVideoSrcImportZone
    {
        get => _isMiniVideoSrcImportZone;
        set => SetProperty(ref _isMiniVideoSrcImportZone, value);
    }

    public bool IsMiniScriptSrcImportZone
    {
        get => _isMiniScriptSrcImportZone;
        set => SetProperty(ref _isMiniScriptSrcImportZone, value);
    }

    public bool IsMiniEncodingConfZone
    {
        get => _isMiniEncodingConfZone;
        set => SetProperty(ref _isMiniEncodingConfZone, value);
    }

    public bool IsMiniBestPracticesCard
    {
        get => _isMiniBestPracticesCard;
        set => SetProperty(ref _isMiniBestPracticesCard, value);
    }

    public bool IsMiniToolsImportCard
    {
        get => _isMiniToolsImportCard;
        set => SetProperty(ref _isMiniToolsImportCard, value);
    }

    public bool IsMiniStartEncodingZone
    {
        get => _isMiniStartEncodingZone;
        set => SetProperty(ref _isMiniStartEncodingZone, value);
    }

    public string ToggleMiniEncodersZoneText =>
        IsMiniEncodersZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniAnalyticsZoneText =>
        IsMiniAnalyticsZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniDependenciesZoneText =>
        IsMiniDependenciesZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniVideoSrcImportZoneText =>
        IsMiniVideoSrcImportZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniScriptSrcImportZoneText =>
        IsMiniScriptSrcImportZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniEncodingConfZoneText =>
        IsMiniEncodingConfZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniBestPracticesCardText =>
        IsMiniBestPracticesCard
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniToolsImportCardText =>
        IsMiniToolsImportCard
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public string ToggleMiniStartEncodingZoneText =>
        IsMiniStartEncodingZone
            ? UILangProvider.Current["Expand"]
            : UILangProvider.Current["Collapse"];

    public bool IsDurationFilterEnabled
    {
        get => _isDurationFilterEnabled;
        set
        {
            if (SetProperty(ref _isDurationFilterEnabled, value))
            {
                _appDataM.IsDurationFilterEnabled = value;
                _appDataM.Save();
                RefreshDurationFilterStatus();
            }
        }
    }

    public int MinVideoDurationSeconds
    {
        get => _minVideoDurationSeconds;
        set
        {
            if (SetProperty(ref _minVideoDurationSeconds, value))
            {
                _appDataM.MinVideoDurationSeconds = value;
                _appDataM.Save();
                RefreshDurationFilterStatus();
            }
        }
    }

    public bool IsDurationFilterVisible => GetActiveSrcRoute() == SrcRouteKind.Queue;

    public static string[] DurationTickLabels => ["10s", "70s", "130s", "190s", "250s", "310s"];

    private string _durationFilterStatusText = "";
    public string DurationFilterStatusText
    {
        get => _durationFilterStatusText;
        set => SetProperty(ref _durationFilterStatusText, value);
    }

    private bool _isDurationFilterStatusVisible;
    public bool IsDurationFilterStatusVisible
    {
        get => _isDurationFilterStatusVisible;
        set => SetProperty(ref _isDurationFilterStatusVisible, value);
    }

    #endregion

    public string UpstreamsZoneSelectedPath
    {
        get => _upstreamsZoneSelectedPath;
        set => SetProperty(ref _upstreamsZoneSelectedPath, value);
    }

    public string EncodersZoneSelectedPath
    {
        get => _encodersZoneSelectedPath;
        set => SetProperty(ref _encodersZoneSelectedPath, value);
    }

    public string AnalyticsZoneSelectedPath
    {
        get => _analyticsZoneSelectedPath;
        set => SetProperty(ref _analyticsZoneSelectedPath, value);
    }

    public string DependenciesZoneSelectedPath
    {
        get => _dependenciesZoneSelectedPath;
        set => SetProperty(ref _dependenciesZoneSelectedPath, value);
    }

    public string VideoSrcImportZoneSelectedPath
    {
        get => _videoSrcImportZoneSelectedPath;
        set => SetProperty(ref _videoSrcImportZoneSelectedPath, value);
    }

    public string ActiveScriptSrcImportZoneSelectedPath
    {
        get => _activeScriptSrcImportZoneSelectedPath;
        set => SetProperty(ref _activeScriptSrcImportZoneSelectedPath, value);
    }

    public string EncodingConfZoneSelectedPath
    {
        get => _encodingConfZoneSelectedPath;
        set => SetProperty(ref _encodingConfZoneSelectedPath, value);
    }

    private ObservableCollection<ToolItemCardVM>[] AllImportedToolZones =>
        [UpstreamsZone, EncodersZone, AnalyticsZone, DependenciesZone];

    #region Constructor
    public MainVM(OpenAppConfCmd openAppConf, OpenUsagesCmd openUsages, AppDataM appDataM, AppConfM appConfM, ModalNavS modalNavS)
    {
        // Capture persistent models and restore UI collapse state before commands bind to them.
        _appDataM = appDataM;
        _appConfM = appConfM;
        _modalNavS = modalNavS;
        #region MiniItemCard Init
        _isMiniUpstreamsZone = _appDataM.IsMiniUpstreamsZone ?? false;
        _isMiniEncodersZone = _appDataM.IsMiniEncodersZone ?? false;
        _isMiniAnalyticsZone = _appDataM.IsMiniAnalyticsZone ?? false;
        _isMiniDependenciesZone = _appDataM.IsMiniDependenciesZone ?? false;
        _isMiniVideoSrcImportZone = _appDataM.IsMiniVideoSrcImportZone ?? false;
        _isMiniScriptSrcImportZone = _appDataM.IsMiniScriptSrcImportZone ?? false;
        _isMiniEncodingConfZone = _appDataM.IsMiniEncodingConfZone ?? false;
        _isMiniBestPracticesCard = _appDataM.IsMiniBestPracticesCard ?? false;
        _isMiniToolsImportCard = _appDataM.IsMiniToolsImportCard ?? false;
        _isMiniStartEncodingZone = _appDataM.IsMiniStartEncodingZone ?? false;
        _isDurationFilterEnabled = _appDataM.IsDurationFilterEnabled ?? false;
        _minVideoDurationSeconds = _appDataM.MinVideoDurationSeconds ?? 30;
        RestoreMuxTracksFromAppDataM();
        OpenAppConf = openAppConf;
        OpenUsages = openUsages;

        // Build simple commands first because later UI groups reference them directly.
        SelectTool = new SelectToolCmd(this);
        ToggleMiniUpstreamsZoneCmd = new ActionCmd(_ =>
        {
            IsMiniUpstreamsZone = !IsMiniUpstreamsZone;
            _appDataM.IsMiniUpstreamsZone = IsMiniUpstreamsZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniUpstreamsZoneText));
        });
        ToggleMiniEncodersZoneCmd = new ActionCmd(_ =>
        {
            IsMiniEncodersZone = !IsMiniEncodersZone;
            _appDataM.IsMiniEncodersZone = IsMiniEncodersZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniEncodersZoneText));
        });
        ToggleMiniAnalyticsZoneCmd = new ActionCmd(_ =>
        {
            IsMiniAnalyticsZone = !IsMiniAnalyticsZone;
            _appDataM.IsMiniAnalyticsZone = IsMiniAnalyticsZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniAnalyticsZoneText));
        });
        ToggleMiniDependenciesZoneCmd = new ActionCmd(_ =>
        {
            IsMiniDependenciesZone = !IsMiniDependenciesZone;
            _appDataM.IsMiniDependenciesZone = IsMiniDependenciesZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniDependenciesZoneText));
        });
        ToggleMiniVideoSrcImportZoneCmd = new ActionCmd(_ =>
        {
            IsMiniVideoSrcImportZone = !IsMiniVideoSrcImportZone;
            _appDataM.IsMiniVideoSrcImportZone = IsMiniVideoSrcImportZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniVideoSrcImportZoneText));
        });
        ToggleMiniScriptSrcImportZoneCmd = new ActionCmd(_ =>
        {
            IsMiniScriptSrcImportZone = !IsMiniScriptSrcImportZone;
            _appDataM.IsMiniScriptSrcImportZone = IsMiniScriptSrcImportZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniScriptSrcImportZoneText));
        });
        ToggleMiniEncodingConfZoneCmd = new ActionCmd(_ =>
        {
            IsMiniEncodingConfZone = !IsMiniEncodingConfZone;
            _appDataM.IsMiniEncodingConfZone = IsMiniEncodingConfZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniEncodingConfZoneText));
        });
        ToggleMiniBestPracticesCardCmd = new ActionCmd(_ =>
        {
            IsMiniBestPracticesCard = !IsMiniBestPracticesCard;
            _appDataM.IsMiniBestPracticesCard = IsMiniBestPracticesCard;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniBestPracticesCardText));
        });
        ToggleMiniToolsImportCardCmd = new ActionCmd(_ =>
        {
            IsMiniToolsImportCard = !IsMiniToolsImportCard;
            _appDataM.IsMiniToolsImportCard = IsMiniToolsImportCard;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniToolsImportCardText));
        });
        ToggleMiniStartEncodingZoneCmd = new ActionCmd(_ =>
        {
            IsMiniStartEncodingZone = !IsMiniStartEncodingZone;
            _appDataM.IsMiniStartEncodingZone = IsMiniStartEncodingZone;
            _appDataM.Save();
            OnPropertyChanged(nameof(ToggleMiniStartEncodingZoneText));
        });
        #endregion
        ActiveSrcValidationCard = SrcValCard;

        // Create static card zones, then restore imported tools and cached sources.
        ToolsImportCard = new ToolsImportCardVM(modalNavS,
            exeName => BrowseHistory.GetDirectory(_appDataM, BrowseHistoryKeys.ForTool(exeName)),
            SetOverlayBlocked);
        VideoSrcImportZone = LoadZoneFromDefinitions(ToolCatalogProviderM.GetVideoSrcImportDefs(), true, false);
        _SrcQueue = new(VideoSrcImportZone);
        _SrcConcat = new(VideoSrcImportZone);
        _SrcRepart = new(VideoSrcImportZone);
        ScriptSrcImportZone = LoadZoneFromDefinitions(ToolCatalogProviderM.GetScriptSrcImportDefs(), true, false);
        QueueScriptSrcImportZone = LoadZoneFromDefinitions(ToolCatalogProviderM.GetScriptSrcImportQueueDefs(), false, false);
        ActiveScriptSrcImportZone = ScriptSrcImportZone;
        EncodingConfZone = LoadZoneFromDefinitions(ToolCatalogProviderM.GetEncSettingsDefinitions(), enableRealCheck: false);
        _outputSettingCard = EncodingConfZone.FirstOrDefault(
            t => t.DefinitionKey == "Tool.Enc.OutputSetting");
        _muxTracksCard = EncodingConfZone.FirstOrDefault(
            t => t.DefinitionKey == "Tool.Enc.MuxTracks");
        UpstreamsZone = [];
        EncodersZone = [];
        AnalyticsZone = [];
        DependenciesZone = [];
        LoadToolsFromAppDataM();
        LoadSrcsFromAppDataM();
        WireUpZoneDeleteCmds();

        // Set P2Text to desktop, then P1Text to file name
        if (_outputSettingCard != null)
        {
            string cachedOutputDirectory = NormalizeOutputDirectory(_appDataM.Encoding.OutputDirectory);
            _outputSettingCard.PropertyChanged += OnOutputSettingPropertyChanged;
            _outputSettingCard.InitializeOutputSetting(cachedOutputDirectory);
        }

        // Load saved parallelism settings onto the card
        ToolItemCardVM? parallelismCard = EncodingConfZone.FirstOrDefault(
            t => t.DefinitionKey == "Tool.Enc.Parallelism");
        if (parallelismCard != null)
            ParallelismConfVM.ApplySavedSettingsToCard(parallelismCard);

        // Build workflow commands after zones exist so delegates can resolve current selections lazily.
        OneClickScriptGen = new OneClickScriptGenCmd(
            () => GetCurrentVideoSrcPath(),
            () => ActiveScriptSrcImportZone[0],
            () => ActiveScriptSrcImportZone[1],
            UpstreamsZone,
            modalNavS,
            IsQueueRouteActive,
            GetCurrentQueueFilePaths,
            IsConcatRouteActive,
            GetConcatFilePaths,
            IsRepartRouteActive,
            GetRepartFilePaths,
            () => _srcVideoAnalysis.RawJson);
        OpenFilterScribe = new OpenFilterScribeCmd(
            modalNavS,
            () => GetCurrentVideoSrcPath(),
            () => ActiveScriptSrcImportZone[0],
            () => ActiveScriptSrcImportZone[1],
            () => FileManagementProviderM.GetPreferredScriptSrcKind(UpstreamsZone),
            GetSelectedUpstreamExeName,
            OnSrcImported,
            args => _scriptScribeFFmpegFilterArgs = args ?? string.Empty,
            () => ActiveSrcValidationCard.Checklist1.Any(
                e => e.IsEnabled && e.Status == StatusType.Error),
            () => ActiveSrcValidationCard.Checklist2.Count > 1
                && ActiveSrcValidationCard.Checklist2[1].Status == StatusType.Warning,
            () => _srcVideoAnalysis.RawJson,
            TrySrcReviser,
            () => UpstreamsZone.Any(
                t => t.IsSelected &&
                ToolDefinitionProviderM.IsImportedTool(t, "one_line_shot_args.exe")),
             IsQueueRouteActive,
             GetCurrentQueueFilePaths,
             () => IsConcatRouteActive() || IsRepartRouteActive(),
             () => IsConcatRouteActive() ? GetConcatFilePaths() : GetRepartFilePaths(),
             IsRepartRouteActive,
             (avs, vpy) =>
             {
                 _repartAvsFilterInput = avs ?? string.Empty;
                 _repartVpyFilterInput = vpy ?? string.Empty;
             },
             () => _appDataM.Tools.VspipePath,
             () => _appDataM.Tools.VspipeY4mArg,
             () => EncodingPipeline.GetSourceTotalFrames(
                 _srcVideoAnalysis.RawJson,
                 _srcVideoAnalysis.ConcatTotalFrames) ?? 0,
             () => _appDataM.Tools.Avs2yuvPath,
             () => _appDataM.Tools.Avs2pipemodPath,
             () => _appDataM.Tools.FFmpegPath,
             () => _scriptScribeFFmpegFilterArgs,
             () => _appConfM.TextEditor.TextEditorPath);
        OpenMuxTracks = new OpenMuxTracksCmd(
            modalNavS,
            GetCurrentMuxSourcePaths,
            GetMuxTracksForSource,
            () => _appDataM.Tools.FFmpegPath,
            GetSelectedFfprobePath,
            ApplyMuxTracksForSource,
            () => GetActiveSrcRoute() is SrcRouteKind.Single or SrcRouteKind.Queue or SrcRouteKind.Concat
                && !string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath)
                && File.Exists(_appDataM.Tools.FFmpegPath)
                && !string.IsNullOrWhiteSpace(GetSelectedFfprobePath())
                && File.Exists(GetSelectedFfprobePath())
                && IsAutoMuxEnabledForCurrentRoute());
        OpenRawAnalysis = new OpenRawAnalysisCmd(
            _srcVideoAnalysis, _appConfM, modalNavS);
        AnalyzeSrcVideo = new AnalyzeSrcVideoCmd(
            GetSelectedFfprobePath,
            GetSelectedVideoSrcPath,
            _srcVideoAnalysis,
            () => ActiveSrcValidationCard,
            modalNavS,
            IsQueueRouteActive,
            GetCurrentQueueFilePaths,
            OnSrcQueueAccepted,
            OnSrcAnalysisCompleted,
            () =>
            { // On source analysis complete
                UpdateAnalyzeSrcButtonsState();
                UpdateEncStartButtonsState();
            },
            IsConcatRouteActive,
            GetConcatFilePaths,
            OnSrcConcatAcceptedFiles,
            OnSrcAnalysisFinished);
        SampleClip = new OpenSampleClipCmd(
            modalNavS,
            appConfM,
            BuildEncodingPipelineRequest,
            _srcVideoAnalysis,
            () => GetActiveSrcRoute() != SrcRouteKind.Single);
        StartEncode = new StartEncCmd(
            BuildEncodingPipelineRequest,
            modalNavS,
            appConfM,
            IsQueueRouteActive,
            GetCurrentQueueJsonPath,
            BuildQueueEncodingPipelineRequests,
            IsQueueRouteSupported,
            FilterSrcPathsByDuration,
            IsConcatRouteActive,
            BuildConcatEncodingPipelineRequest,
            IsConcatRouteSupported,
            IsRepartRouteActive,
            BuildRepartEncodingPipelineRequests,
            IsRepartRouteSupported);

        // Build button groups after commands so initial CanExecute refreshes have valid targets.
        OpenAppConfButtons = ButtonGroupVM.CreateTwoButton(
            UICaptionProvider.Buttons.UsageAndCompliance, UICaptionProvider.Buttons.Settings, OpenUsages, OpenAppConf);
        OpenAppConfButtons.B2_1Icon = SvgIconProvider.GameGavel;
        OpenAppConfButtons.B2_2Icon = SvgIconProvider.GameSetting;
        FilterScbButtons = ButtonGroupVM.CreateThreeButton( // UpdateFilterScbButtonsState()
            UICaptionProvider.Buttons.OneClickScriptGen, UICaptionProvider.Buttons.FilterScribe, UICaptionProvider.Buttons.EditQueue,
            OneClickScriptGen, OpenFilterScribe, new ActionCmd(_ => OpenEditQueue()));
        FilterScbButtons.B3_1Icon = SvgIconProvider.GameLightning;
        FilterScbButtons.B3_2Icon = SvgIconProvider.GameFilter;
        FilterScbButtons.B3_3Icon = SvgIconProvider.GameMenu;
        AnalyzeSrcButtons = ButtonGroupVM.CreateTwoButton(
            UICaptionProvider.Buttons.ShowRawJSON, UICaptionProvider.Buttons.AnalyzeSrcVideo, OpenRawAnalysis, AnalyzeSrcVideo);
        AnalyzeSrcButtons.B2_1Icon = SvgIconProvider.GameInfo;
        AnalyzeSrcButtons.B2_2Icon = SvgIconProvider.GameScan;
        EncStartButtons = ButtonGroupVM.CreateThreeButton( // UpdateEncStartButtonsState()
            ForkButtonText, UICaptionProvider.Buttons.RunSample, UICaptionProvider.Buttons.StartEncode,
            new ActionCmd(_ => Fork()), SampleClip, StartEncode);
        EncStartButtons.B3_1Icon = SvgIconProvider.GameFork;
        EncStartButtons.B3_2Icon = SvgIconProvider.GameClip;
        EncStartButtons.B3_3Icon = SvgIconProvider.GamePlay;
        SrcValGroup = new ValidationActionGroupVM(
            ActiveSrcValidationCard,
            _appDataM.IsMiniSrcValidationCard ?? false,
            isMini =>
            {
                _appDataM.IsMiniSrcValidationCard = isMini;
                _appDataM.Save();
            });

        EncTermsValGroup = new ValidationActionGroupVM(
            EncTermsValCard,
            _appDataM.IsMiniEncTermsCard ?? false,
            isMini =>
            {
                _appDataM.IsMiniEncTermsCard = isMini;
                _appDataM.Save();
            });

        // Column-inspect commands for source validation cards
        ActionCmd sourceInspectColumn1Cmd = new(_ =>
        {
            if (string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson))
            {
                ShowSrcAnalysisRequiredModal();
                return;
            }

            string text = ActiveSrcValidationCard.Checklist1IssuesFormatted;
            if (string.IsNullOrWhiteSpace(text))
                new OpenSuccModalCmd(modalNavS,
                    UICaptionProvider.SourceInspect.InfoTitle,
                    UICaptionProvider.SourceInspect.InfoMsg).Execute(null);
            else
                new OpenErrModalCmd(modalNavS,
                    UICaptionProvider.SourceInspect.ErrorTitle, text).Execute(null);
        });
        ActionCmd sourceInspectColumn2Cmd = new(_ =>
        {
            if (string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson))
            {
                ShowSrcAnalysisRequiredModal();
                return;
            }

            string text = ActiveSrcValidationCard.Checklist2IssuesFormatted;
            if (string.IsNullOrWhiteSpace(text))
                new OpenSuccModalCmd(modalNavS,
                    UICaptionProvider.SourceInspect.InfoTitle,
                    UICaptionProvider.SourceInspect.InfoMsg).Execute(null);
            else
                new OpenWarnModalCmd(modalNavS,
                    UICaptionProvider.SourceInspect.WarnTitle, text).Execute(null);
        });

        foreach (SrcCheckCardVM sourceCard in new SrcCheckCardVM[]
        {
            SrcValCard,
            QueueSrcFilterCard,
            ConcatCheckCard,
            RepartCheckCard
        })
        {
            sourceCard.InspectColumn1Cmd = sourceInspectColumn1Cmd;
            sourceCard.InspectColumn2Cmd = sourceInspectColumn2Cmd;
        }

        // Column-inspect commands for encoder terms card
        EncTermsValCard.InspectColumn1Cmd = new ActionCmd(_ =>
        {
            string text = EncTermsValCard.Checklist1InspectFormatted;
            if (string.IsNullOrWhiteSpace(text))
                new OpenSuccModalCmd(modalNavS,
                    UICaptionProvider.EncInspect.InfoTitle,
                    UICaptionProvider.EncInspect.InfoMsg).Execute(null);
            else
                new OpenInfoModalCmd(modalNavS,
                    UICaptionProvider.EncInspect.InfoTitle, text).Execute(null);
        });
        EncTermsValCard.InspectColumn2Cmd = new ActionCmd(_ =>
        {
            string text = EncTermsValCard.Checklist2InspectFormatted;
            if (string.IsNullOrWhiteSpace(text))
                new OpenSuccModalCmd(modalNavS,
                    UICaptionProvider.EncInspect.InfoTitle,
                    UICaptionProvider.EncInspect.InfoMsg).Execute(null);
            else
                new OpenInfoModalCmd(modalNavS,
                    UICaptionProvider.EncInspect.InfoTitle, text).Execute(null);
        });

        // Import dropdown menu and behavior
        ToolsImportCard.ToolImported += OnToolImported;
        ToolsImportCard.Name = UICaptionProvider.Cards.ToolsImport;

        foreach (DropdownItemM item in ToolCatalogProviderM.GetImportDropdownItems())
            ToolsImportCard.ImportDropdown.Items.Add(item);
        ToolsImportCard.ImportDropdown.SelectedItem = ToolsImportCard.ImportDropdown.Items[0];

        // Configure validation cards and deferred getters used by checks and encoding requests.
        SrcValCard.Name = UICaptionProvider.Cards.SourceValidation;
        SrcValCard.P1Name = UICaptionProvider.Cards.SourceIncompatOrCorrupted;
        SrcValCard.P3Name = UICaptionProvider.Cards.SrcQualityIssues;
        QueueSrcFilterCard.RefreshLanguage();
        ConcatCheckCard.RefreshLanguage();
        RepartCheckCard.RefreshLanguage();
        EncTermsValCard.Name = UICaptionProvider.Cards.EncPrerequisites;
        EncTermsValCard.P1Name = UICaptionProvider.Cards.EncHardware;
        EncTermsValCard.P3Name = UICaptionProvider.Cards.EncSoftware;
        BestPracticesCard.Name = UICaptionProvider.Cards.BestPractices;
        BestPracticesCard.P1Name = UICaptionProvider.Cards.BestHardware;
        BestPracticesCard.P3Name = UICaptionProvider.Cards.BestSoftware;
        BestPracticesCard.Subtitle = UICaptionProvider.Cards.BestPracticesSubtitle;

        SrcValCard.IsSvtav1SelectedFunc = () =>
            EncodersZone.Any(t => t.IsSelected
                && ToolDefinitionProviderM.IsImportedTool(t, "svtav1encapp.exe"));
        QueueSrcFilterCard.IsSvtav1SelectedFunc = SrcValCard.IsSvtav1SelectedFunc;
        ConcatCheckCard.IsSvtav1SelectedFunc = SrcValCard.IsSvtav1SelectedFunc;
        RepartCheckCard.IsSvtav1SelectedFunc = SrcValCard.IsSvtav1SelectedFunc;

        EncTermsValCard.GetOutputDirectoryFunc = () =>
        {
            ToolItemCardVM? output = EncodingConfZone.FirstOrDefault(
                t => t.DefinitionKey == "Tool.Enc.OutputSetting");
            return output?.P2TextData ?? string.Empty;
        };
        EncTermsValCard.GetOutputFilePathFunc = () =>
        {
            ToolItemCardVM? output = EncodingConfZone.FirstOrDefault(
                t => t.DefinitionKey == "Tool.Enc.OutputSetting");
            if (output is null || string.IsNullOrWhiteSpace(output.P2TextData) || string.IsNullOrWhiteSpace(output.P1TextData))
                return string.Empty;

            return Path.Combine(output.P2TextData, output.P1TextData);
        };
        EncTermsValCard.IsAvs2yuvSelectedFunc = () =>
            UpstreamsZone.Any(t => t.IsSelected
                && ToolDefinitionProviderM.IsImportedTool(t, "avs2yuv.exe"));
        EncTermsValCard.GetAviSynthDllPathFunc = () =>
        {
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            return string.IsNullOrWhiteSpace(programFilesX86)
                ? string.Empty
                : Path.Combine(programFilesX86, "AviSynth+", "plugins64+");
        };
        EncTermsValCard.GetSourceVideoFilePathFunc = GetSelectedVideoSrcPath;
        EncTermsValCard.GetEncoderNodeIdFunc = () => ParallelismConfM.LoadEffective().DownstreamNodeId;

        // Run final state refreshes after all cards, commands, and subscriptions are ready.
        EncTermsValCard.RunAllChecks();
        SyncOutputFilenameWithVideoSrc();
        SubToImportedToolZones();
        AnalyticsZone.CollectionChanged += OnAnalyticsZoneCollectionChanged;
        RefreshImportedToolStates(); // initial state after loading
        RevertCancelledAutoSelection(UpstreamsZone);
        RevertCancelledAutoSelection(DependenciesZone);
        SubToToolsChecklist();
        UpdateFilterScbButtonsState(); // Initial state of script scribe buttons
        RefreshSelectedSrcStatus();
        UpdateAnalyzeSrcButtonsState();

        _modalNavS.CurrentViewModelChanged += OnModalStateChanged;
        RefreshOverlayVisibility();
        UILangProvider.CurrentChanged += OnLanguageChanged;
        LsmashIndexRunner.RunningStateChanged += OnLsmashIndexingStateChanged;
        RefreshLanguage();
        SubToAllZoneItemChanges();
        RefreshAllZoneSelectedPaths();
        _ = StartupAutoToolImportService.TryAutoImportToolsOnStartupAsync(
            _appConfM,
            _appDataM.Tools,
            _modalNavS,
            OnToolImported);
    }
    #endregion

    // Zone Initialization
    private static ObservableCollection<ToolItemCardVM> LoadZoneFromDefinitions(
        List<ToolDefinitionM> defs,
        bool useAutoAddReplaceText = false,
        bool enableRealCheck = true)
    {
        ObservableCollection<ToolItemCardVM> zone = [];
        foreach (ToolDefinitionM def in defs)
        {
            ToolItemCardVM item = new(new EncItemM(def.DisplayName))
            {
                R1Text = def.R1Text,
                R2Text = def.R2Text,
                P1Name = def.P1Name,
                P2Name = def.P2Name ?? "",
                UseAutoAddReplaceText = useAutoAddReplaceText,
                EnableRealCheck = enableRealCheck
            };
            item.ApplyDefinition(def);
            item.R2Command = new RemoveZoneItemCmd(item, zone);
            zone.Add(item);
        }
        return zone;
    }

    #region Imported Zone Event Handling
    private void SubToImportedToolZones()
    {
        foreach (ObservableCollection<ToolItemCardVM> zone in AllImportedToolZones)
            zone.CollectionChanged += OnImportedToolZoneCollectionChanged;
        _importedToolZonesSubscribed = true;
        RefreshImportedToolsChecklist();
    }
    private void UnsubFromImportedToolZones()
    {
        foreach (ObservableCollection<ToolItemCardVM> zone in AllImportedToolZones)
            zone.CollectionChanged -= OnImportedToolZoneCollectionChanged;
        _importedToolZonesSubscribed = false;
    }
    private void OnAnalyticsZoneCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateAnalyzeSrcButtonsState();
    }

    // When tools are added or removed in imported zones, re-apply default selection logic,
    // also refresh states of related buttons and checklists
    private void OnImportedToolZoneCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        bool autoSelected = false;
        if (sender is ObservableCollection<ToolItemCardVM> zone)
            autoSelected = ApplyDefaultImportedToolSelection(zone);

        if (sender == EncodersZone)
            SrcValCard.RefreshSvtav1BitDepthStatus();

        if (sender == UpstreamsZone)
            RefreshEncTermsState();

        RefreshUpstreamToolState();
        RefreshVspipeAvailability();
        RefreshImportedToolsChecklist();
        // Only mark IsCancel for auto-selected items, user manual selection won't be reverted
        ToolManagementProviderM.RefreshDependencySelectionState(
            UpstreamsZone, DependenciesZone, UpdateEncStartButtonsState);
        ToolManagementProviderM.RefreshSrcSelectState(
            UpstreamsZone, ActiveScriptSrcImportZone, () => RefreshSelectedSrcStatus());
        ToolManagementProviderM.RefreshVideoSrcSelectState(
            UpstreamsZone, VideoSrcImportZone, HasImportedFfprobe());

        // Revert the selection for IsCancel caused by "Auto Selection".
        // Must revert both zones because RefreshDependencySelectionState can set
        // IsCancel on items in either UpstreamsZone or DependenciesZone regardless
        // of which zone triggered the change.
        if (autoSelected)
        {
            RevertCancelledAutoSelection(UpstreamsZone);
            RevertCancelledAutoSelection(DependenciesZone);
        }
    }

    private bool ApplyDefaultImportedToolSelection(ObservableCollection<ToolItemCardVM> zone)
    {
        bool autoSelected = ItemCardSelection.ApplyDefaultSelection(zone);
        RefreshImportedToolPickedStatus(zone);
        return autoSelected;
    }

    private void RevertCancelledAutoSelection(ObservableCollection<ToolItemCardVM> zone)
    {
        bool reverted = false;
        foreach (ToolItemCardVM item in zone.Where(t => t.IsCancel))
        {
            item.IsSelected = false;
            item.IsCancel = false;
            reverted = true;
        }

        if (!reverted) return;

        RefreshImportedToolPickedStatus(zone);
        ToolManagementProviderM.RefreshDependencySelectionState(
            UpstreamsZone, DependenciesZone, UpdateEncStartButtonsState);
        ToolManagementProviderM.RefreshSrcSelectState(
            UpstreamsZone, ActiveScriptSrcImportZone, () => RefreshSelectedSrcStatus());
        ToolManagementProviderM.RefreshVideoSrcSelectState(
            UpstreamsZone, VideoSrcImportZone, HasImportedFfprobe());
    }

    private void RefreshUpstreamToolState()
    {
        ToolItemCardVM? avs2pipemod = UpstreamsZone.FirstOrDefault(
            t => ToolDefinitionProviderM.IsImportedTool(t, "avs2pipemod.exe"));
        if (avs2pipemod == null) return;

        if (!HasImportedAviSynthDll()) avs2pipemod.IsSelected = false;
        // avs2pipemod.IsEnabled = false; // This prevents delete button to work, not feasible
        // else avs2pipemod.IsEnabled = true;

        RefreshToolPickedStatus(ToolZone.Upstream, UpstreamsZone);
    }

    private void RefreshImportedToolsChecklist()
    {
        ToolsImportCard.RefreshToolsChecklist(
            hasUpstreamTool: UpstreamsZone.Count > 0,
            hasEncoderTool: EncodersZone.Count > 0,
            hasFfprobe: HasImportedFfprobe());
    }

    private void RefreshImportedToolStates()
    {
        RefreshUpstreamToolState();
        RefreshVspipeAvailability();
        RefreshImportedToolsChecklist();
        // Keep picked checklist in sync (covers encoder/analytics, not just upstream).
        RefreshAllToolPickedStatuses();
        RefreshEncTermsState();
        ToolManagementProviderM.RefreshDependencySelectionState(
            UpstreamsZone, DependenciesZone, UpdateEncStartButtonsState);
        ToolManagementProviderM.RefreshSrcSelectState(
            UpstreamsZone, ActiveScriptSrcImportZone, () => RefreshSelectedSrcStatus());
        ToolManagementProviderM.RefreshVideoSrcSelectState(
            UpstreamsZone, VideoSrcImportZone, HasImportedFfprobe());
    }

    private void RefreshEncTermsState()
    {
        bool isAvs2yuvSelected = UpstreamsZone.Any(t => t.IsSelected
            && ToolDefinitionProviderM.IsImportedTool(t, "avs2yuv.exe"));

        EncTermsValCard.SetLsmashCheckEnabled(isAvs2yuvSelected);
        EncTermsValCard.RunAllChecks();
    }

    private void RefreshEncSettingsState()
    {
        bool hasAnySource = HasSelectedVideoSrc();
        foreach (ToolItemCardVM item in EncodingConfZone)
            item.IsEnabled = hasAnySource;
        RefreshMuxTracksCardState();
    }

    private void RefreshMuxTracksCardState()
    {
        if (_muxTracksCard == null) return;

        bool ffmpegReady = !string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath)
            && File.Exists(_appDataM.Tools.FFmpegPath);
        bool ffprobeReady = !string.IsNullOrWhiteSpace(GetSelectedFfprobePath())
            && File.Exists(GetSelectedFfprobePath());
        // Required conditions for Add Subtitles: ffmpeg, downstream auto-mux, and no Repart route.
        _muxTracksCard.IsEnabled = GetActiveSrcRoute() != SrcRouteKind.Repart
            && ffmpegReady
            && ffprobeReady
            && IsAutoMuxEnabledForCurrentRoute();

        if (!ffmpegReady)
            _muxTracksCard.P1TextData = UILangProvider.NoFFmpeg;
        else if (!ffprobeReady)
            _muxTracksCard.P1TextData = UILangProvider.NoFFprobe;
        else
            RefreshMuxTracksCardSummary();
    }

    private bool IsAutoMuxEnabledForCurrentRoute()
    {
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(
            t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        string? encoderExeName = encoder != null
            ? ToolCatalogProviderM.ResolveExeFromCard(encoder)
            : null;
        if (string.IsNullOrWhiteSpace(encoderExeName)) return false;

        EncodingMuxRouteMode routeMode = GetActiveSrcRoute() switch
        {
            SrcRouteKind.Single => EncodingMuxRouteMode.Single,
            SrcRouteKind.Queue => EncodingMuxRouteMode.Queue,
            SrcRouteKind.Concat => EncodingMuxRouteMode.Concat,
            SrcRouteKind.Repart => EncodingMuxRouteMode.Repart,
            _ => EncodingMuxRouteMode.Single,
        };
        return EncodingAutoMuxResolver.IsAutoMuxEnabled(_appConfM.AutoMux, encoderExeName, routeMode);
    }

    private void RefreshScriptSourceEnabledState()
    {
        if (GetActiveSrcRoute() != SrcRouteKind.Single) return;

        bool hasVideoSrc = !string.IsNullOrWhiteSpace(GetCurrentVideoSrcPath());
        if (hasVideoSrc) return;

        foreach (ToolItemCardVM item in ScriptSrcImportZone)
        {
            item.IsSelected = false;
            item.IsEnabled = false;
        }
    }

    private void SyncOutputFilenameWithVideoSrc(string? filePath = null)
    {
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.OutputSetting");
        if (outputSetting == null) return;

        string? srcPath = filePath;
        if (string.IsNullOrWhiteSpace(srcPath))
            srcPath = GetSelectedVideoSrcPath();

        if (string.IsNullOrWhiteSpace(srcPath)) return;

        outputSetting.RefreshOutputSetting(false, _modalNavS, srcPath);
    }

    #endregion

    #region Validation Checklists
    private void SubToToolsChecklist()
    {
        foreach (ChecklistEntryVM entry in ToolsImportCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ToolsImportCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in SrcValCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in SrcValCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in QueueSrcFilterCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in QueueSrcFilterCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ConcatCheckCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ConcatCheckCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in RepartCheckCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in RepartCheckCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in EncTermsValCard.Checklist1)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in EncTermsValCard.Checklist2)
            entry.PropertyChanged += OnChecklistEntryPropertyChanged;
        UpdateEncStartButtonsState();
    }
    private void UnsubFromToolsChecklist()
    {
        foreach (ChecklistEntryVM entry in ToolsImportCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ToolsImportCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in SrcValCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in SrcValCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in QueueSrcFilterCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in QueueSrcFilterCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ConcatCheckCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in ConcatCheckCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in RepartCheckCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in RepartCheckCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in EncTermsValCard.Checklist1)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
        foreach (ChecklistEntryVM entry in EncTermsValCard.Checklist2)
            entry.PropertyChanged -= OnChecklistEntryPropertyChanged;
    }
    private void OnChecklistEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ChecklistEntryVM.Status))
        {
            UpdateEncStartButtonsState();
            if (_modalNavS.GetModal<FilterScribeVM>() is FilterScribeVM modal)
                modal.RefreshGeneratedFFmpegFilters();
        }
    }
    #endregion

    #region Button state updates
    public void UpdateFilterScbButtonsState()
    {
        bool oneLineShotSelected = UpstreamsZone.Any(
            t => t.IsSelected &&
            ToolDefinitionProviderM.IsImportedTool(t, "one_line_shot_args.exe"));

        bool hasVideoSrc = HasSelectedVideoSrc();
        bool hasRawJson = !string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson);
        SrcRouteKind route = GetActiveSrcRoute();
        bool canEditQueue = route switch
        {
            SrcRouteKind.Queue => GetCurrentQueueFilePaths().Length > 0,
            SrcRouteKind.Repart => GetRepartPlan()?.Outputs.Count > 0,
            _ => false
        };

        if (oneLineShotSelected)
        {
            FilterScbButtons.B3_1IsEnabled = false;
            FilterScbButtons.B3_2IsEnabled = false;
            FilterScbButtons.B3_3IsEnabled = false;
        }
        else
        {
            FilterScbButtons.B3_1IsEnabled = true;
            FilterScbButtons.B3_2IsEnabled = hasVideoSrc && hasRawJson;
            FilterScbButtons.B3_3IsEnabled = canEditQueue;
        }

        FilterScbButtons.B3_3Text = route == SrcRouteKind.Repart
            ? UICaptionProvider.Buttons.EditRepart
            : UICaptionProvider.Buttons.EditQueue;

        if (_modalNavS.GetModal<FilterScribeVM>() is FilterScribeVM modal)
        {
            modal.SetSourceAnalysisState(hasVideoSrc && hasRawJson);
        }

        OneClickScriptGen.OnCanExecuteChanged();
    }
    public void UpdateEncStartButtonsState()
    {
        if (EncStartButtons == null) return;

        // Disable all encode buttons while L-SMASH indexing is running
        if (LsmashIndexRunner.IsRunning)
        {
            EncStartButtons.B3_1IsEnabled = false;
            EncStartButtons.B3_2IsEnabled = false;
            EncStartButtons.B3_3IsEnabled = false;
            return;
        }

        // B3_1 (Fork) is always enabled when not indexing
        EncStartButtons.B3_1IsEnabled = true;

        bool vspipeReady = UpstreamsZone.All(t =>
            !ToolDefinitionProviderM.IsImportedTool(t, "vspipe.exe") || t.IsEnabled);

        bool toolsReady =
            UpstreamsZone.Count > 0 && EncodersZone.Count > 0 && HasImportedFfprobe() && vspipeReady;

        bool toolsChecklistReady =
            ToolsImportCard.Checklist1.Where(e => e.IsEnabled).All(e => e.Status == StatusType.Success) &&
            ToolsImportCard.Checklist2.Where(e => e.IsEnabled).All(e => e.Status == StatusType.Success);

        bool hasRawJson = !string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson);

        // Warning status does not block start; only Error blocks.
        SrcCheckCardVM activeSrcCard = ActiveSrcValidationCard;
        bool allSrcSuccess = activeSrcCard.Checklist1.Where(e => e.IsEnabled).All(e => e.Status != StatusType.Error) &&
                             activeSrcCard.Checklist2.Where(e => e.IsEnabled).All(e => e.Status != StatusType.Error);
        bool sourceValidationReady = hasRawJson && allSrcSuccess;

        bool allEncSuccess = EncTermsValCard.Checklist1.Where(e => e.IsEnabled).All(e => e.Status != StatusType.Error) &&
                             EncTermsValCard.Checklist2.Where(e => e.IsEnabled).All(e => e.Status != StatusType.Error);
        bool encodeTermsReady = allEncSuccess;
        // Cache cards for avs2pipemod / avisynth.dll dependency check
        ToolItemCardVM? avs2pipemodItem = UpstreamsZone.FirstOrDefault(
            t => ToolDefinitionProviderM.IsImportedTool(t, "avs2pipemod.exe"));
        ToolItemCardVM? avisynthItem = DependenciesZone.FirstOrDefault(
            t => ToolDefinitionProviderM.IsImportedTool(t, "avisynth.dll"));
        bool avsSelected = avs2pipemodItem?.IsSelected ?? false;
        bool aviSelected = avisynthItem?.IsSelected ?? false;
        bool dependencyReady = avsSelected == aviSelected;

        // SVFI currently doesn't support clipping, and its not really built with basic editing in design principle,
        // disable clip sampling if SVFI is selected as upstream to avoid confusion
        bool oneLineShotSelected = UpstreamsZone.Any(
            t => t.IsSelected &&
            ToolDefinitionProviderM.IsImportedTool(t, "one_line_shot_args.exe"));

        bool repartMuxReady = GetActiveSrcRoute() != SrcRouteKind.Repart
            || (!string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath) && File.Exists(_appDataM.Tools.FFmpegPath));
        bool allReady = toolsReady && toolsChecklistReady && sourceValidationReady && encodeTermsReady && dependencyReady && repartMuxReady;
        EncStartButtons.B3_2IsEnabled = allReady && !oneLineShotSelected && GetActiveSrcRoute() == SrcRouteKind.Single;
        EncStartButtons.B3_3IsEnabled = allReady;
        SVFIClipDisabledHintVisible = oneLineShotSelected;
    }

    private void RefreshToolSrcChecklistStatus()
    {
        bool hasVideoSrc = HasSelectedVideoSrc();
        ToolsImportCard.SetVideoSrcPickedStatus(hasVideoSrc);

        SrcFileKind? expectedKind = GetExpectedScriptSrcKindForSelectedUpstream();
        bool scriptSourcePicked = expectedKind == null
            || GetActiveSrcRoute() == SrcRouteKind.Repart
            || IsScriptSourceSelected(expectedKind.Value);
        ToolsImportCard.SetScriptSourcePickedStatus(expectedKind != null, scriptSourcePicked);
    }

    public void RefreshNumaCpuCheck()
    {
        EncTermsValCard.RunAllChecks();
        UpdateEncStartButtonsState();
    }

    private void Fork()
    {
        string? snapshotPath = null;
        try
        {
            ForkSnapshot snapshot = BuildForkSnapshot();
            snapshotPath = ForkSnapshot.Write(snapshot);
            Process child = ForkSnapshot.StartChild(snapshotPath);
            // The fork's temp artifacts (isolated config folder and the cloned queue
            // JSONs created by CloneForkFile) are only needed while the child runs.
            child.Exited += (_, _) => DeleteForkTempArtifacts(snapshot.ConfigSubFolder, child.Id);
        }
        catch (Exception ex)
        {
            if (!string.IsNullOrWhiteSpace(snapshotPath))
            {
                try { if (File.Exists(snapshotPath)) File.Delete(snapshotPath); }
                catch { }
            }

            new OpenErrModalCmd(_modalNavS, "Fork Failed", ex.Message).Execute(null);
        }
    }

    // Removes the fork-scoped temp artifacts once the child exits: its isolated
    // config folder plus the queue JSON clones named 1cenc-fork-{childPid}-*.
    private static void DeleteForkTempArtifacts(string configFolder, int childPid)
    {
        FrameServerPipeline.DeleteDirectoryQuietly(configFolder);
        try
        {
            foreach (string path in Directory.EnumerateFiles(Path.GetTempPath(), $"1cenc-fork-{childPid}-*"))
            {
                try { File.Delete(path); }
                catch { }
            }
        }
        catch { }
    }

    private ForkSnapshot BuildForkSnapshot() => new()
    {
        AppData = _appDataM,
        AppConf = _appConfM,
        EncoderConfig = EncoderConfM.Load(),
        ParallelismConfig = ParallelismConfM.Load(),
        ConfigSubFolder = Path.Combine(
            Path.GetTempPath(),
            $"1cenc-fork-config-{Environment.ProcessId}-{Guid.NewGuid():N}"),
        Cards =
        [
            .. CaptureForkCards("Upstreams", UpstreamsZone),
            .. CaptureForkCards("Encoders", EncodersZone),
            .. CaptureForkCards("Analytics", AnalyticsZone),
            .. CaptureForkCards("Dependencies", DependenciesZone),
            .. CaptureForkCards("VideoSources", VideoSrcImportZone),
            .. CaptureForkCards("Scripts", ScriptSrcImportZone),
            .. CaptureForkCards("QueueScripts", QueueScriptSrcImportZone),
            .. CaptureForkCards("Encoding", EncodingConfZone)
        ],
        QueueSourcePaths = [.. GetCurrentQueueFilePaths()],
        ConcatSourcePaths = [.. GetConcatFilePaths()],
        RepartPlan = GetRepartPlan(),
        Analysis = CloneAnalysis(_srcVideoAnalysis),
        FfmpegFilterArgs = _scriptScribeFFmpegFilterArgs,
        RepartAvsFilterInput = _repartAvsFilterInput,
        RepartVpyFilterInput = _repartVpyFilterInput,
        IsDurationFilterEnabled = _isDurationFilterEnabled,
        MinVideoDurationSeconds = _minVideoDurationSeconds,
        QueueIncludedCount = QueueSrcFilterCard.IncludedCount,
        QueueExcludedCount = QueueSrcFilterCard.ExcludedCount,
        QueueJsonPath = QueueSrcFilterCard.QueueJsonPath,
        ExcludedQueueJsonPath = QueueSrcFilterCard.ExcludedJsonPath
    };

    private static IEnumerable<ForkCardState> CaptureForkCards(
        string zone,
        IEnumerable<ToolItemCardVM> cards) => cards.Select(card => new ForkCardState
        {
            Zone = zone,
            DefinitionKey = card.DefinitionKey,
            P1TextData = card.P1TextData,
            P1TooltipText = card.P1TooltipText,
            P2TextData = card.P2TextData,
            IsSelected = card.IsSelected,
            IsEnabled = card.IsEnabled
        });

    internal void ApplyForkSnapshot(ForkSnapshot snapshot)
    {
        _scriptScribeFFmpegFilterArgs = snapshot.FfmpegFilterArgs;
        _repartAvsFilterInput = snapshot.RepartAvsFilterInput;
        _repartVpyFilterInput = snapshot.RepartVpyFilterInput;
        _isDurationFilterEnabled = snapshot.IsDurationFilterEnabled;
        _minVideoDurationSeconds = snapshot.MinVideoDurationSeconds;

        ToolItemCardVM? queueCard = VideoSrcImportZone.FirstOrDefault(IsSrcQueueItem);
        if (snapshot.QueueSourcePaths.Length > 0)
        {
            _SrcQueue.ApplyAcceptedFiles(snapshot.QueueSourcePaths);
            if (queueCard != null)
            {
                QueueSrcFilterCard.ApplyQueueResult(
                    snapshot.QueueIncludedCount,
                    snapshot.QueueExcludedCount,
                    CloneForkFile(snapshot.QueueJsonPath),
                    CloneForkFile(snapshot.ExcludedQueueJsonPath));
            }
        }

        if (snapshot.ConcatSourcePaths.Length > 0)
            _SrcConcat.ApplyImportedFiles(snapshot.ConcatSourcePaths);

        if (snapshot.RepartPlan != null)
            _SrcRepart.ApplyPlan(snapshot.RepartPlan);

        ApplyForkCards(snapshot.Cards, restoreValues: true, restoreSelection: true);
        // Fork restores IsSelected directly, so refresh picked checklist explicitly.
        RefreshAllToolPickedStatuses();
        RefreshSelectedSrcStatus(resetAnalysis: false);

        CopyAnalysis(snapshot.Analysis, _srcVideoAnalysis);
        RefreshActiveSrcRoute();
        if (!_srcVideoAnalysis.IsEmpty)
        {
            switch (GetActiveSrcRoute())
            {
                case SrcRouteKind.Queue:
                    QueueSrcFilterCard.ApplyFfprobeAnalysisJson(_srcVideoAnalysis.RawJson);
                    break;
                case SrcRouteKind.Concat:
                    ConcatCheckCard.ApplyFfprobeAnalysisJson(_srcVideoAnalysis.RawJson);
                    ConcatCheckCard.ApplyConcatAnalysis(snapshot.ConcatSourcePaths, allValid: true);
                    break;
                case SrcRouteKind.Repart when snapshot.RepartPlan != null:
                    RepartCheckCard.ApplyRepartPlan(snapshot.RepartPlan);
                    break;
                default:
                    SrcValCard.ApplyFfprobeAnalysisJson(_srcVideoAnalysis.RawJson);
                    break;
            }

            OnSrcAnalysisCompleted(true);
        }

        // Route refreshes derive a few display values. Restore the captured
        // values last so a fork is visually identical at the moment it opens.
        RefreshDurationFilterStatus();
        RefreshSelectedSrcStatus(resetAnalysis: false);
        ApplyForkCards(snapshot.Cards, restoreValues: true, restoreSelection: false);
        // Re-apply after final value restore so fork opens visually identical.
        RefreshAllToolPickedStatuses();
    }

    private void ApplyForkCards(
        IEnumerable<ForkCardState> states,
        bool restoreValues,
        bool restoreSelection)
    {
        foreach (ForkCardState state in states)
        {
            ObservableCollection<ToolItemCardVM>? zone = state.Zone switch
            {
                "Upstreams" => UpstreamsZone,
                "Encoders" => EncodersZone,
                "Analytics" => AnalyticsZone,
                "Dependencies" => DependenciesZone,
                "VideoSources" => VideoSrcImportZone,
                "Scripts" => ScriptSrcImportZone,
                "QueueScripts" => QueueScriptSrcImportZone,
                "Encoding" => EncodingConfZone,
                _ => null
            };
            ToolItemCardVM? card = zone?.FirstOrDefault(item =>
                string.Equals(item.DefinitionKey, state.DefinitionKey, StringComparison.Ordinal));
            if (card == null) continue;

            if (restoreValues)
            {
                card.P1TextData = state.P1TextData;
                card.P1TooltipText = state.P1TooltipText;
                card.P2TextData = state.P2TextData;
                card.IsEnabled = state.IsEnabled;
            }

            if (restoreSelection)
                card.IsSelected = state.IsSelected;
        }
    }

    private static string CloneForkFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return path;

        string clonePath = Path.Combine(
            Path.GetTempPath(),
            $"1cenc-fork-{Environment.ProcessId}-{Guid.NewGuid():N}-{Path.GetFileName(path)}");
        File.Copy(path, clonePath, overwrite: true);
        return clonePath;
    }

    private static VideoAnalysisM CloneAnalysis(VideoAnalysisM source) => new()
    {
        Route = source.Route,
        SrcPath = source.SrcPath,
        FFprobePath = source.FFprobePath,
        RawJson = source.RawJson,
        BatchRawJson = source.BatchRawJson,
        ConcatTotalFrames = source.ConcatTotalFrames
    };

    private static void CopyAnalysis(VideoAnalysisM source, VideoAnalysisM target)
    {
        target.Route = source.Route;
        target.SrcPath = source.SrcPath;
        target.FFprobePath = source.FFprobePath;
        target.RawJson = source.RawJson;
        target.BatchRawJson = source.BatchRawJson;
        target.ConcatTotalFrames = source.ConcatTotalFrames;
    }
    #endregion

    #region Drag & Drop Source Import
    private bool _isDropTargetHighlighted;
    private int _dropTargetFileCount;

    /// <summary>
    /// True while a droppable payload hovers the main window.
    /// Drives the "release to import" overlay of MainUI.
    /// </summary>
    public bool IsDropTargetHighlighted
    {
        get => _isDropTargetHighlighted;
        set => SetProperty(ref _isDropTargetHighlighted, value);
    }

    /// <summary>
    /// Overlay hint telling what the current drag payload will be imported as.
    /// </summary>
    public string DropTargetHintText => DropImportPlan.BuildTargetHint(_dropTargetFileCount);

    /// <summary>
    /// Called by MainUI while a drag payload hovers the window.
    /// </summary>
    public void SetDropTargetHighlight(bool isHighlighted, int fileCount = 0)
    {
        int count = isHighlighted ? Math.Max(fileCount, 0) : 0;
        if (_isDropTargetHighlighted == isHighlighted && _dropTargetFileCount == count) return;

        _dropTargetFileCount = count;
        IsDropTargetHighlighted = isHighlighted;
        OnPropertyChanged(nameof(DropTargetHintText));
    }

    /// <summary>
    /// A drop is acceptable when it carries at least one existing file.
    /// Rejection is ffprobe-based and happens after import, not while hovering.
    /// </summary>
    public bool CanAcceptDroppedFiles(IReadOnlyList<string> existingFilePaths) =>
        !_modalNavS.IsOpen && existingFilePaths.Count > 0;

    /// <summary>
    /// Entry point for files dropped onto the main window.
    /// One video is imported into single-file mode, several videos into queue mode.
    /// Queue drops pass the ffprobe readability gate before any state is applied.
    /// </summary>
    public async void ImportDroppedFiles(IReadOnlyList<string> droppedPaths)
    {
        DropImportPlan? plan = DropImportPlan.TryCreate(droppedPaths, out string refusalMessage);
        if (plan == null)
        {
            new OpenWarnModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.WarnTitle,
                refusalMessage).Execute(null);
            return;
        }

        ToolItemCardVM? targetCard = plan.IsSingle ? GetSingleVideoSrcCard() : GetQueueSrcCard();
        if (targetCard == null) return;

        if (!targetCard.IsEnabled)
        {
            new OpenWarnModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.WarnTitle,
                DropImportPlan.ImportDisabledMessage).Execute(null);
            return;
        }

        // Queue drops pass the ffprobe readability gate before any state is applied,
        // so a payload of subtitles or scripts never replaces an existing source.
        if (!plan.IsSingle)
        {
            plan = await GateQueueDropAsync(plan);
            if (plan == null) return;
        }

        if (!ConfirmReplaceImportedSource(plan)) return;

        if (plan.IsSingle) ImportDroppedSingleVideo(targetCard, plan.FilePaths[0]);
        else ImportDroppedQueueVideos(targetCard, plan);
    }

    // Narrows the plan to what ffprobe can read. Returns null when the import is
    // refused; without a usable ffprobe the plan passes through unchanged and the
    // later analysis reports the missing tool.
    private async Task<DropImportPlan?> GateQueueDropAsync(DropImportPlan plan)
    {
        SrcProbeVerdict verdict = await SrcProbeGate.RunAsync(
            GetSelectedFfprobePath(),
            plan.FilePaths);

        if (verdict.IsRefused)
        {
            new OpenErrModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.ErrorTitle,
                verdict.BuildRefusalMessage()).Execute(null);
            return null;
        }

        if (verdict.HasFailures)
        {
            new OpenWarnModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.WarnTitle,
                verdict.BuildFailureSummary()).Execute(null);
        }

        return plan.RestrictTo(verdict.ReadablePaths);
    }

    private ToolItemCardVM? GetSingleVideoSrcCard() =>
        VideoSrcImportZone.FirstOrDefault(t =>
            !IsSrcQueueItem(t) &&
            !IsSrcConcatItem(t) &&
            !IsSrcRepartItem(t));

    private ToolItemCardVM? GetQueueSrcCard() =>
        VideoSrcImportZone.FirstOrDefault(IsSrcQueueItem);

    private bool HasImportedVideoSource()
    {
        if (_SrcRepart.CurrentPlan?.IsConfigured == true) return true;
        return VideoSrcImportZone.Any(t => !string.IsNullOrWhiteSpace(t.P2TextData));
    }

    // Asks before replacing an already imported source. Cancel keeps the current source.
    private bool ConfirmReplaceImportedSource(DropImportPlan plan)
    {
        if (!HasImportedVideoSource()) return true;

        OpenWarnModalCmd cmd = new(_modalNavS, plan.ReplaceTitle, plan.ReplaceMessage);
        cmd.Execute(null);
        return cmd.DialogResult == true;
    }

    private void ImportDroppedSingleVideo(ToolItemCardVM videoSrcCard, string filePath)
    {
        videoSrcCard.P2TextData = filePath;
        videoSrcCard.P1TextData = SrcFilePicker.GetPrimaryText(SrcFileKind.Video, filePath);
        BrowseHistory.Remember(_appDataM, BrowseHistoryKeys.ForSingleSource(SrcFileKind.Video), filePath);
        OnVideoSrcImported(videoSrcCard, SrcFileKind.Video, filePath, true);
    }

    private void ImportDroppedQueueVideos(ToolItemCardVM queueCard, DropImportPlan plan)
    {
        queueCard.P2TextData = plan.Directory;
        queueCard.P1TextData = BrowseSrcQueueCmd.FormatQueueP1Text(plan.FileNames);
        queueCard.P1TooltipText = BrowseSrcQueueCmd.FormatQueueP1TooltipText(plan.FileNames);

        BrowseHistory.Remember(_appDataM, BrowseHistoryKeys.SrcQueue, plan.Directory);
        OnSrcQueueImported(queueCard, plan.Directory, plan.FilePaths);
    }
    #endregion

    #region Source State Queries
    private string GetCurrentVideoSrcPath()
    {
        ToolItemCardVM? videoSrc = VideoSrcImportZone.FirstOrDefault(t =>
            !IsSrcQueueItem(t) &&
            !IsSrcConcatItem(t) &&
            !IsSrcRepartItem(t) &&
            !string.IsNullOrWhiteSpace(t.P2TextData));
        return videoSrc?.P2TextData ?? string.Empty;
    }

    private string[] GetCurrentMuxSourcePaths() =>
        GetActiveSrcRoute() switch
        {
            SrcRouteKind.Queue => GetCurrentQueueFilePaths(),
            SrcRouteKind.Single => [GetCurrentVideoSrcPath()],
            SrcRouteKind.Concat => GetConcatFilePaths(),
            _ => [],
        };

    private void RefreshMuxTracksCardSummary()
    {
        if (_muxTracksCard == null) return;

        bool ffmpegReady = !string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath)
            && File.Exists(_appDataM.Tools.FFmpegPath);
        bool ffprobeReady = !string.IsNullOrWhiteSpace(GetSelectedFfprobePath())
            && File.Exists(GetSelectedFfprobePath());
        if (!ffmpegReady)
        {
            _muxTracksCard.P1TextData = UILangProvider.NoFFmpeg;
            return;
        }

        if (!ffprobeReady)
        {
            _muxTracksCard.P1TextData = UILangProvider.NoFFprobe;
            return;
        }

        string[] sourcePaths = GetCurrentMuxSourcePaths();

        int sourceCount = sourcePaths.Sum(path => GetSourceTrackSummaryForCard(path).Count);
        int externalCount = sourcePaths.Sum(path =>
            GetMuxTracksForSource(path).Count(t => !t.IsSourceTrack));

        _muxTracksCard.P1Name = "Int+Ext";
        _muxTracksCard.P1TextData = $"{sourceCount} + {externalCount}";

        int totalTracks = sourceCount + externalCount;

        // Follow ffmpeg's behavior: multi-tracks fallback to first, single tracks ignore marking default
        string defaultText;
        if (totalTracks < 2) { defaultText = LangProviderBase.NAText; }
        else
        {
            int defaultIndex = 0;
            int trackOffset = 0;
            foreach (string path in sourcePaths)
            {
                (int count, int sourceDefaultIndex) = GetSourceTrackSummaryForCard(path);
                if (defaultIndex == 0 && sourceDefaultIndex > 0)
                    defaultIndex = trackOffset + sourceDefaultIndex;

                List<MuxTrackM> externalTracks = [.. GetMuxTracksForSource(path).Where(track => !track.IsSourceTrack)];
                if (defaultIndex == 0)
                {
                    int externalDefaultIndex = externalTracks.FindIndex(track => track.IsDefault);
                    if (externalDefaultIndex >= 0)
                        defaultIndex = trackOffset + count + externalDefaultIndex + 1;
                }

                trackOffset += count + externalTracks.Count;
            }

            defaultText = (defaultIndex > 0 ? defaultIndex : 1).ToString();
        }

        _muxTracksCard.P2Name = UILangProvider.Current.Default + "#"; // Current is the static member
        _muxTracksCard.P2TextData = defaultText;
    }

    private (int Count, int DefaultIndex) GetSourceTrackSummaryForCard(string sourcePath)
    {
        if (GetActiveSrcRoute() != SrcRouteKind.Single
            || !string.Equals(sourcePath, GetSelectedVideoSrcPath(), StringComparison.OrdinalIgnoreCase)
            || !IsCurrentAnalysisFor(sourcePath, GetSelectedFfprobePath()))
        {
            return (GetMuxTracksForSource(sourcePath).Count(track => track.IsSourceTrack), 0);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(_srcVideoAnalysis.RawJson);
            if (!document.RootElement.TryGetProperty("streams", out JsonElement streams)
                || streams.ValueKind != JsonValueKind.Array)
                return (0, 0);

            int count = 0;
            int defaultIndex = 0;
            foreach (JsonElement stream in streams.EnumerateArray())
            {
                if (!string.Equals(TryGetString(stream, "codec_type"), "subtitle", StringComparison.OrdinalIgnoreCase))
                    continue;

                count++;
                if (defaultIndex == 0
                    && stream.TryGetProperty("disposition", out JsonElement disposition)
                    && TryGetInt(disposition, "default", out int isDefault)
                    && isDefault != 0)
                    defaultIndex = count;
            }

            return (count, defaultIndex);
        }
        catch
        {
            return (0, 0);
        }
    }

    private IReadOnlyList<MuxTrackM> GetMuxTracksForSource(string sourcePath) =>
        _muxTracksBySource.TryGetValue(sourcePath, out List<MuxTrackM>? tracks)
            ? [.. tracks
                .Where(track => track.IsSourceTrack || File.Exists(track.FilePath))
                .Select(CloneMuxTrack)]
            : [];

    private void ApplyMuxTracksForSource(string sourcePath, IReadOnlyList<MuxTrackM> tracks)
    {
        if (tracks.Count == 0)
            _muxTracksBySource.Remove(sourcePath);
        else
            _muxTracksBySource[sourcePath] = [.. tracks.Select(CloneMuxTrack)];

        _appDataM.MuxTracksBySource = _muxTracksBySource.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Select(CloneMuxTrack).ToList(),
            StringComparer.OrdinalIgnoreCase);
        _appDataM.Save();

        RefreshMuxTracksCardSummary();
        UpdateEncStartButtonsState();
    }

    private void ClearMuxTracksForSources(IEnumerable<string> sourcePaths)
    {
        bool changed = false;
        foreach (string sourcePath in sourcePaths.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            changed |= _muxTracksBySource.Remove(sourcePath);
            changed |= _appDataM.MuxTracksBySource.Remove(sourcePath);
        }

        if (!changed) return;

        _appDataM.MuxTracksBySource = _muxTracksBySource.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Select(CloneMuxTrack).ToList(),
            StringComparer.OrdinalIgnoreCase);
        _appDataM.Save();
        RefreshMuxTracksCardSummary();
    }

    private void RestoreMuxTracksFromAppDataM()
    {
        _muxTracksBySource.Clear();
        foreach (var (sourcePath, tracks) in _appDataM.MuxTracksBySource)
        {
            List<MuxTrackM> clonedTracks = [.. tracks.Select(CloneMuxTrack)];
            if (clonedTracks.Count > 0)
                _muxTracksBySource[sourcePath] = clonedTracks;
        }
    }

    private static MuxTrackM CloneMuxTrack(MuxTrackM track) => new()
    {
        FilePath = track.FilePath,
        IsSourceTrack = track.IsSourceTrack,
        SourceStreamIndex = track.SourceStreamIndex,
        SourceSubtitleIndex = track.SourceSubtitleIndex,
        DisplayName = track.DisplayName,
        SyncMilliseconds = track.SyncMilliseconds,
        LanguageCode = track.LanguageCode,
        DurationSeconds = track.DurationSeconds,
        IsDefault = track.IsDefault,
        OriginalIsDefault = track.OriginalIsDefault,
    };

    private string GetCurrentSrcImportPath()
    {
        SrcRouteKind route = GetActiveSrcRoute();

        if (route == SrcRouteKind.Queue)
        {
            ToolItemCardVM? queueSrc = VideoSrcImportZone.FirstOrDefault(t => IsSrcQueueItem(t) && !string.IsNullOrWhiteSpace(t.P2TextData));
            return queueSrc?.P2TextData ?? string.Empty;
        }

        if (route == SrcRouteKind.Concat)
        {
            ToolItemCardVM? concatSrc = VideoSrcImportZone.FirstOrDefault(t => IsSrcConcatItem(t) && !string.IsNullOrWhiteSpace(t.P2TextData));
            return concatSrc?.P2TextData ?? string.Empty;
        }

        if (route == SrcRouteKind.Repart)
        {
            ToolItemCardVM? repartSrc = VideoSrcImportZone.FirstOrDefault(t => IsSrcRepartItem(t) && !string.IsNullOrWhiteSpace(t.P2TextData));
            return repartSrc?.P2TextData ?? string.Empty;
        }

        return GetCurrentVideoSrcPath();
    }

    private bool CanRunSrcAnalysis() =>
        HasSelectedVideoSrc() &&
        GetActiveSrcRoute() != SrcRouteKind.Repart &&
        (GetActiveSrcRoute() != SrcRouteKind.Concat || GetConcatFilePaths().Length > 1) &&
        AnalyticsZone.Any(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));

    private bool IsCurrentAnalysisFor(string srcPath, string ffprobePath) =>
        _srcVideoAnalysis.IsCompleteFor(GetActiveSrcRoute()) &&
        _srcVideoAnalysis.Route == GetActiveSrcRoute() &&
        string.Equals(_srcVideoAnalysis.SrcPath, srcPath, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(_srcVideoAnalysis.FFprobePath, ffprobePath, StringComparison.OrdinalIgnoreCase);

    private SrcRouteKind GetActiveSrcRoute()
    {
        if (_SrcQueue.IsActive) return SrcRouteKind.Queue;
        if (_SrcConcat.IsActive) return SrcRouteKind.Concat;
        if (_SrcRepart.IsActive) return SrcRouteKind.Repart;
        return SrcRouteKind.Single;
    }

    private bool IsQueueRouteActive() =>
        _SrcQueue.IsActive;

    private bool IsConcatRouteActive() =>
        _SrcConcat.IsActive;

    private bool IsRepartRouteActive() =>
        _SrcRepart.IsActive;

    private string[] GetCurrentQueueFilePaths() =>
        _SrcQueue.CurrentFilePaths;

    private string GetCurrentQueueJsonPath() =>
        QueueSrcFilterCard.QueueJsonPath;

    private bool IsQueueRouteSupported()
    {
        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        string? upstreamExeName = upstream == null
            ? null
            : ToolCatalogProviderM.ResolveExeFromCard(upstream);
        return FileManagementProviderM.IsQueueRouteSupportedUpstream(upstreamExeName);
    }

    private bool IsConcatRouteSupported()
    {
        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        string? upstreamExeName = upstream == null
            ? null
            : ToolCatalogProviderM.ResolveExeFromCard(upstream);
        return FileManagementProviderM.IsConcatRouteSupportedUpstream(upstreamExeName);
    }

    private bool IsRepartRouteSupported()
    {
        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        string? upstreamExeName = upstream == null
            ? null
            : ToolCatalogProviderM.ResolveExeFromCard(upstream);
        return FileManagementProviderM.IsRepartRouteSupportedUpstream(upstreamExeName)
            && !string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath);
    }

    private string[] GetConcatFilePaths() =>
        _SrcConcat.CurrentFilePaths;

    private string[] GetRepartFilePaths() =>
        _SrcRepart.CurrentFilePaths;

    private RepartPlanM? GetRepartPlan() =>
        _SrcRepart.CurrentPlan;

    private string GetConcatOutputBaseName() =>
        BrowseSrcQueueCmd.FormatConcatFileName(GetConcatFilePaths());

    private string GetSelectedVideoSrcPath()
    {
        ToolItemCardVM? videoSrc = GetSelectedSingleVideoSrc();
        return videoSrc?.P2TextData ?? string.Empty;
    }

    private ToolItemCardVM? GetSelectedSingleVideoSrc() =>
        VideoSrcImportZone.FirstOrDefault(t =>
            !IsSrcQueueItem(t) &&
            !IsSrcConcatItem(t) &&
            !IsSrcRepartItem(t) &&
            t.IsSelected &&
            !string.IsNullOrWhiteSpace(t.P2TextData));

    private bool HasSelectedVideoSrc()
    {
        SrcRouteKind route = GetActiveSrcRoute();
        return route switch
        {
            SrcRouteKind.Queue => GetCurrentQueueFilePaths().Length > 0,
            SrcRouteKind.Concat => GetConcatFilePaths().Length > 0,
            SrcRouteKind.Repart => GetRepartPlan()?.IsConfigured == true,
            _ => GetSelectedSingleVideoSrc() != null
        };
    }

    private bool BothSrcSelected() =>
        HasSelectedVideoSrc() &&
        (GetActiveSrcRoute() != SrcRouteKind.Concat || GetConcatFilePaths().Length > 1) &&
        HasRequiredScriptSourceSelected();

    private bool HasRequiredScriptSourceSelected()
    {
        SrcFileKind? expectedKind = GetExpectedScriptSrcKindForSelectedUpstream();
        return expectedKind == null
            || GetActiveSrcRoute() == SrcRouteKind.Repart
            || IsScriptSourceSelected(expectedKind.Value);
    }

    private bool IsScriptSourceSelected(SrcFileKind expectedKind) =>
        ActiveScriptSrcImportZone.Any(t =>
            t.IsSelected &&
            !string.IsNullOrWhiteSpace(t.P2TextData) &&
            FileManagementProviderM.ResolveSrcFileKind(t.Name) == expectedKind);

    private SrcFileKind? GetExpectedScriptSrcKindForSelectedUpstream()
    {
        string? exe = GetSelectedUpstreamExeName();

        return exe switch
        {
            "vspipe.exe" => SrcFileKind.VapourSynthScript,
            "avs2yuv.exe" or "avs2pipemod.exe" => SrcFileKind.AviSynthScript,
            "one_line_shot_args.exe" => SrcFileKind.SvfiIni,
            _ => null
        };
    }

    private string? GetSelectedUpstreamExeName()
    {
        ToolItemCardVM? selectedUpstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected);
        return selectedUpstream == null
            ? null
            : ToolCatalogProviderM.ResolveExeFromCard(selectedUpstream);
    }

    private string GetSelectedFfprobePath()
    {
        ToolItemCardVM? ffprobe = AnalyticsZone.FirstOrDefault(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        return ffprobe?.P2TextData ?? string.Empty;
    }

    private string GetPreviewSourceVideoPath()
    {
        SrcRouteKind route = GetActiveSrcRoute();
        return route switch
        {
            SrcRouteKind.Queue => GetCurrentQueueFilePaths().FirstOrDefault() ?? string.Empty,
            SrcRouteKind.Concat => GetConcatFilePaths().FirstOrDefault() ?? string.Empty,
            SrcRouteKind.Repart => GetRepartFilePaths().FirstOrDefault() ?? string.Empty,
            _ => GetSelectedVideoSrcPath()
        };
    }

    private PreviewEncoder? GetSelectedPreviewEncoder()
    {
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(
            t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        string? encoderExeName = encoder != null
            ? ToolCatalogProviderM.ResolveExeFromCard(encoder)
            : null;
        // Null (nothing selected / unknown exe) falls back to libx264 in ImgPreviewerVM.
        return FrameServerPipeline.ResolvePreviewEncoder(encoderExeName);
    }

    private IReadOnlyList<PreviewSourceInfo> GetPreviewSources() => GetActiveSrcRoute() switch
    {
        SrcRouteKind.Concat => BuildConcatPreviewSources(),
        SrcRouteKind.Repart => BuildRepartPreviewSources(),
        _ => []
    };

    private IReadOnlyList<PreviewSourceInfo> BuildConcatPreviewSources()
    {
        if (string.IsNullOrWhiteSpace(_srcVideoAnalysis.BatchRawJson)) return [];

        try
        {
            RawAnalysisBatchM? data = JsonSerializer.Deserialize<RawAnalysisBatchM>(_srcVideoAnalysis.BatchRawJson);
            if (data?.Entries == null || data.Entries.Count == 0) return [];

            return [.. data.Entries
                .Select(entry =>
                {
                    FFProbeSrcStats stats = FFProbeSourceStatsReader.Read(entry.FfprobeJson.GetRawText());
                    return new PreviewSourceInfo(
                        entry.FilePath,
                        Math.Max(0, stats.TotalFrames),
                        Math.Max(0d, stats.DurationSeconds));
                })
                .Where(source => !string.IsNullOrWhiteSpace(source.FilePath) && source.FrameCount > 0)];
        }
        catch
        {
            return [];
        }
    }

    private IReadOnlyList<PreviewSourceInfo> BuildRepartPreviewSources()
    {
        RepartPlanM? plan = GetRepartPlan();
        if (plan?.Sources.Count > 0)
        {
            return [.. plan.Sources
                .Select(source =>
                {
                    FFProbeSrcStats stats = source.DurationSeconds > 0d
                        ? default
                        : FFProbeSourceStatsReader.Read(source.RawJson);
                    return new PreviewSourceInfo(
                        source.FilePath,
                        Math.Max(0, source.TotalFrames > 0
                            ? source.TotalFrames
                            : stats.TotalFrames),
                        Math.Max(0d, source.DurationSeconds > 0d
                            ? source.DurationSeconds
                            : stats.DurationSeconds));
                })
                .Where(source => !string.IsNullOrWhiteSpace(source.FilePath) && source.FrameCount > 0)];
        }

        return [];
    }

    private string GetSelectedSvfiIniPath()
    {
        ToolItemCardVM? svfiIni = ActiveScriptSrcImportZone.FirstOrDefault(t =>
            t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData) &&
            FileManagementProviderM.ResolveSrcFileKind(t.Name) == SrcFileKind.SvfiIni);
        return svfiIni?.P2TextData ?? string.Empty;
    }

    private string GetUpstreamInputPath(string upstreamExeName)
    {
        if (upstreamExeName.Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase) ||
            upstreamExeName.Equals("one_line_shot_args.exe", StringComparison.OrdinalIgnoreCase))
            return GetSelectedVideoSrcPath();

        SrcFileKind kind = upstreamExeName.Equals("vspipe.exe", StringComparison.OrdinalIgnoreCase)
            ? SrcFileKind.VapourSynthScript
            : SrcFileKind.AviSynthScript;

        ToolItemCardVM? source = ActiveScriptSrcImportZone.FirstOrDefault(t =>
            FileManagementProviderM.ResolveSrcFileKind(t.Name) == kind && !string.IsNullOrWhiteSpace(t.P2TextData));
        return source?.P2TextData ?? string.Empty;
    }

    private bool IsSrcQueueItem(ToolItemCardVM item) =>
        _SrcQueue.IsQueueItem(item);

    private bool IsSrcConcatItem(ToolItemCardVM item) =>
        _SrcConcat.IsConcatItem(item);

    private bool IsSrcRepartItem(ToolItemCardVM item) =>
        _SrcRepart.IsRepartItem(item);

    private bool HasImportedFfprobe() =>
        AnalyticsZone.Any(t =>
            ToolDefinitionProviderM.IsImportedTool(t, "ffprobe.exe") &&
            !string.IsNullOrWhiteSpace(t.P2TextData));

    private bool HasImportedAviSynthDll() =>
        !string.IsNullOrWhiteSpace(_appDataM.Tools.AviSynthDllPath);

    private bool ShouldSelectImportedScriptSource(SrcFileKind kind)
    {
        SrcFileKind? preferredKind = FileManagementProviderM.GetPreferredScriptSrcKind(UpstreamsZone);
        return preferredKind == null || kind == preferredKind.Value;
    }

    private bool HasGeneratableScriptUpstream() =>
        UpstreamsZone.Any(t => t.IsSelected &&
            !string.IsNullOrWhiteSpace(t.P2TextData) &&
            (ToolDefinitionProviderM.IsImportedTool(t, "vspipe.exe") ||
             ToolDefinitionProviderM.IsImportedTool(t, "avs2yuv.exe") ||
             ToolDefinitionProviderM.IsImportedTool(t, "avs2pipemod.exe")));
    #endregion

    #region Command Wiring (Bind R1-R2)
    private void WireUpZoneDeleteCmds()
    {
        foreach (ToolItemCardVM tool in VideoSrcImportZone) WireUpSourceCmd(tool);
        foreach (ToolItemCardVM tool in ScriptSrcImportZone) WireUpSourceCmd(tool);
        foreach (ToolItemCardVM tool in QueueScriptSrcImportZone) WireUpSourceCmd(tool);
        foreach (ToolItemCardVM tool in EncodingConfZone) WireUpStaticClearCmd(tool);
        WireUpEncSettingsCmds();
        foreach (ObservableCollection<ToolItemCardVM> zone in AllImportedToolZones)
            foreach (ToolItemCardVM tool in zone) WireUpToolCmd(tool);
    }
    private void WireUpToolCmd(ToolItemCardVM item)
    {
        item.R1Command = new ReplaceToolCmd(
            item, _appDataM, _modalNavS, () =>
            {
                RefreshImportedToolStates();
                // After replace, the consistency check may have re-set IsCancel.
                // Revert both zones so the user sees a clean state.
                RevertCancelledAutoSelection(UpstreamsZone);
                RevertCancelledAutoSelection(DependenciesZone);
            });
        item.R2Command = new DeleteToolCmd(
            item, GetZoneForTool(ToolDefinitionProviderM.ResolveToolZoneByKey(item.DefinitionKey ?? string.Empty)), _appDataM);

        ToolZone zone = ToolDefinitionProviderM.ResolveToolZoneByKey(item.DefinitionKey ?? string.Empty);
        if (zone == ToolZone.Upstream)
            item.PropertyChanged += OnUpstreamItemPropertyChanged;
        if (zone == ToolZone.Encoder)
            item.PropertyChanged += OnEncoderItemPropertyChanged;
        if (zone == ToolZone.Analytics)
            item.PropertyChanged += OnAnalyticsItemPropertyChanged;
    }
    private OpenRepartConfCmd CreateOpenRepartConfCmd(bool forceReimport) => new(
        _modalNavS,
        GetSelectedFfprobePath,
        () => _appDataM.Tools.FFmpegPath,
        GetRepartPlan,
        ApplyRepartPlan,
        SetOverlayBlocked,
        forceReimport);

    private void WireUpSourceCmd(ToolItemCardVM item)
    {
        if (IsSrcQueueItem(item))
        {
            item.R1Command = new BrowseSrcQueueCmd(
                item,
                _modalNavS,
                _appDataM,
                BrowseHistoryKeys.SrcQueue,
                OnSrcQueueImported,
                GetSelectedFfprobePath);
            item.R2Command = new ClearToolItemCmd(item, () => OnSrcQueueCleared(item));
            item.PropertyChanged += OnVideoSrcItemPropertyChanged;
            return;
        }

        if (IsSrcConcatItem(item))
        {
            item.R1Command = new BrowseSrcConcatCmd(
                item,
                _modalNavS,
                GetSelectedFfprobePath,
                ConcatCheckCard.IsSvtav1SelectedFunc,
                _appDataM,
                BrowseHistoryKeys.SrcConcat,
                OnSrcConcatImported);
            item.R2Command = new ClearToolItemCmd(item, OnSrcConcatCleared);
            item.PropertyChanged += OnVideoSrcItemPropertyChanged;
            return;
        }

        if (IsSrcRepartItem(item))
        {
            item.R1Command = CreateOpenRepartConfCmd(forceReimport: true);
            item.R2Command = new ClearToolItemCmd(item, OnSrcRepartCleared);
            item.PropertyChanged += OnVideoSrcItemPropertyChanged;
            return;
        }

        SrcFileKind kind = FileManagementProviderM.ResolveSrcFileKind(item.Name);
        if (QueueScriptSrcImportZone.Contains(item))
        {
            item.R1Command = new BrowseSrcScriptQueueCmd(item, kind, _appDataM, BrowseHistoryKeys.ForScriptQueue(kind), OnSrcScriptQueueImported, GetCurrentSrcImportPath);
            item.R2Command = new ClearToolItemCmd(item, () => OnSrcScriptQueueCleared(item));
        }
        else
        {
            item.R1Command = new BrowseSrcPathCmd(item, kind, _appDataM, _modalNavS, BrowseHistoryKeys.ForSingleSource(kind), OnVideoSrcImported,
                kind == SrcFileKind.Video ? null : GetCurrentSrcImportPath);
            item.R2Command = new ClearToolItemCmd(item, () => OnSrcCleared(kind));
        }
        item.PropertyChanged += OnVideoSrcItemPropertyChanged;
    }
    private static void WireUpStaticClearCmd(ToolItemCardVM item) =>
        item.R2Command = new ClearToolItemCmd(item);

    private void RefreshOutputSettingCommand(ToolItemCardVM? outputSetting = null)
    {
        outputSetting ??= _outputSettingCard;
        if (outputSetting == null) return;

        SrcRouteKind route = GetActiveSrcRoute();
        if (route is SrcRouteKind.Queue or SrcRouteKind.Repart)
        {
            outputSetting.RefreshOutputSetting(true, _modalNavS);
            return;
        }
        outputSetting.RefreshOutputSetting(
            false,
            _modalNavS,
            route == SrcRouteKind.Single ? GetSelectedVideoSrcPath() : null);
    }

    private void WireUpEncSettingsCmds()
    {
        if (EncodingConfZone.Count > 1)
            EncodingConfZone[1].R1Command = new OpenParallelismConfCmd(_modalNavS, EncodingConfZone[1]);

        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.OutputSetting");

        if (outputSetting != null)
            RefreshOutputSettingCommand(outputSetting);

        if (_muxTracksCard != null)
        {
            _muxTracksCard.R1Command = OpenMuxTracks;
            RefreshMuxTracksCardSummary();
        }

        ToolItemCardVM? compressionParams = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.EncParams");

        if (compressionParams != null)
        {
            compressionParams.R1Command = new OpenEncoderConfCmd(
                _modalNavS,
                compressionParams,
                () => _appDataM.Tools.FFmpegPath,
                GetPreviewSourceVideoPath,
                () => _srcVideoAnalysis.RawJson,
                sourceRoot => EncodingPipeline.GetSourceTotalFrames(
                    sourceRoot,
                    _srcVideoAnalysis.ConcatTotalFrames) ?? 0,
                GetPreviewSources,
                GetSelectedPreviewEncoder);
            EncoderConfVM.ApplySavedSettingsToCard(compressionParams);
        }
    }

    private void OnVideoSrcItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ToolItemCardVM) return;
        if (e.PropertyName is nameof(ToolItemCardVM.P2TextData) or nameof(ToolItemCardVM.IsSelected))
            RefreshSelectedSrcStatus(resetAnalysis: false);
    }

    private void OnOutputSettingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ToolItemCardVM outputSetting) return;
        if (e.PropertyName != nameof(ToolItemCardVM.P2TextData)) return;

        _appDataM.Encoding.OutputDirectory = NormalizeOutputDirectory(outputSetting.P2TextData);
        _appDataM.Save();
        EncTermsValCard.RunAllChecks();
        UpdateEncStartButtonsState();
    }
    private void OnEncoderItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ToolItemCardVM) return;
        if (e.PropertyName == nameof(ToolItemCardVM.IsSelected))
        {
            // Sync picked checklist on programmatic selection changes (e.g. fork restore).
            RefreshToolPickedStatus(ToolZone.Encoder, EncodersZone);
            SrcValCard.RefreshSvtav1BitDepthStatus();
            QueueSrcFilterCard.RefreshSvtav1BitDepthStatus();
            ConcatCheckCard.RefreshSvtav1BitDepthStatus();
            RepartCheckCard.RefreshSvtav1BitDepthStatus();
            RefreshMuxTracksCardState();
            UpdateEncStartButtonsState();
        }
    }

    private void OnUpstreamItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ToolItemCardVM) return;
        if (e.PropertyName == nameof(ToolItemCardVM.IsSelected))
        {
            // Sync picked checklist on programmatic selection changes (e.g. fork restore).
            RefreshToolPickedStatus(ToolZone.Upstream, UpstreamsZone);
            RefreshToolSrcChecklistStatus();
            RefreshEncTermsState();
        }
    }

    private void OnAnalyticsItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not ToolItemCardVM) return;
        if (e.PropertyName is nameof(ToolItemCardVM.P2TextData) or nameof(ToolItemCardVM.IsSelected))
        {
            // Sync picked checklist on programmatic selection changes (e.g. fork restore).
            if (e.PropertyName == nameof(ToolItemCardVM.IsSelected))
                RefreshToolPickedStatus(ToolZone.Analytics, AnalyticsZone);
            ResetAnalysisIfStale();
            UpdateAnalyzeSrcButtonsState();
            UpdateEncStartButtonsState();
        }
    }

    #region ItemCard Selection
    public void SelectItemCard(ToolItemCardVM clickedTool)
    {
        if (ShouldRunPrimaryCardCommandOnClick(clickedTool))
        {
            if (clickedTool.R1Command?.CanExecute(null) == true)
                clickedTool.R1Command.Execute(null);
            return;
        }

        ItemCardSelection.HandleItemCardClick(
            clickedTool,
            UpstreamsZone, EncodersZone, AnalyticsZone, DependenciesZone,
            VideoSrcImportZone, ActiveScriptSrcImportZone,
            ToolsImportCard,
            RefreshSelectedSrcStatusAfterSrcSelection,
            UpdateEncStartButtonsState,
            () => RefreshSelectedSrcStatus(),
            HasImportedFfprobe());

        // Keep avs2pipemod <-> avisynth.dll selection in lockstep.
        // The user can freely select/deselect either card; the partner
        // follows automatically. Selecting another card in either zone
        // also deselects both partners so they never become out of sync.
        ToolItemCardVM? avs2pipemod = UpstreamsZone.FirstOrDefault(
            t => ToolDefinitionProviderM.IsImportedTool(t, "avs2pipemod.exe"));
        ToolItemCardVM? avisynth = DependenciesZone.FirstOrDefault(
            t => ToolDefinitionProviderM.IsImportedTool(t, "avisynth.dll"));

        if (avs2pipemod != null && avisynth != null && avs2pipemod.IsSelected != avisynth.IsSelected)
        {
            // Direct click on one of the pair – sync partner to match
            // When selecting, also deselect other cards in the partner's zone
            // to preserve the single-select invariant (ToggleOnly / SelectOnly).
            if (clickedTool == avs2pipemod)
            {
                if (avs2pipemod.IsSelected)
                    ItemCardSelection.SelectOnly(DependenciesZone, avisynth);
                else
                    avisynth.IsSelected = false;
            }
            else if (clickedTool == avisynth)
            {
                if (avisynth.IsSelected)
                    ItemCardSelection.SelectOnly(UpstreamsZone, avs2pipemod);
                else
                    avs2pipemod.IsSelected = false;
            }
            // Another card in the same zone deselected one partner via ToggleOnly
            else if (UpstreamsZone.Contains(clickedTool))
            {
                avisynth.IsSelected = false;
            }
            else if (DependenciesZone.Contains(clickedTool))
            {
                avs2pipemod.IsSelected = false;
            }

            ToolManagementProviderM.RefreshDependencySelectionState(
                UpstreamsZone, DependenciesZone, UpdateEncStartButtonsState);
        }
    }

    private bool ShouldRunPrimaryCardCommandOnClick(ToolItemCardVM clickedTool) =>
        VideoSrcImportZone.Contains(clickedTool) ||
        ScriptSrcImportZone.Contains(clickedTool) ||
        QueueScriptSrcImportZone.Contains(clickedTool) ||
        EncodingConfZone.Contains(clickedTool);

    private void RefreshToolPickedStatus(ToolZone toolZone, ObservableCollection<ToolItemCardVM> itemZone) =>
        ItemCardSelection.RefreshToolPickedStatus(ToolsImportCard, toolZone, itemZone);

    private void RefreshImportedToolPickedStatus(ObservableCollection<ToolItemCardVM> itemZone)
    {
        if (itemZone == UpstreamsZone)
            RefreshToolPickedStatus(ToolZone.Upstream, itemZone);
        else if (itemZone == EncodersZone)
            RefreshToolPickedStatus(ToolZone.Encoder, itemZone);
        else if (itemZone == AnalyticsZone)
            RefreshToolPickedStatus(ToolZone.Analytics, itemZone);
    }

    // Refreshes upstream/encoder/analytics picked checklist entries from current selections.
    private void RefreshAllToolPickedStatuses()
    {
        if (ToolsImportCard == null) return;
        RefreshToolPickedStatus(ToolZone.Upstream, UpstreamsZone);
        RefreshToolPickedStatus(ToolZone.Encoder, EncodersZone);
        RefreshToolPickedStatus(ToolZone.Analytics, AnalyticsZone);
    }
    #endregion

    // File save & ItemCard saving: Try save, then write back after FilterScribeModal completes
    private void OnSrcImported(ToolItemCardVM item, SrcFileKind kind, string filePath)
    {
        if (kind != SrcFileKind.Video)
        {
            // The source-check modal is designed for the single-source workflow:
            // one script file is compared against one active video path.
            // Concat mode generates scripts that embed the whole fragment list,
            // so that validation would reject a correct import even though the
            // concat workflow itself has already validated the fragment set.
            if (!IsConcatRouteActive() && !IsRepartRouteActive())
            {
                string? error = ValidateSingleScriptImport(kind, filePath);
                if (error != null)
                {
                    ClearSrcItem(item);
                    SaveSrcPath(kind, string.Empty);
                    _appDataM.Save();
                    new OpenErrModalCmd(_modalNavS, UILangProvider.Current["Warn.SourceCheck"], error).Execute(null);
                    RefreshSelectedSrcStatus(resetAnalysis: false);
                    return;
                }
            }
        }

        SaveSrcPath(kind, filePath);

        if (kind == SrcFileKind.Video)
            ClearMuxTracksForSources([filePath]);

        if (kind == SrcFileKind.Video)
        {
            SyncOutputFilenameWithVideoSrc(filePath);

            foreach (ToolItemCardVM source in VideoSrcImportZone)
                source.IsSelected = false;

            ClearScriptSrcZone(ScriptSrcImportZone);
            ClearScriptSrcZone(QueueScriptSrcImportZone);
            SaveSrcPath(SrcFileKind.AviSynthScript, string.Empty);
            SaveSrcPath(SrcFileKind.VapourSynthScript, string.Empty);
            SaveSrcPath(SrcFileKind.SvfiIni, string.Empty);
        }
        else
        {
            if (ShouldSelectImportedScriptSource(kind))
            {
                foreach (ToolItemCardVM source in ActiveScriptSrcImportZone)
                    source.IsSelected = false;
            }
        }

        bool shouldSelectImportedSource = kind == SrcFileKind.Video || ShouldSelectImportedScriptSource(kind);
        if (item.IsEnabled && shouldSelectImportedSource) item.IsSelected = true;
        _appDataM.Save();
        RefreshSelectedSrcStatus(resetAnalysis: kind == SrcFileKind.Video);
    }

    private string? ValidateSingleScriptImport(SrcFileKind kind, string filePath)
    {
        string videoPath = GetCurrentVideoSrcPath();
        ScriptSrcValIssue? issue = ScriptSrcValidator.ValidateSingle(kind, filePath, videoPath);
        return issue == null ? null : FormatScriptImportIssues([issue]);
    }

    private void OnVideoSrcImported(ToolItemCardVM item, SrcFileKind kind, string filePath, bool _)
    {
        OnSrcImported(item, kind, filePath);

        if (kind != SrcFileKind.Video) return;

        // Indexing starts after source analysis finishes; if analysis cannot run,
        // index the imported file directly.
        if (AnalyzeSrcVideo.CanExecute(null))
            AnalyzeSrcVideo.Execute(null);
        else
            TriggerLsmashIndexingIfNeeded([filePath]);
    }

    private void PromptScriptGenerationAfterReplace()
    {
        if (!HasGeneratableScriptUpstream()) return;
        if (!OneClickScriptGen.CanExecute(null)) return;

        ConfirmationModal window = new();
        CloseModalCmd cancelCmd = new(window.Close);
        ConfirmationVM vm = ConfirmationVM.CreateInfo(
            UILangProvider.ScriptGenWindowTitle,
            UILangProvider.Current["ScriptGen.RunAfterReplace"],
            cancelCmd,
            new ActionCmd(_ =>
            {
                window.DialogResult = true;
                window.Close();
                if (OneClickScriptGen.CanExecute(null))
                    OneClickScriptGen.Execute(null);
                _appDataM.Save();
            }));

        window.DataContext = vm;
        Window? owner = OpenCloseBase.GetSafeOwnerWindow();
        if (owner != null)
            window.Owner = owner;
        window.Closed += (_, _) => _modalNavS.Close();
        _modalNavS.CurrentModalVM = vm;
        window.ShowDialog();
    }

    private void OnSrcAnalysisCompleted(bool isSuccess)
    {
        ToolsImportCard.SetCompleteSourceAnalysisStatus(isSuccess);
        RefreshMuxTracksCardState();
        UpdateFilterScbButtonsState();
    }

    // Runs once the source analysis flow has finished and any excluded files have
    // been removed from the active route's source list.
    private void OnSrcAnalysisFinished(bool isSuccess)
    {
        if (isSuccess)
            TriggerLsmashIndexingIfNeeded();
    }

    private void OnSrcCleared(SrcFileKind kind)
    {
        SaveSrcPath(kind, string.Empty);
        _appDataM.Save();
        RefreshSelectedSrcStatus(
            resetAnalysis: kind == SrcFileKind.Video || !HasSelectedVideoSrc());
    }

    private void OnSrcQueueImported(ToolItemCardVM item, string _, string[] filePaths)
    {
        _SrcQueue.ApplyImportedFiles(item, filePaths);
        ClearMuxTracksForSources(filePaths);

        foreach (ToolItemCardVM source in VideoSrcImportZone)
            source.IsSelected = false;

        ClearScriptSrcZone(ScriptSrcImportZone);
        ClearScriptSrcZone(QueueScriptSrcImportZone);

        SaveSrcPath(SrcFileKind.Video, string.Empty);
        SaveSrcPath(SrcFileKind.AviSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.VapourSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.SvfiIni, string.Empty);

        if (filePaths.Length > 0)
            item.IsSelected = true;
        _appDataM.Save();
        RefreshSelectedSrcStatus(resetAnalysis: true);
        RefreshDurationFilterStatus();
        if (filePaths.Length == 0) return;

        // Indexing starts after queue analysis has applied its exclusions; if
        // analysis cannot run, index the imported files directly.
        if (AnalyzeSrcVideo.CanExecute(null))
            AnalyzeSrcVideo.Execute(null);
        else
            TriggerLsmashIndexingIfNeeded(filePaths);
    }

    private void OnSrcQueueCleared(ToolItemCardVM item)
    {
        // The queue card label is restored by SrcQueueState.
        // This handler only clears the stored files and refreshes selection state.
        _SrcQueue.Clear(item);
        RefreshSelectedSrcStatus(resetAnalysis: !HasSelectedVideoSrc());
        RefreshDurationFilterStatus();
    }

    private void OnSrcConcatImported(ToolItemCardVM item, string[] filePaths)
    {
        _SrcConcat.ApplyImportedFiles(filePaths);
        ClearMuxTracksForSources(filePaths);

        foreach (ToolItemCardVM source in VideoSrcImportZone)
            source.IsSelected = false;

        ClearScriptSrcZone(ScriptSrcImportZone);
        ClearScriptSrcZone(QueueScriptSrcImportZone);

        SaveSrcPath(SrcFileKind.Video, string.Empty);
        SaveSrcPath(SrcFileKind.AviSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.VapourSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.SvfiIni, string.Empty);

        if (filePaths.Length > 0)
            item.IsSelected = true;
        _appDataM.Save();
        RefreshSelectedSrcStatus(resetAnalysis: true);
        if (filePaths.Length == 0) return;

        // Indexing starts after concat analysis has applied its exclusions; if
        // analysis cannot run, index the imported files directly.
        if (AnalyzeSrcVideo.CanExecute(null))
            AnalyzeSrcVideo.Execute(null);
        else
            TriggerLsmashIndexingIfNeeded(filePaths);
    }

    private void OnSrcConcatCleared()
    {
        _SrcConcat.Clear();
        RefreshSelectedSrcStatus(resetAnalysis: !HasSelectedVideoSrc());
    }

    // Re-analysis may exclude stored sources whose ffprobe result disappeared;
    // the concat state (card summary + file list) is pruned to the accepted files.
    private void OnSrcConcatAcceptedFiles(string[] acceptedFilePaths)
    {
        if (acceptedFilePaths.Length == GetConcatFilePaths().Length) return;
        _SrcConcat.ApplyImportedFiles(acceptedFilePaths);
    }

    private void ApplyRepartPlan(RepartPlanM plan)
    {
        _SrcRepart.ApplyPlan(plan);
        ClearMuxTracksForSources(plan.Sources.Select(source => source.FilePath));

        foreach (ToolItemCardVM source in VideoSrcImportZone)
            source.IsSelected = false;

        ClearScriptSrcZone(ScriptSrcImportZone);
        ClearScriptSrcZone(QueueScriptSrcImportZone);
        SaveSrcPath(SrcFileKind.Video, string.Empty);
        SaveSrcPath(SrcFileKind.AviSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.VapourSynthScript, string.Empty);
        SaveSrcPath(SrcFileKind.SvfiIni, string.Empty);

        ToolItemCardVM? repartItem = VideoSrcImportZone.FirstOrDefault(IsSrcRepartItem);
        if (repartItem != null) repartItem.IsSelected = true;

        _srcVideoAnalysis.Route = SrcRouteKind.Repart;
        _srcVideoAnalysis.SrcPath = plan.Sources[0].FilePath;
        _srcVideoAnalysis.FFprobePath = plan.FfprobePath;
        _srcVideoAnalysis.RawJson = plan.ReferenceRawJson;
        _srcVideoAnalysis.BatchRawJson = JsonSerializer.Serialize(
            new RawAnalysisBatchM(
                [.. plan.Sources
                    .Where(source => !string.IsNullOrWhiteSpace(source.RawJson))
                    .Select(source => new SourceRawAnalysisM(
                        source.FilePath,
                        source.DisplayName,
                        JsonDocument.Parse(source.RawJson).RootElement.Clone()))]),
            FFProbeJsonFormatting.Options);
        _srcVideoAnalysis.ConcatTotalFrames = plan.TotalFrames;
        RepartCheckCard.ApplyRepartPlan(plan);
        OnSrcAnalysisCompleted(true);
        RefreshSelectedSrcStatus(resetAnalysis: false);
        _appDataM.Save();

        // The Repart modal is still closing here. Defer indexing to the next
        // dispatcher turn so closing that modal cannot pop the progress VM.
        string[] videos = [.. plan.Sources.Select(source => source.FilePath)];
        _ = Application.Current?.Dispatcher.BeginInvoke(
            new Action(() => TriggerLsmashIndexingIfNeeded(videos)));
    }

    private void OnSrcRepartCleared()
    {
        _SrcRepart.Clear();
        RefreshSelectedSrcStatus(resetAnalysis: true);
    }

    private void OnSrcScriptQueueImported(ToolItemCardVM item, SrcFileKind kind, string _, string[] filePaths)
    {
        string? error = ValidateScriptQueueImport(kind, filePaths);
        if (error != null)
        {
            ClearSrcItem(item);
            new OpenErrModalCmd(_modalNavS, UILangProvider.Current["Warn.SourceCheck"], error).Execute(null);
            RefreshSelectedSrcStatus(resetAnalysis: false);
            return;
        }

        foreach (ToolItemCardVM source in ActiveScriptSrcImportZone)
            source.IsSelected = false;

        if (filePaths.Length > 0)
            item.IsSelected = true;

        RefreshSelectedSrcStatus(resetAnalysis: false);
    }

    private string? ValidateScriptQueueImport(SrcFileKind kind, string[] filePaths)
    {
        string[] videoPaths = GetCurrentQueueFilePaths();
        if (videoPaths.Length == 0) return null;

        IReadOnlyList<ScriptSrcValIssue> issues =
            ScriptSrcValidator.ValidateQueue(kind, filePaths, videoPaths);
        return issues.Count == 0 ? null : FormatScriptImportIssues(issues);
    }

    private static string FormatScriptImportIssues(IReadOnlyList<ScriptSrcValIssue> issues)
    {
        const int maxDetails = 5;
        List<string> details = [];
        int noVideoSrcCount = issues.Count(issue => issue.Kind == ScriptSrcValIssueKind.NoMatchingVideoSrc);
        int noScriptCount = issues.Count(issue => issue.Kind == ScriptSrcValIssueKind.NoMatchingScriptFile);
        int mismatchCount = issues.Count - noVideoSrcCount - noScriptCount;

        foreach (ScriptSrcValIssue issue in issues.Take(maxDetails))
        {
            string fileName = Path.GetFileName(issue.ScriptPath);
            string detail = issue.Kind switch
            {
                ScriptSrcValIssueKind.NoMatchingVideoSrc =>
                    string.Format(UILangProvider.Current["ScriptQueueImport.DetailNoMatch"], fileName),
                ScriptSrcValIssueKind.NoMatchingScriptFile =>
                    string.Format(UILangProvider.Current["ScriptQueueImport.DetailNoScript"], fileName),
                ScriptSrcValIssueKind.UnreadableScript =>
                    string.Format(UILangProvider.Current["ScriptQueueImport.DetailUnreadable"], fileName),
                _ => string.Format(
                    UILangProvider.Current["ScriptQueueImport.DetailMismatch"],
                    fileName,
                    issue.EmbeddedPath ?? string.Empty,
                    issue.ExpectedPath ?? string.Empty)
            };
            details.Add(detail);
        }

        int omitted = issues.Count - Math.Min(issues.Count, maxDetails);
        string msg = string.Format(UILangProvider.Current["ScriptQueueImport.RejectedPrefix"], noVideoSrcCount + noScriptCount, mismatchCount);
        msg += "\n\n" + UILangProvider.Current["ScriptQueueImport.DetailsHeader"] + "\n" + string.Join("\n", details);
        if (omitted > 0) msg += "\n" + string.Format(UILangProvider.Current["ScriptQueueImport.MoreCount"], omitted);
        return msg;
    }

    private void OnSrcScriptQueueCleared(ToolItemCardVM item)
    {
        item.IsSelected = false;
        RefreshSelectedSrcStatus(resetAnalysis: !HasSelectedVideoSrc());
    }

    private static void ClearScriptSrcZone(IEnumerable<ToolItemCardVM> zone)
    {
        foreach (ToolItemCardVM script in zone)
            ClearSrcItem(script);
    }

    private static void ClearSrcItem(ToolItemCardVM item)
    {
        item.P2TextData = string.Empty;
        item.P1TextData = string.Empty;
        item.P1TooltipText = null; // Reset tooltip to fall back to P1TextData
        item.IsSelected = false;
    }

    private void OnSrcQueueAccepted(string[] acceptedFilePaths, string _)
    {
        _SrcQueue.ApplyAcceptedFiles(acceptedFilePaths);
        RefreshSelectedSrcStatus(resetAnalysis: false);
        RefreshDurationFilterStatus();
    }

    private void ApplyEditedQueueSrcPaths(string[] editedFilePaths)
    {
        if (editedFilePaths.Length == 0) return;

        if (!QueueSourceJsonEditor.TryApplyFileOrder(GetCurrentQueueJsonPath(), editedFilePaths)) return;

        _SrcQueue.ApplyAcceptedFiles(editedFilePaths);
        RefreshSelectedSrcStatus(resetAnalysis: false);
        RefreshDurationFilterStatus();
    }

    private void OpenEditQueue()
    {
        if (GetActiveSrcRoute() == SrcRouteKind.Repart)
        {
            ToolItemCardVM? repartItem = VideoSrcImportZone.FirstOrDefault(IsSrcRepartItem);
            if (repartItem != null)
                CreateOpenRepartConfCmd(forceReimport: false).Execute(repartItem);
            return;
        }

        string[] filePaths = GetCurrentQueueFilePaths();
        if (filePaths.Length == 0) return;
        new OpenQueueEditorCmd(_modalNavS, ApplyEditedQueueSrcPaths)
            .Execute(filePaths);
    }

    private void SaveSrcPath(SrcFileKind kind, string filePath)
    {
        if (kind == SrcFileKind.Video)
            _appDataM.Tools.VideoSourcePath = filePath;
    }
    public void RefreshSelectedSrcStatus(bool resetAnalysis = false)
    {
        RefreshActiveSrcRoute();
        SelectMatchingScriptSrcForSelectedUpstream();
        if (resetAnalysis)
        {
            _srcVideoAnalysis.Clear();
            ActiveSrcValidationCard.ResetAnalysisStatus();
            ToolsImportCard.ResetCompleteSrcAnalysisStatus();
        }

        // Keep import-zone HintPanel paths in sync after any source change
        RefreshAllZoneSelectedPaths();
        RefreshToolSrcChecklistStatus();
        RefreshMuxTracksCardSummary();
        UpdateFilterScbButtonsState();
        UpdateAnalyzeSrcButtonsState();
        UpdateEncStartButtonsState();
    }

    public void RefreshSelectedSrcStatusAfterSrcSelection()
    {
        ResetAnalysisIfStale();
        RefreshSelectedSrcStatus();
    }
    public void UpdateAnalyzeSrcButtonsState()
    {
        if (AnalyzeSrcButtons == null) return;

        bool hasVideoSrc = CanRunSrcAnalysis();

        RefreshEncSettingsState();
        AnalyzeSrcButtons.B2_2IsEnabled = hasVideoSrc;
        AnalyzeSrcButtons.B2_1IsEnabled = !string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson);
        OpenRawAnalysis.OnCanExecuteChanged();
        AnalyzeSrcVideo.OnCanExecuteChanged();
    }
    private void ResetAnalysisIfStale()
    {
        if (GetActiveSrcRoute() == SrcRouteKind.Repart && GetRepartPlan()?.IsConfigured == true)
            return;
        if (IsCurrentAnalysisFor(GetSelectedVideoSrcPath(), GetSelectedFfprobePath())) return;

        _srcVideoAnalysis.Clear();
        ActiveSrcValidationCard.ResetAnalysisStatus();
        ToolsImportCard.ResetCompleteSrcAnalysisStatus();
    }

    private void RefreshActiveSrcRoute()
    {
        SrcRouteKind route = GetActiveSrcRoute();
        ActiveSrcValidationCard = route switch
        {
            SrcRouteKind.Queue => QueueSrcFilterCard,
            SrcRouteKind.Concat => ConcatCheckCard,
            SrcRouteKind.Repart => RepartCheckCard,
            _ => SrcValCard
        };
        ActiveScriptSrcImportZone = route == SrcRouteKind.Queue
            ? QueueScriptSrcImportZone
            : ScriptSrcImportZone;
        ToolManagementProviderM.RefreshSrcSelectState(
            UpstreamsZone, ActiveScriptSrcImportZone, () => { });
        RefreshScriptSourceEnabledState();
        ToolManagementProviderM.RefreshVideoSrcSelectState(
            UpstreamsZone, VideoSrcImportZone, HasImportedFfprobe());
        RefreshOutputSettingCommand();

        OnPropertyChanged(nameof(IsDurationFilterVisible));

        if (_outputSettingCard != null)
        {
            if (route is SrcRouteKind.Queue or SrcRouteKind.Repart)
            {
                _outputSettingCard.RefreshOutputSetting(true, _modalNavS);
            }
            else if (route == SrcRouteKind.Concat)
            {
                _outputSettingCard.P1TextData = GetConcatOutputBaseName();
                _outputSettingCard.RefreshOutputSetting(false, _modalNavS);
            }
            else { SyncOutputFilenameWithVideoSrc(); }
        }
    }

    private void SelectMatchingScriptSrcForSelectedUpstream()
    {
        SrcFileKind? expectedKind = GetExpectedScriptSrcKindForSelectedUpstream();
        if (expectedKind == null) return;

        ToolItemCardVM? target = ActiveScriptSrcImportZone.FirstOrDefault(t =>
            t.IsEnabled &&
            !string.IsNullOrWhiteSpace(t.P2TextData) &&
            FileManagementProviderM.ResolveSrcFileKind(t.Name) == expectedKind.Value);
        if (target == null) return;

        foreach (ToolItemCardVM source in ActiveScriptSrcImportZone)
        {
            bool shouldSelect = source == target;
            if (source.IsSelected != shouldSelect)
                source.IsSelected = shouldSelect;
        }
    }

    private EncodingPipelineRequest? BuildEncodingPipelineRequest()
    {
        if (!BothSrcSelected()) return null;

        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(
            t => t.DefinitionKey == "Tool.Enc.OutputSetting");

        if (upstream == null || encoder == null || outputSetting == null) return null;

        string? upstreamExeName = ToolCatalogProviderM.ResolveExeFromCard(upstream);
        string? encoderExeName = ToolCatalogProviderM.ResolveExeFromCard(encoder);
        if (string.IsNullOrWhiteSpace(upstreamExeName) || string.IsNullOrWhiteSpace(encoderExeName)) return null;

        string upstreamInputPath = GetUpstreamInputPath(upstreamExeName);
        string sourceVideoPath = GetSelectedVideoSrcPath();
        string? svfiIniPath = null;
        string? svfiTaskId = null;

        if (upstreamExeName.Equals("one_line_shot_args.exe", StringComparison.OrdinalIgnoreCase))
        {
            svfiIniPath = GetSelectedSvfiIniPath();
            if (!string.IsNullOrWhiteSpace(svfiIniPath))
            {
                var (iniInputPath, iniTaskId) = EncodingPipeline.ParseSvfiIni(svfiIniPath);
                if (!string.IsNullOrWhiteSpace(iniInputPath))
                    upstreamInputPath = iniInputPath;
                svfiTaskId = iniTaskId;
            }
        }

        if (string.IsNullOrWhiteSpace(upstreamInputPath) || string.IsNullOrWhiteSpace(outputSetting.P2TextData)) return null;

        return new EncodingPipelineRequest(
            upstreamExeName,
            upstream.P2TextData,
            upstreamInputPath,
            encoderExeName,
            encoder.P2TextData,
            _appDataM.Tools.FFmpegPath,
            sourceVideoPath,
            Path.Combine(outputSetting.P2TextData, outputSetting.P1TextData ?? string.Empty),
            EncoderConfM.Load(),
            _appDataM.Tools.VspipeY4mArg,
            SourceFfprobeJson: _srcVideoAnalysis.RawJson,
            ParallelismConf: ParallelismConfM.LoadEffective(),
            SvfiIniPath: svfiIniPath,
            SvfiTaskId: svfiTaskId,
            FFmpegFilterArgs: _scriptScribeFFmpegFilterArgs,
            AudioMuxMode: EncodingAudioMuxResolver.ParseMode(_appConfM.AudioMux.SingleMode),
            MuxTracks: GetMuxTracksForSource(sourceVideoPath),
            AutoMuxEnabled: EncodingAutoMuxResolver.IsAutoMuxEnabled(_appConfM.AutoMux, encoderExeName, EncodingMuxRouteMode.Single));
    }

    private EncodingPipelineRequest[]? BuildQueueEncodingPipelineRequests(string[] srcPaths)
    {
        if (!BothSrcSelected()) return null;

        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.OutputSetting");

        if (upstream == null || encoder == null || outputSetting == null) return null;

        string? upstreamExeName = ToolCatalogProviderM.ResolveExeFromCard(upstream);
        string? encoderExeName = ToolCatalogProviderM.ResolveExeFromCard(encoder);
        if (string.IsNullOrWhiteSpace(upstreamExeName) || string.IsNullOrWhiteSpace(encoderExeName)) return null;
        if (string.IsNullOrWhiteSpace(outputSetting.P2TextData)) return null;

        EncoderConfM encoderConf = EncoderConfM.Load();
        ParallelismConfM parallelismConf = ParallelismConfM.LoadEffective();
        string outputDirectory = outputSetting.P2TextData;
        Dictionary<string, string> queueFfprobeJsonByPath = LoadQueueFFprobeJsonByPath();
        string GetSrcFFprobeJson(string srcPath) =>
            queueFfprobeJsonByPath.TryGetValue(srcPath, out string? rawJson)
                ? rawJson
                : _srcVideoAnalysis.RawJson;

        string? scriptDir = null;
        SrcFileKind scriptKind = SrcFileKind.Video;
        if (upstreamExeName.Equals("vspipe.exe", StringComparison.OrdinalIgnoreCase))
        {
            scriptKind = SrcFileKind.VapourSynthScript;
            ToolItemCardVM? vpyItem = ActiveScriptSrcImportZone.FirstOrDefault(t =>
                t.IsSelected && FileManagementProviderM.ResolveSrcFileKind(t.Name) == scriptKind && !string.IsNullOrWhiteSpace(t.P2TextData));
            if (vpyItem == null) return null;
            scriptDir = vpyItem.P2TextData;
        }
        else if (upstreamExeName.Equals("avs2yuv.exe", StringComparison.OrdinalIgnoreCase) ||
                 upstreamExeName.Equals("avs2pipemod.exe", StringComparison.OrdinalIgnoreCase))
        {
            scriptKind = SrcFileKind.AviSynthScript;
            ToolItemCardVM? avsItem = ActiveScriptSrcImportZone.FirstOrDefault(t =>
                t.IsSelected && FileManagementProviderM.ResolveSrcFileKind(t.Name) == scriptKind && !string.IsNullOrWhiteSpace(t.P2TextData));
            if (avsItem == null) return null;
            scriptDir = avsItem.P2TextData;
        }

        if (scriptDir != null)
        {
            string ext = scriptKind == SrcFileKind.VapourSynthScript ? ".vpy" : ".avs";
            const int maxListed = 5;
            int missingCount = 0;
            List<string> missingFiles = [];
            int mismatchCount = 0;
            List<string> mismatchFiles = [];
            foreach (string srcPath in srcPaths)
            {
                string scriptPath = Path.Combine(scriptDir, Path.GetFileNameWithoutExtension(srcPath) + ext);
                if (!File.Exists(scriptPath))
                {
                    missingCount++;
                    if (missingFiles.Count < maxListed)
                        missingFiles.Add(Path.GetFileName(scriptPath)!);
                }
                else
                {
                    string? embeddedPath = ScriptSrcValidator.ExtractScriptSrcPath(scriptPath, ext);
                    if (embeddedPath == null)
                    {
                        mismatchCount++;
                        if (mismatchFiles.Count < maxListed)
                            mismatchFiles.Add($"{Path.GetFileName(scriptPath)} (unrecognized script format)");
                    }
                    else
                    {
                        string normalizedEmbedded = Path.GetFullPath(embeddedPath);
                        string normalizedSource = Path.GetFullPath(srcPath);
                        if (!string.Equals(normalizedEmbedded, normalizedSource, StringComparison.OrdinalIgnoreCase))
                        {
                            mismatchCount++;
                            if (mismatchFiles.Count < maxListed)
                                mismatchFiles.Add($"{Path.GetFileName(scriptPath)} (refers \"{embeddedPath}\", paired \"{srcPath}\")");
                        }
                    }
                }
            }
            if (missingCount > 0)
            {
                string missingList = string.Join(", ", missingFiles);
                string omitted = missingCount > maxListed
                    ? $" ({missingCount - maxListed} more)"
                    : string.Empty;
                throw new InvalidOperationException(
                    $"Script count mismatch: {missingCount} of {srcPaths.Length} scripts are missing for the selected upstream. Missing: {missingList}{omitted}");
            }
            if (mismatchCount > 0)
            {
                string mismatchList = string.Join("; ", mismatchFiles);
                string omitted = mismatchCount > maxListed
                    ? $" ({mismatchCount - maxListed} more)"
                    : string.Empty;
                throw new InvalidOperationException(
                    $"Script source mismatch: {mismatchCount} script(s) reference a different video source. Details: {mismatchList}{omitted}");
            }
        }

        return [.. srcPaths.Select(srcPath =>
        {
            string inputPath = srcPath;
            if (scriptDir != null)
            {
                string ext = scriptKind == SrcFileKind.VapourSynthScript ? ".vpy" : ".avs";
                inputPath = Path.Combine(scriptDir, Path.GetFileNameWithoutExtension(srcPath) + ext);
            }

            return new EncodingPipelineRequest(
                upstreamExeName,
                upstream.P2TextData,
                inputPath,
                encoderExeName,
                encoder.P2TextData,
                _appDataM.Tools.FFmpegPath,
                srcPath,
                Path.Combine(outputDirectory, Path.GetFileNameWithoutExtension(srcPath)),
                encoderConf,
                _appDataM.Tools.VspipeY4mArg,
                SourceFfprobeJson: GetSrcFFprobeJson(srcPath),
                ParallelismConf: parallelismConf,
                FFmpegFilterArgs: _scriptScribeFFmpegFilterArgs,
                AudioMuxMode: EncodingAudioMuxResolver.ParseMode(_appConfM.AudioMux.QueueMode),
                MuxTracks: GetMuxTracksForSource(srcPath),
                AutoMuxEnabled: EncodingAutoMuxResolver.IsAutoMuxEnabled(_appConfM.AutoMux, encoderExeName, EncodingMuxRouteMode.Queue));
        })];
    }

    private EncodingPipelineRequest? BuildConcatEncodingPipelineRequest()
    {
        if (!HasSelectedVideoSrc()) return null;

        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.OutputSetting");

        if (upstream == null || encoder == null || outputSetting == null) return null;

        string? upstreamExeName = ToolCatalogProviderM.ResolveExeFromCard(upstream);
        string? encoderExeName = ToolCatalogProviderM.ResolveExeFromCard(encoder);
        if (string.IsNullOrWhiteSpace(upstreamExeName) || string.IsNullOrWhiteSpace(encoderExeName)) return null;
        if (string.IsNullOrWhiteSpace(outputSetting.P2TextData)) return null;

        EncoderConfM encoderConf = EncoderConfM.Load();
        ParallelismConfM parallelismConf = ParallelismConfM.LoadEffective();
        string outputDirectory = outputSetting.P2TextData;

        string inputPath;
        string[] concatPaths = GetConcatFilePaths();
        if (concatPaths.Length < 2) return null;
        string outputBaseName = string.IsNullOrWhiteSpace(outputSetting.P1TextData)
            ? GetConcatOutputBaseName()
            : outputSetting.P1TextData.Trim();

        if (upstreamExeName.Equals("vspipe.exe", StringComparison.OrdinalIgnoreCase))
        {
            ToolItemCardVM? vpyItem = ActiveScriptSrcImportZone.FirstOrDefault(t =>
                t.IsSelected && FileManagementProviderM.ResolveSrcFileKind(t.Name) == SrcFileKind.VapourSynthScript && !string.IsNullOrWhiteSpace(t.P2TextData));
            if (vpyItem == null) return null;
            inputPath = vpyItem.P2TextData;
        }
        else if (upstreamExeName.Equals("avs2yuv.exe", StringComparison.OrdinalIgnoreCase) ||
                 upstreamExeName.Equals("avs2pipemod.exe", StringComparison.OrdinalIgnoreCase))
        {
            ToolItemCardVM? avsItem = ActiveScriptSrcImportZone.FirstOrDefault(t =>
                t.IsSelected && FileManagementProviderM.ResolveSrcFileKind(t.Name) == SrcFileKind.AviSynthScript && !string.IsNullOrWhiteSpace(t.P2TextData));
            if (avsItem == null) return null;
            inputPath = avsItem.P2TextData;
        }
        else
        {
            inputPath = concatPaths[0]; // placeholder; ffmpeg concat ignores this when ConcatFileListPath is set
        }

        return new EncodingPipelineRequest(
            upstreamExeName,
            upstream.P2TextData,
            inputPath,
            encoderExeName,
            encoder.P2TextData,
            _appDataM.Tools.FFmpegPath,
            SourceVideoPath: null,
            Path.Combine(outputDirectory, outputBaseName),
            encoderConf,
            _appDataM.Tools.VspipeY4mArg,
                SourceFfprobeJson: _srcVideoAnalysis.RawJson,
            ParallelismConf: parallelismConf,
            FFmpegFilterArgs: _scriptScribeFFmpegFilterArgs,
                IsConcatMode: true,
                ConcatFileListPath: _SrcConcat.RegenerateFileList(),
                ConcatVideoSourcePaths: concatPaths,
                ConcatTotalFrames: _srcVideoAnalysis.ConcatTotalFrames,
            AudioMuxMode: EncodingAudioMuxResolver.ParseMode(_appConfM.AudioMux.ConcatMode),
            AutoMuxEnabled: EncodingAutoMuxResolver.IsAutoMuxEnabled(_appConfM.AutoMux, encoderExeName, EncodingMuxRouteMode.Concat),
            MuxTracks: [.. concatPaths.SelectMany(GetMuxTracksForSource)]);
    }

    private EncodingPipelineRequest[]? BuildRepartEncodingPipelineRequests()
    {
        RepartPlanM? plan = GetRepartPlan();
        if (plan?.IsConfigured != true) return null;
        RepartSourceM? changedSource = plan.Sources.FirstOrDefault(source => !source.MatchesCurrentFile());
        if (changedSource != null)
            throw new FileNotFoundException(string.Format(RepartLangProvider.Current.SourceMissing, changedSource.FilePath), changedSource.FilePath);

        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? encoder = EncodersZone.FirstOrDefault(t => t.IsSelected && !string.IsNullOrWhiteSpace(t.P2TextData));
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault(t =>
            t.DefinitionKey == "Tool.Enc.OutputSetting");
        if (upstream == null || encoder == null || outputSetting == null || string.IsNullOrWhiteSpace(outputSetting.P2TextData)) return null;

        string? upstreamExeName = ToolCatalogProviderM.ResolveExeFromCard(upstream);
        string? encoderExeName = ToolCatalogProviderM.ResolveExeFromCard(encoder);
        if (string.IsNullOrWhiteSpace(upstreamExeName) || string.IsNullOrWhiteSpace(encoderExeName)) return null;
        if (string.IsNullOrWhiteSpace(_appDataM.Tools.FFmpegPath) || !File.Exists(_appDataM.Tools.FFmpegPath))
            throw new FileNotFoundException(RepartLangProvider.Current.FfmpegRequired, _appDataM.Tools.FFmpegPath);

        string fileListPath = _SrcRepart.RegenerateFileList();
        // Input scripts reuse the file list's base name, so they carry the same
        // repart_{timestamp} stamp and only differ by extension.
        string[] srcPaths = [.. plan.Sources.Select(source => source.FilePath)];
        string inputPath;
        if (upstreamExeName.Equals("vspipe.exe", StringComparison.OrdinalIgnoreCase))
        {
            inputPath = Path.ChangeExtension(fileListPath, ".vpy");
            string? vpySourceFormat = FFProbeSrcVal.ReadRgbYuv444SourceFormat(_srcVideoAnalysis.RawJson);
            string script = srcPaths.Length == 1
                ? ScriptTemplate.BuildVpyExportScript(
                    srcPaths[0],
                    FilterScribeVM.VpyPrefix2,
                    FilterScribeVM.VpySuffix,
                    _repartVpyFilterInput,
                    sourceFormat: vpySourceFormat)
                : ScriptTemplate.BuildConcatVpyExportScript(srcPaths, FilterScribeVM.VpyPrefix2, FilterScribeVM.VpySuffix, _repartVpyFilterInput,
                    sourceFormat: vpySourceFormat);
            File.WriteAllText(inputPath, script);
        }
        else if (upstreamExeName.Equals("avs2yuv.exe", StringComparison.OrdinalIgnoreCase)
                 || upstreamExeName.Equals("avs2pipemod.exe", StringComparison.OrdinalIgnoreCase))
        {
            inputPath = Path.ChangeExtension(fileListPath, ".avs");
            string? avsSourceFormat = FFProbeSrcVal.ReadRgbYuv444SourceFormat(_srcVideoAnalysis.RawJson);
            string script = srcPaths.Length == 1
                ? ScriptTemplate.BuildAvsExportScript(srcPaths[0], FilterScribeVM.AvsPrefix2, FilterScribeVM.AvsSuffix, _repartAvsFilterInput,
                    sourceFormat: avsSourceFormat)
                : ScriptTemplate.BuildConcatAvsExportScript(srcPaths, FilterScribeVM.AvsPrefix2, FilterScribeVM.AvsSuffix, _repartAvsFilterInput,
                    sourceFormat: avsSourceFormat);
            File.WriteAllText(inputPath, script);
        }
        else
        {
            inputPath = plan.Sources[0].FilePath;
        }

        EncoderConfM encoderConf = EncoderConfM.Load();
        ParallelismConfM parallelismConf = ParallelismConfM.LoadEffective();
        string outputDirectory = outputSetting.P2TextData;

        return [.. plan.Outputs.Select(output =>
        {
            double startSeconds = (double)output.FirstFrame * plan.FrameRateDenominator / plan.FrameRateNumerator;
            double endSeconds = (double)(output.LastFrame + 1) * plan.FrameRateDenominator / plan.FrameRateNumerator;
            EncodingClipRequest clip = new(
                EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(startSeconds)),
                EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(endSeconds)),
                output.FirstFrame,
                output.LastFrame,
                plan.FrameRate,
                plan.FrameRateNumerator,
                plan.FrameRateDenominator);

            return new EncodingPipelineRequest(
                upstreamExeName,
                upstream.P2TextData,
                inputPath,
                encoderExeName,
                encoder.P2TextData,
                _appDataM.Tools.FFmpegPath,
                SourceVideoPath: null,
                Path.Combine(outputDirectory, output.BaseName),
                encoderConf,
                _appDataM.Tools.VspipeY4mArg,
                Clip: clip,
                SourceFfprobeJson: plan.ReferenceRawJson,
                ParallelismConf: parallelismConf,
                FFmpegFilterArgs: _scriptScribeFFmpegFilterArgs,
                IsConcatMode: true,
                ConcatFileListPath: fileListPath,
                ConcatTotalFrames: plan.TotalFrames,
                MuxMode: EncodingMuxMode.VideoOnly,
                ConcatVideoSourcePaths: srcPaths,
                IsRepartMode: true,
                AudioMuxMode: EncodingAudioMuxResolver.ParseMode(_appConfM.AudioMux.RepartMode),
                AutoMuxEnabled: EncodingAutoMuxResolver.IsAutoMuxEnabled(_appConfM.AutoMux, encoderExeName, EncodingMuxRouteMode.Repart));
        })];
    }

    private string? TrySrcReviser(SrcRevisionRequest request)
    {
        if (request.Width <= 0 || request.Height <= 0
            || request.Width > MaxResolutionDimension || request.Height > MaxResolutionDimension
            || request.Width % 2 != 0 || request.Height % 2 != 0)
            return SrcReviserLangProvider.Current["SrcReviser.InvalidInput"];

        if (string.IsNullOrWhiteSpace(_srcVideoAnalysis.RawJson))
            return SrcReviserLangProvider.Current["SrcReviser.NoFfprobeJson"];

        try
        {
            SrcRouteKind route = GetActiveSrcRoute();
            if (route == SrcRouteKind.Repart)
                return RepartLangProvider.Current["RevisionDisabled"];
            if (route == SrcRouteKind.Queue)
            {
                string queueJsonPath = GetCurrentQueueJsonPath();
                if (string.IsNullOrWhiteSpace(queueJsonPath) || !File.Exists(queueJsonPath))
                    return SrcReviserLangProvider.Current["SrcReviser.NoFfprobeJson"];

                ReviseQueueSource(queueJsonPath, request);
            }
            else if (route == SrcRouteKind.Concat)
            {
                ReviseConcatSource(request);
            }
            else
            {
                ReviseSingleSource(request);
            }

            ActiveSrcValidationCard.ApplyFfprobeAnalysisJson(_srcVideoAnalysis.RawJson);
            UpdateAnalyzeSrcButtonsState();
            UpdateEncStartButtonsState();
            RefreshDurationFilterStatus();
            return null;
        }
        catch (Exception ex)
        {
            return string.Format(SrcReviserLangProvider.Current["SrcReviser.UpdateFailed"], ex.Message);
        }
    }

    private void ReviseSingleSource(SrcRevisionRequest request)
    {
        _srcVideoAnalysis.RawJson = FFProbeSrcRevisionModel.UpdateSingleSourceJson(
            _srcVideoAnalysis.RawJson,
            request);
    }

    private void ReviseQueueSource(string queueJsonPath, SrcRevisionRequest request)
    {
        (_srcVideoAnalysis.RawJson, _srcVideoAnalysis.BatchRawJson) =
            FFProbeSrcRevisionModel.UpdateQueueSourceJson(
                queueJsonPath,
                _srcVideoAnalysis.RawJson,
                _srcVideoAnalysis.BatchRawJson,
                request);
    }

    private void ReviseConcatSource(SrcRevisionRequest request)
    {
        (_srcVideoAnalysis.RawJson, _srcVideoAnalysis.BatchRawJson) =
            FFProbeSrcRevisionModel.UpdateConcatSourceJson(
                _srcVideoAnalysis.RawJson,
                _srcVideoAnalysis.BatchRawJson,
                request);
        _srcVideoAnalysis.UpdateConcatTotalFramesFromQueueJson();
    }

    private Dictionary<string, string> LoadQueueFFprobeJsonByPath()
    {
        string queueJsonPath = GetCurrentQueueJsonPath();
        if (string.IsNullOrWhiteSpace(queueJsonPath) || !File.Exists(queueJsonPath)) return [];

        try
        {
            string json = File.ReadAllText(queueJsonPath);
            QueueSrcData? data = JsonSerializer.Deserialize<QueueSrcData>(json);
            return data?.Entries
                .Where(entry => !string.IsNullOrWhiteSpace(entry.FilePath) && entry.FfprobeJson.ValueKind != JsonValueKind.Undefined)
                .GroupBy(entry => entry.FilePath, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First().FfprobeJson.GetRawText(),
                    StringComparer.OrdinalIgnoreCase) ?? [];
        }
        catch { return []; }
    }

    private string[] FilterSrcPathsByDuration(string[] srcPaths)
    {
        if (!IsDurationFilterEnabled) return srcPaths;

        Dictionary<string, string> ffprobeByPath = LoadQueueFFprobeJsonByPath();
        return [.. srcPaths.Where(path =>
        {
            if (!ffprobeByPath.TryGetValue(path, out string? json)) return true;
            double? duration = ParseDurationFromFfprobeJson(json);
            return duration == null || duration >= MinVideoDurationSeconds;
        })];
    }

    private static double? ParseDurationFromFfprobeJson(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return null;

        try
        {
            using JsonDocument doc = JsonDocument.Parse(rawJson);
            JsonElement root = doc.RootElement;
            if (root.TryGetProperty("streams", out JsonElement streams) &&
                streams.ValueKind == JsonValueKind.Array &&
                streams.GetArrayLength() > 0)
            {
                double? fromStream = TryGetDouble(streams[0], "duration");
                if (fromStream is > 0) return fromStream;
            }
            if (root.TryGetProperty("format", out JsonElement format))
                return TryGetDouble(format, "duration");
            return null;
        }
        catch { return null; }
    }

    private (int remaining, int removed, int total) GetDurationFilterStats()
    {
        string[] paths = GetCurrentQueueFilePaths();
        int total = paths.Length;
        if (total == 0) return (0, 0, 0);
        if (!IsDurationFilterEnabled) return (total, 0, total);

        Dictionary<string, string> ffprobeByPath = LoadQueueFFprobeJsonByPath();
        int remaining = 0, removed = 0;
        foreach (string path in paths)
        {
            if (!ffprobeByPath.TryGetValue(path, out string? json))
            {
                remaining++;
                continue;
            }
            double? duration = ParseDurationFromFfprobeJson(json);
            if (duration == null || duration >= MinVideoDurationSeconds)
                remaining++;
            else
                removed++;
        }
        return (remaining, removed, total);
    }

    private void RefreshDurationFilterStatus()
    {
        var (remaining, removed, total) = GetDurationFilterStats();
        if (!IsDurationFilterEnabled || removed == 0)
        {
            IsDurationFilterStatusVisible = false;
        }
        else if (remaining == 0)
        {
            DurationFilterStatusText = UICaptionProvider.Hints.DurationFilterAllFiltered;
            IsDurationFilterStatusVisible = true;
        }
        else
        {
            DurationFilterStatusText = string.Format(UICaptionProvider.Hints.DurationFilterCount, removed, total);
            IsDurationFilterStatusVisible = true;
        }
    }

    private sealed class QueueSrcData
    {
        public List<QueueSrcEntry> Entries { get; set; } = [];
    }

    private sealed class QueueSrcEntry
    {
        public string FilePath { get; set; } = string.Empty;
        public JsonElement FfprobeJson { get; set; }
    }
    #endregion

    #region Zone Helpers

    private static int GetToolOrderIndex(string displayName)
    {
        int i = 0;
        foreach (var kvp in ToolDefinitionProviderM.ToolDefs)
        {
            if (kvp.Value.DisplayName.Equals(displayName, StringComparison.OrdinalIgnoreCase))
                return i;
            i++;
        }
        return int.MaxValue;
    }

    private ObservableCollection<ToolItemCardVM> GetZoneForTool(ToolZone zone) => zone switch
    {
        ToolZone.Upstream => UpstreamsZone,
        ToolZone.Encoder => EncodersZone,
        ToolZone.Analytics => AnalyticsZone,
        ToolZone.Dependencies => DependenciesZone,
        _ => throw new ArgumentException("Invalid tool zone")
    };

    #endregion

    #region Hint Panel Subscription & Refresh
    private void SubToAllZoneItemChanges()
    {
        SubZoneItemsCollectionChanged(UpstreamsZone);
        SubZoneItemsCollectionChanged(EncodersZone);
        SubZoneItemsCollectionChanged(AnalyticsZone);
        SubZoneItemsCollectionChanged(DependenciesZone);
        SubZoneItemsCollectionChanged(EncodingConfZone);
        SubZoneItemsCollectionChanged(VideoSrcImportZone);
    }

    private void SubZoneItemsCollectionChanged(ObservableCollection<ToolItemCardVM> zone)
    {
        foreach (ToolItemCardVM item in zone)
            item.PropertyChanged += OnAnyToolCardPropertyChanged;
        zone.CollectionChanged += OnAnyZoneCollectionChanged;
    }

    private void UnsubZoneItemsCollectionChanged(ObservableCollection<ToolItemCardVM> zone)
    {
        foreach (ToolItemCardVM item in zone)
            item.PropertyChanged -= OnAnyToolCardPropertyChanged;
        zone.CollectionChanged -= OnAnyZoneCollectionChanged;
    }

    private void OnAnyToolCardPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ToolItemCardVM.IsSelected) or nameof(ToolItemCardVM.P2TextData))
            RefreshAllZoneSelectedPaths();
    }

    private void OnAnyZoneCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
            foreach (ToolItemCardVM item in e.OldItems)
                item.PropertyChanged -= OnAnyToolCardPropertyChanged;
        if (e.NewItems != null)
            foreach (ToolItemCardVM item in e.NewItems)
                item.PropertyChanged += OnAnyToolCardPropertyChanged;
        RefreshAllZoneSelectedPaths();
    }

    private void RefreshAllZoneSelectedPaths()
    {
        UpstreamsZoneSelectedPath = GetZoneSelectedPath(UpstreamsZone);
        EncodersZoneSelectedPath = GetZoneSelectedPath(EncodersZone);
        AnalyticsZoneSelectedPath = GetZoneSelectedPath(AnalyticsZone);
        DependenciesZoneSelectedPath = GetZoneSelectedPath(DependenciesZone);
        EncodingConfZoneSelectedPath = GetOutputSettingPath();
        // The selected source card decides which route the hint describes;
        // the first imported path is only a fallback when nothing is selected.
        VideoSrcImportZoneSelectedPath = GetSelectedSrcImportPath(VideoSrcImportZone);
        ActiveScriptSrcImportZoneSelectedPath = GetFirstSrcPath(ActiveScriptSrcImportZone);
    }

    private static string GetZoneSelectedPath(ObservableCollection<ToolItemCardVM>? zone)
    {
        ToolItemCardVM? selected = zone?.FirstOrDefault(t => t.IsSelected);
        if (selected == null || string.IsNullOrWhiteSpace(selected.P2TextData))
            return "!Path";
        return selected.P2TextData;
    }

    // Selection is the top-level condition: clicking a source ItemCard must retarget
    // the hint to that card, even if another card still holds an older path.
    // Only when no card is selected (e.g. before ffprobe confirms availability)
    // do we fall back to the first imported path.
    private static string GetSelectedSrcImportPath(ObservableCollection<ToolItemCardVM>? zone)
    {
        ToolItemCardVM? selected = zone?.FirstOrDefault(t => t.IsSelected);
        if (selected != null)
            return string.IsNullOrWhiteSpace(selected.P2TextData) ? "!Path" : selected.P2TextData;

        return GetFirstSrcPath(zone);
    }

    // Returns P2TextData of the first item with a non-empty path, regardless of selection.
    // Source items in the same zone are typically in the same directory, so the first path is sufficient.
    private string GetOutputSettingPath()
    {
        ToolItemCardVM? outputSetting = EncodingConfZone.FirstOrDefault();
        return outputSetting?.P2TextData ?? "!Path";
    }

    private static string GetFirstSrcPath(ObservableCollection<ToolItemCardVM>? zone)
    {
        ToolItemCardVM? first = zone?.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.P2TextData));
        return first?.P2TextData ?? "!Path";
    }
    #endregion

    #region Loading or adding other persistent data
    private void AddOrUpdateTool(string defKey, string? filePath, string? version, long? fileSize = null)
    {
        if (!ToolDefinitionProviderM.ToolDefs.TryGetValue(defKey, out ToolDefinitionM? def)) return;
        if (def.Zone == null || string.IsNullOrEmpty(filePath)) return;

        ObservableCollection<ToolItemCardVM> zone = GetZoneForTool(def.Zone.Value);
        ToolItemCardVM? existing = zone.FirstOrDefault(i => i.DefinitionKey == def.Key);
        if (existing != null) zone.Remove(existing);

        ToolItemCardVM item = new(new EncItemM(def.DisplayName))
        {
            P1Name = def.P1Name,
            P2Name = def.P2Name ?? string.Empty,
            R1Text = def.R1Text,
            R2Text = def.R2Text
        };
        item.ApplyDefinition(def);
        item.SetStoredFingerprint(fileSize);
        item.P2TextData = filePath;
        item.P1TextData = version ?? string.Empty;
        WireUpToolCmd(item);

        int insertIndex = zone.Count;
        int newOrder = GetToolOrderIndex(item.Name);
        for (int i = 0; i < zone.Count; i++)
        {
            if (newOrder < GetToolOrderIndex(zone[i].Name))
            {
                insertIndex = i;
                break;
            }
        }
        // This will trigger CollectionChanged, at which point the default selection,
        // dependency refresh, and IsCancel check will be executed.
        zone.Insert(insertIndex, item);

        // Try to auto-select when there is only 1 item,
        // but if IsCancel triggers, revert selection
        if (!_importedToolZonesSubscribed)
            ApplyDefaultImportedToolSelection(zone);
    }
    private void LoadToolsFromAppDataM()
    {
        AppDataM.Importables t = _appDataM.Tools;
        foreach ((string defKey, ToolDefinitionM def) in ToolDefinitionProviderM.ToolDefs)
        {
            if (def.Zone == null || def.ExeName == null) continue;

            (string? path, string? version, long? size) = def.ExeName switch
            {
                "ffmpeg.exe" => (t.FFmpegPath, t.FFmpegVer, t.FFmpegSize),
                "vspipe.exe" => (t.VspipePath, t.VspipeVer, t.VspipeSize),
                "avs2yuv.exe" => (t.Avs2yuvPath, t.Avs2yuvVer, t.Avs2yuvSize),
                "avs2pipemod.exe" => (t.Avs2pipemodPath, t.Avs2pipemodVer, t.Avs2pipemodSize),
                "one_line_shot_args.exe" => (t.OneLineShotArgsPath, t.OneLineShotArgsVer, t.OneLineShotArgsSize),
                "x264.exe" => (t.X264Path, t.X264Ver, t.X264Size),
                "x265.exe" => (t.X265Path, t.X265Ver, t.X265Size),
                "svtav1encapp.exe" => (t.SvtAv1Path, t.SvtAv1Ver, t.SvtAv1Size),
                "ffprobe.exe" => (t.FfprobePath, t.FfprobeVer, t.FfprobeSize),
                "avisynth.dll" => (t.AviSynthDllPath, t.AviSynthDllVer, t.AviSynthDllSize),
                _ => (null, null, null)
            };

            if (!string.IsNullOrEmpty(path)) AddOrUpdateTool(defKey, path, version, size);
        }
    }
    private async Task OnToolImported(string exeName, string filePath, string? version)
    {
        ToolDefinitionM? def = ToolDefinitionProviderM.GetByExeName(exeName);
        if (def == null || def.Zone == null) return;

        string defKey = ToolDefinitionProviderM.ToolDefs
            .FirstOrDefault(kvp => kvp.Value == def).Key;
        if (defKey == null) return;

        long? fileSize = ToolCatalogProviderM.GetFileSize(filePath);
        ToolCatalogProviderM.TrySetPath(exeName, _appDataM.Tools, filePath);
        ToolCatalogProviderM.TrySetVersion(exeName, _appDataM.Tools, version ?? string.Empty);
        ToolCatalogProviderM.TrySetSize(exeName, _appDataM.Tools, fileSize);
        BrowseHistory.Remember(_appDataM, BrowseHistoryKeys.ForTool(exeName), filePath);

        if (exeName.Equals("vspipe.exe", StringComparison.OrdinalIgnoreCase))
        {
            await ToolManagementProviderM.DetectAndStoreVspipeY4mArgAsync(
                exeName,
                filePath,
                y4mArg => _appDataM.Tools.VspipeY4mArg = y4mArg);
        }

        _appDataM.Save();
        AddOrUpdateTool(defKey, filePath, version, fileSize);

        if (exeName.Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase))
            RefreshMuxTracksCardState();
    }

    private void LoadSrcsFromAppDataM()
    {
        bool hasVideoSrc = LoadSrcItem(VideoSrcImportZone[0], SrcFileKind.Video, _appDataM.Tools.VideoSourcePath);
        VideoSrcImportZone[0].IsSelected = hasVideoSrc;
        // Selection-aware lookup keeps the hint consistent after restore; the helper
        // still falls back to the imported path when nothing is selected yet.
        VideoSrcImportZoneSelectedPath = GetSelectedSrcImportPath(VideoSrcImportZone);
        if (!hasVideoSrc && !string.IsNullOrWhiteSpace(_appDataM.Tools.VideoSourcePath))
        {
            _appDataM.Tools.VideoSourcePath = string.Empty;
            _appDataM.Save();
        }

        // Script sources are not cached: without a selected upstream at startup,
        // the matching script ItemCard cannot be selected reliably and may leave the UI in an invalid state.
        ClearLegacyCachedScriptSources();

        RefreshEncSettingsState();
    }

    private void ClearLegacyCachedScriptSources()
    {
        if (string.IsNullOrWhiteSpace(_appDataM.Tools.AvsSourcePath) &&
            string.IsNullOrWhiteSpace(_appDataM.Tools.VpySourcePath) &&
            string.IsNullOrWhiteSpace(_appDataM.Tools.SvfiSourcePath))
            return;

        _appDataM.Tools.AvsSourcePath = string.Empty;
        _appDataM.Tools.VpySourcePath = string.Empty;
        _appDataM.Tools.SvfiSourcePath = string.Empty;
        _appDataM.Save();
    }

    private static string NormalizeOutputDirectory(string? path)
    {
        string fallbackDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        if (string.IsNullOrWhiteSpace(path)) return fallbackDirectory;
        if (Directory.Exists(path)) return path;

        string? directory = Path.GetDirectoryName(path);
        return !string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory)
            ? directory
            : fallbackDirectory;
    }
    private static bool LoadSrcItem(ToolItemCardVM item, SrcFileKind kind, string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;

        item.P2TextData = path;
        item.P1TextData = SrcFilePicker.GetPrimaryText(kind, path);
        return true;
    }
    #endregion

    private void OnModalStateChanged()
    {
        RefreshOverlayVisibility();
        // These modal views should hide the main window while they are open.
        // The flag also prevents the window from being shown twice during modal transitions.
        bool shouldHideMainWindow =
            _modalNavS.HasModal<EncodingMonitorVM>() ||
            _modalNavS.HasModal<FilterScribeVM>() ||
            _modalNavS.HasModal<EncoderConfVM>() ||
            _modalNavS.HasModal<ParallelismConfVM>() ||
            _modalNavS.HasModal<FilenameScribeVM>() ||
            _modalNavS.HasModal<AppConfVM>() ||
            _modalNavS.HasModal<AppUsageVM>() ||
            _modalNavS.HasModal<SrcReviserVM>() ||
            _modalNavS.HasModal<RepartConfVM>() ||
            _modalNavS.HasModal<BDPlaylistSelectVM>();

        if (shouldHideMainWindow && !_isEncoding)
        {
            // Mark the window as hidden by modal flow and hide the main window.
            IsEncoding = true;
            Application.Current.MainWindow?.Hide();
        }
        else if (!shouldHideMainWindow && _isEncoding)
        {
            // Restore the main window after the modal stack is cleared.
            IsEncoding = false;
            if (Application.Current.MainWindow is { Visibility: Visibility.Hidden } mw)
                mw.Show();
        }
    }

    private void ShowSrcAnalysisRequiredModal()
    {
        new OpenErrModalCmd(
            _modalNavS,
            UICaptionProvider.SourceInspect.ErrorTitle,
            SrcReviserLangProvider.Current["SrcReviser.NoFfprobeJson"]).Execute(null);
    }

    private void SetOverlayBlocked(bool isBlocked)
    {
        if (isBlocked) _overlayBlockCount++;
        else if (_overlayBlockCount > 0) _overlayBlockCount--;
        RefreshOverlayVisibility();
    }

    private void RefreshOverlayVisibility() =>
        IsOverlayVisible = _modalNavS.IsOpen || _overlayBlockCount > 0;

    #region Language Switching
    private void OnLanguageChanged() { RefreshLanguage(); }
    private void RefreshLanguage()
    {
        RefreshSectionHeaders();
        RefreshButtonCaptions();
        RefreshCardsLanguage();
        RefreshZoneLanguage();
        OnPropertyChanged(nameof(DropTargetHintText));
    }
    private void RefreshSectionHeaders()
    {
        OnPropertyChanged(nameof(SVFIClipDisabledHintText));
        OnPropertyChanged(nameof(AnalyzeNeedsSrcText));
        OnPropertyChanged(nameof(NumaCpuCheckHintText));
        OnPropertyChanged(nameof(FfmpegOptionalHintText));
        MinDurationFilterText = UICaptionProvider.Hints.MinDurationFilter;
        RefreshDurationFilterStatus();
    }
    private void RefreshButtonCaptions()
    {
        OpenAppConfButtons.B2_1Text = UICaptionProvider.Buttons.UsageAndCompliance;
        OpenAppConfButtons.B2_2Text = UICaptionProvider.Buttons.Settings;
        FilterScbButtons.B3_1Text = UICaptionProvider.Buttons.OneClickScriptGen;
        FilterScbButtons.B3_2Text = UICaptionProvider.Buttons.FilterScribe;
        FilterScbButtons.B3_3Text = GetActiveSrcRoute() == SrcRouteKind.Repart
            ? UICaptionProvider.Buttons.EditRepart
            : UICaptionProvider.Buttons.EditQueue;
        OnPropertyChanged(nameof(ToggleMiniUpstreamsZoneText));
        OnPropertyChanged(nameof(ToggleMiniEncodersZoneText));
        OnPropertyChanged(nameof(ToggleMiniAnalyticsZoneText));
        OnPropertyChanged(nameof(ToggleMiniDependenciesZoneText));
        OnPropertyChanged(nameof(ToggleMiniVideoSrcImportZoneText));
        OnPropertyChanged(nameof(ToggleMiniScriptSrcImportZoneText));
        OnPropertyChanged(nameof(ToggleMiniEncodingConfZoneText));
        SrcValGroup.RefreshLanguage();
        EncTermsValGroup.RefreshLanguage();
        OnPropertyChanged(nameof(ToggleMiniBestPracticesCardText));
        OnPropertyChanged(nameof(ToggleMiniToolsImportCardText));
        OnPropertyChanged(nameof(ToggleMiniStartEncodingZoneText));
        EncStartButtons.B3_1Text = ForkButtonText;
        EncStartButtons.B3_2Text = UICaptionProvider.Buttons.RunSample;
        EncStartButtons.B3_3Text = UICaptionProvider.Buttons.StartEncode;
        AnalyzeSrcButtons.B2_1Text = UICaptionProvider.Buttons.ShowRawJSON;
        AnalyzeSrcButtons.B2_2Text = UICaptionProvider.Buttons.AnalyzeSrcVideo;
        OnPropertyChanged(nameof(MuxTracksText));
    }
    private void RefreshCardsLanguage()
    {
        ToolsImportCard.Name = UICaptionProvider.Cards.ToolsImport;
        ToolsImportCard.RefreshLanguage();

        SrcValCard.Name = UICaptionProvider.Cards.SourceValidation;
        SrcValCard.P1Name = UICaptionProvider.Cards.SourceIncompatOrCorrupted;
        SrcValCard.P3Name = UICaptionProvider.Cards.SrcQualityIssues;
        SrcValCard.RefreshLanguage();
        QueueSrcFilterCard.RefreshLanguage();
        ConcatCheckCard.RefreshLanguage();
        RepartCheckCard.RefreshLanguage();

        EncTermsValCard.Name = UICaptionProvider.Cards.EncPrerequisites;
        EncTermsValCard.P1Name = UICaptionProvider.Cards.EncHardware;
        EncTermsValCard.P3Name = UICaptionProvider.Cards.EncSoftware;
        EncTermsValCard.RefreshLanguage();

        BestPracticesCard.Name = UICaptionProvider.Cards.BestPractices;
        BestPracticesCard.P1Name = UICaptionProvider.Cards.BestHardware;
        BestPracticesCard.P3Name = UICaptionProvider.Cards.BestSoftware;
        BestPracticesCard.Subtitle = UICaptionProvider.Cards.BestPracticesSubtitle;
        BestPracticesCard.RefreshLanguage();
    }
    private void RefreshZoneLanguage()
    {
        ApplyDefinitionsToZone(VideoSrcImportZone, ToolCatalogProviderM.GetVideoSrcImportDefs());
        RefreshSourceQueueLanguage();
        RefreshSourceConcatLanguage();
        RefreshSourceRepartLanguage();
        RefreshSourceZonePrimaryText(VideoSrcImportZone);
        ApplyDefinitionsToZone(ScriptSrcImportZone, ToolCatalogProviderM.GetScriptSrcImportDefs());
        RefreshSourceZonePrimaryText(ScriptSrcImportZone);
        ApplyDefinitionsToZone(QueueScriptSrcImportZone, ToolCatalogProviderM.GetScriptSrcImportQueueDefs());
        RefreshScriptQueuePrimaryText();
        ApplyDefinitionsToZone(EncodingConfZone, ToolCatalogProviderM.GetEncSettingsDefinitions());
        WireUpEncSettingsCmds();
        RefreshMuxTracksCardSummary();
        foreach (ObservableCollection<ToolItemCardVM> zone in AllImportedToolZones)
            ApplyImportedToolDefs(zone);
        RefreshVspipeAvailability();
    }

    private void RefreshVspipeAvailability()
    {
        ToolItemCardVM? vspipe = UpstreamsZone.FirstOrDefault(t =>
            ToolDefinitionProviderM.IsImportedTool(t, "vspipe.exe"));
        if (vspipe == null) return;

        vspipe.IsEnabled = ToolManagementProviderM.HasValidVspipeY4mArg(
            _appDataM.Tools.VspipePath,
            _appDataM.Tools.VspipeY4mArg);
    }
    private void RefreshSourceQueueLanguage() => _SrcQueue.RefreshLanguage();
    private void RefreshSourceConcatLanguage() => _SrcConcat.RefreshLanguage();
    private void RefreshSourceRepartLanguage() => _SrcRepart.RefreshLanguage();

    private void RefreshSourceZonePrimaryText(ObservableCollection<ToolItemCardVM> zone)
    {
        if (zone == null) return;

        foreach (ToolItemCardVM item in zone)
        {
            if (item == null) continue;
            if (string.IsNullOrWhiteSpace(item.P2TextData)) continue;

            if (IsSrcQueueItem(item)) continue;
            if (IsSrcConcatItem(item)) continue;
            if (IsSrcRepartItem(item)) continue;

            SrcFileKind fileKind = FileManagementProviderM.ResolveSrcFileKind(item.Name);
            item.P1TextData = SrcFilePicker.GetPrimaryText(fileKind, item.P2TextData);
        }
    }

    private void RefreshScriptQueuePrimaryText()
    {
        if (QueueScriptSrcImportZone == null) return;

        foreach (ToolItemCardVM item in QueueScriptSrcImportZone)
        {
            if (item == null) continue;
            if (string.IsNullOrWhiteSpace(item.P2TextData)) continue;
            SrcFileKind fileKind = FileManagementProviderM.ResolveSrcFileKind(item.Name);
            string[] filePaths = SrcFilePicker.GetSourceFilesInFolder(item.P2TextData, fileKind);
            item.P1TextData = SrcQueue.GetQueueP1Text(
                [.. filePaths.Select(Path.GetFileName).Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name!)]);
        }
    }

    private static void ApplyDefinitionsToZone(ObservableCollection<ToolItemCardVM> zone, List<ToolDefinitionM> definitions)
    {
        for (int i = 0; (i < definitions.Count && i < zone.Count); i++)
        {
            zone[i].ApplyDefinition(definitions[i]);
            zone[i].RefreshLanguage();
        }
    }
    private static void ApplyImportedToolDefs(ObservableCollection<ToolItemCardVM> zone)
    {
        foreach (ToolItemCardVM item in zone)
        {
            ToolDefinitionM? definition = item.DefinitionKey == null
                ? null
                : ToolDefinitionProviderM.GetByKey(item.DefinitionKey);
            if (definition != null) item.ApplyDefinition(definition);
            item.RefreshLanguage();
        }
    }

    private void UnwireUpZoneDeleteCmds()
    {
        foreach (ToolItemCardVM tool in VideoSrcImportZone) UnwireSourceCmd(tool);
        foreach (ToolItemCardVM tool in ScriptSrcImportZone) UnwireSourceCmd(tool);
        foreach (ToolItemCardVM tool in QueueScriptSrcImportZone) UnwireSourceCmd(tool);
        foreach (ToolItemCardVM tool in EncodingConfZone) UnwireStaticClearCmd(tool);
        foreach (ObservableCollection<ToolItemCardVM> zone in AllImportedToolZones)
            foreach (ToolItemCardVM tool in zone) UnwireToolCmd(tool);
    }

    private void UnwireToolCmd(ToolItemCardVM item)
    {
        item.PropertyChanged -= OnUpstreamItemPropertyChanged;
        item.PropertyChanged -= OnEncoderItemPropertyChanged;
        item.PropertyChanged -= OnAnalyticsItemPropertyChanged;
        item.R1Command = null;
        item.R2Command = null;
    }

    private void UnwireSourceCmd(ToolItemCardVM item)
    {
        item.PropertyChanged -= OnVideoSrcItemPropertyChanged;
        item.R1Command = null;
        item.R2Command = null;
    }

    private static void UnwireStaticClearCmd(ToolItemCardVM item) =>
        item.R2Command = null;
    #endregion

    #region L-SMASH Index Prefetch
    private void OnLsmashIndexingStateChanged()
    {
        UpdateEncStartButtonsState();
        UpdateFilterScbButtonsState();
    }

    private bool ShouldTriggerLsmashIndexing()
    {
        if (!_appConfM.PrefetchLsmashIndex) return false;
        if (!LwiCacheDirectoryProvider.IsEnabled) return false;
        if (!LsmashIndexRunner.CanRun) return false;
        return true;
    }

    private bool HasFrameServerUpstreamSelected()
    {
        // Check if a frame server upstream is selected and enabled (imported)
        ToolItemCardVM? upstream = UpstreamsZone.FirstOrDefault(t => t.IsSelected && t.IsEnabled);
        if (upstream == null) return false;

        string? exe = ToolCatalogProviderM.ResolveExeFromCard(upstream);
        if (string.IsNullOrWhiteSpace(exe)) return false;

        return exe.ToLowerInvariant() switch
        {
            "vspipe.exe" => true,
            "avs2yuv.exe" => true,
            "avs2pipemod.exe" => true,
            _ => false
        };
    }

    private string[] GetVideosForIndexing()
    {
        SrcRouteKind route = GetActiveSrcRoute();
        return route switch
        {
            SrcRouteKind.Single => [GetCurrentVideoSrcPath()],
            SrcRouteKind.Queue => GetCurrentQueueFilePaths(),
            SrcRouteKind.Concat => GetConcatFilePaths(),
            SrcRouteKind.Repart => GetRepartFilePaths(),
            _ => []
        };
    }

    private void TriggerLsmashIndexingIfNeeded(IReadOnlyList<string>? videoPaths = null)
    {
        if (!ShouldTriggerLsmashIndexing()) return;

        string[] videos = videoPaths == null
            ? GetVideosForIndexing()
            : [.. videoPaths.Where(path => !string.IsNullOrWhiteSpace(path))];
        if (videos.Length == 0) return;

        // Sources that already have a usable .lwi in the cache folder need no prefetch.
        videos = [.. videos.Where(path => !LsmashIndexFileResolver.HasIndexInCache(path))];
        if (videos.Length == 0) return;

        // If no frame server is selected, ask user if they want to proceed
        if (!HasFrameServerUpstreamSelected())
        {
            LsmashIndexLangProvider lang = LsmashIndexLangProvider.Current;
            OpenInfoModalCmd confirmCmd = new(
                _modalNavS,
                lang["LsmashIndex.ConfirmTitle"],
                lang["LsmashIndex.ConfirmMessage"]);
            confirmCmd.Execute(null);

            // Only proceed if user confirmed
            if (confirmCmd.DialogResult != true)
                return;
        }

        new OpenLsmashIndexProgressCmd(_modalNavS, videos).Execute(null);
    }
    #endregion

    public override void Dispose()
    {
        // Release retained event handlers and command references so the VM can be collected.
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        LsmashIndexRunner.RunningStateChanged -= OnLsmashIndexingStateChanged;
        _modalNavS.CurrentViewModelChanged -= OnModalStateChanged;
        ToolsImportCard.ToolImported -= OnToolImported;
        AnalyticsZone.CollectionChanged -= OnAnalyticsZoneCollectionChanged;
        if (_outputSettingCard != null)
            _outputSettingCard.PropertyChanged -= OnOutputSettingPropertyChanged;
        UnwireUpZoneDeleteCmds();
        ToolsImportCard.Dispose();
        UnsubFromImportedToolZones();
        UnsubFromToolsChecklist();
        UnsubZoneItemsCollectionChanged(UpstreamsZone);
        UnsubZoneItemsCollectionChanged(EncodersZone);
        UnsubZoneItemsCollectionChanged(AnalyticsZone);
        UnsubZoneItemsCollectionChanged(DependenciesZone);
        UnsubZoneItemsCollectionChanged(EncodingConfZone);
        UnsubZoneItemsCollectionChanged(VideoSrcImportZone);
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
