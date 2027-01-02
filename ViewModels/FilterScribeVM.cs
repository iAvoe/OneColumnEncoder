using OneColumnEncoder.Components;
using OneColumnEncoder.Components.Filters;
using OneColumnEncoder.CPU;
using OneColumnEncoder.Models.Analysis;
using OneColumnEncoder.ScriptGeneration;
using System.IO;

namespace OneColumnEncoder.ViewModels;

/// <summary>
/// Note:
/// Users must manually copy/enter the desired filters into the free text box in the ffmpeg tab to be accepted.
/// 
/// File save & ItemCard write back logic created by MainVM as OnSrcImported,
/// passed in via OpenFilterScribeCmd constructor as Action<>
/// </summary>
/// <remarks>AviSynth source parameter is implicitly passed (do not add), VapourSynth source parameter is explicitly passed (add)</remarks>
public class FilterScribeVM : BaseVM
{
    private readonly ModalNavS _modalNavS;
    private readonly Func<string> _getsrcPath;
    private readonly Action _closeAction;
    private readonly ToolItemCardVM _avsItem;
    private readonly ToolItemCardVM _vpyItem;
    private readonly Func<SrcFileKind?> _getPreferredScriptSrcKind;
    private readonly Func<string?> _getSelectedUpstreamExeName;
    private readonly Action<ToolItemCardVM, SrcFileKind, string> _afterImport;
    private readonly Action<string?> _applyFFmpegFilterArgs;
    private readonly Func<SrcRevisionRequest, string?> _sourceReviser;
    private readonly Func<bool> _hasSourceValidationError;
    private readonly Func<bool> _hasSarRepairWarning;
    private readonly Func<bool>? _isQueueRoute;
    private readonly Func<string[]>? _getQueueFilePaths;
    private readonly Func<bool>? _isConcatRoute;
    private readonly Func<string[]>? _getConcatFilePaths;
    private readonly Func<bool>? _isRepartRoute;
    private readonly Action<string?, string?>? _applyScriptFilters;
    private readonly Func<string?>? _getVspipePath;
    private readonly Func<string?>? _getVspipeY4mArg;
    private readonly Func<long>? _getTotalFrames;
    private readonly Func<string?>? _getAvs2yuvPath;
    private readonly Func<string?>? _getAvs2pipemodPath;
    private bool _fftwCopyPromptShown;
    private readonly Func<string?>? _getFfmpegPath;
    private readonly Func<string?>? _getTextEditorPath;
    private readonly string? _sourceFfprobeJson;
    private const int DisplayConcatPathMaxLength = 90;
    private const int NlmResearchRadiusMinimum = 2;
    private const int NlmResearchRadiusMaximum = 99;
    private const int NlmResearchRadiusDefault = 15;
    // VS-zipcl parameter ranges come from the vapoursynth-zipcl wiki. Float parameters keep
    // integer slider ticks scaled by 0.1 and format the emitted value with one decimal.
    private const int VSZipCLNumStreamsMinimum = 1;
    private const int VSZipCLNumStreamsMaximum = 32;
    private const int VSZipCLNumStreamsDefault = 2;
    private const int VSZipCLDebandIterationsMinimum = 0;
    private const int VSZipCLDebandIterationsMaximum = 32;
    private const int VSZipCLDebandIterationsDefault = 1;
    private const double VSZipCLDebandFloatScale = 0.1;
    private const int VSZipCLDebandThresholdMinimumTick = 0;
    private const int VSZipCLDebandThresholdMaximumTick = 1000;
    private const int VSZipCLDebandThresholdDefaultTick = 30;
    private const int VSZipCLDebandRadiusMinimumTick = 0;
    private const int VSZipCLDebandRadiusMaximumTick = 1000;
    private const int VSZipCLDebandRadiusDefaultTick = 160;
    private const int VSZipCLDebandGrainMinimumTick = 0;
    private const int VSZipCLDebandGrainMaximumTick = 1000;
    private const int VSZipCLDebandGrainDefaultTick = 40;
    private const int VSZipCLDebandDitherAlgoMinimum = 0;
    private const int VSZipCLDebandDitherAlgoMaximum = 3;
    private const int VSZipCLDebandDitherAlgoDefault = 0;
    private const int VSZipCLNLMeansTemporalRadiusMinimum = 0;
    private const int VSZipCLNLMeansTemporalRadiusMaximum = 16;
    private const int VSZipCLNLMeansTemporalRadiusDefault = 1;
    private const int VSZipCLNLMeansSpatialRadiusMinimum = 1;
    private const int VSZipCLNLMeansSpatialRadiusMaximum = 64;
    private const int VSZipCLNLMeansSpatialRadiusDefault = 2;
    private const int VSZipCLNLMeansPatchRadiusMinimum = 0;
    private const int VSZipCLNLMeansPatchRadiusMaximum = 8;
    private const int VSZipCLNLMeansPatchRadiusDefault = 4;
    private const double VSZipCLNLMeansFloatScale = 0.1;
    private const int VSZipCLNLMeansStrengthMinimumTick = 1;
    private const int VSZipCLNLMeansStrengthMaximumTick = 1000;
    private const int VSZipCLNLMeansStrengthDefaultTick = 12;
    private const int VSZipCLNLMeansWRefMinimumTick = 0;
    private const int VSZipCLNLMeansWRefMaximumTick = 100;
    private const int VSZipCLNLMeansWRefDefaultTick = 10;
    private const int VSZipCLNLMeansWModeMinimum = 0;
    private const int VSZipCLNLMeansWModeMaximum = 3;
    private const int VSZipCLNLMeansWModeDefault = 0;
    private const string VSZipCLNLMeansChannelsAutoValue = "auto";
    private const string VSZipCLNLMeansChannelsYValue = "Y";
    private const string VSZipCLNLMeansChannelsUVValue = "UV";
    private const string VSZipCLNLMeansChannelsYUVValue = "YUV";
    private const string VSZipCLNLMeansChannelsRgbValue = "RGB";
    private const double VSZipCLGaussBlurSigmaScale = 0.1;
    private const int VSZipCLGaussBlurSigmaMinimumTick = 1;
    private const int VSZipCLGaussBlurSigmaMaximumTick = 2500;
    private const int VSZipCLGaussBlurSigmaDefaultTick = 5;
    // ASharp slider ranges are integers whose emitted value always carries a ".0" fraction.
    private const int AsharpMaxStrengthMinimumValue = 1;
    private const int AsharpMaxStrengthMaximumValue = 32;
    private const int AsharpMaxStrengthDefault = 2;
    private const int AsharpSensitivityMinimumValue = 1;
    private const int AsharpSensitivityMaximumValue = 16;
    private const int AsharpSensitivityDefault = 4;
    private const int AsharpBlockEdgeMinimumValue = 1;
    private const int AsharpBlockEdgeMaximumValue = 4;
    private const int AsharpBlockEdgeDefault = 2;
    private const int AsharpBlockEdgeTickLabelCount = 4;
    private const string AsharpBlockEdgeDisabledText = "-1.0";
    // AviSynth Blur() radius range is -1.0..1.58, stepped by 0.316.
    private const double BlurRadiusStep = 0.316;
    private const int BlurNormalRadiusMinimum = 1;
    private const int BlurNormalRadiusMaximum = 5;
    private const int BlurNormalRadiusDefault = 3;
    private const int BlurSharpenRadiusMinimum = -4;
    private const int BlurSharpenRadiusMaximum = -1;
    private const int BlurSharpenRadiusDefault = -1;
    private const string BlurSharpenClampedRadiusText = "-1.0";
    // vszip BoxBlur: the radius is a real integer pixel radius (hradius/vradius) and cycles
    // drive hpasses/vpasses; unlike nlmeans_vulkan's pseudo-radius both step by 1.
    private const int VSZipBlurRadiusMinimum = 1;
    private const int VSZipBlurRadiusMaximum = 64;
    private const int VSZipBlurCyclesMinimum = 1;
    private const int VSZipBlurCyclesMaximum = 64;
    // ffmpeg histeq/cas sliders keep integer ticks and scale the emitted value to a decimal.
    private const int HisteqStrengthMinimumValue = 1;
    private const int HisteqStrengthMaximumValue = 10;
    private const int HisteqStrengthDefault = 2;
    private const double HisteqStrengthScale = 0.1;
    private const int HisteqIntensityMinimumValue = 1;
    private const int HisteqIntensityMaximumValue = 100;
    private const int HisteqIntensityDefault = 21;
    private const double HisteqIntensityScale = 0.01;
    private const string HisteqAntibandingNoneValue = "none";
    private const string HisteqAntibandingWeakValue = "weak";
    private const string HisteqAntibandingStrongValue = "strong";
    // vszip CLAHE: limit 0 disables the filter (effective range 1..256); horizontal/vertical tiles 0..24.
    private const int ClaheLimitMinimumValue = 0;
    private const int ClaheLimitMaximumValue = 256;
    private const int ClaheLimitDefault = 7;
    private const int ClaheTilesMinimumValue = 0;
    private const int ClaheTilesMaximumValue = 24;
    private const int ClaheTilesDefault = 3;
    private const int CasStrengthMinimumValue = 1;
    private const int CasStrengthMaximumValue = 10;
    private const int CasStrengthDefault = 2;
    private const double CasStrengthScale = 0.1;
    private const int CasPlanesMinimumValue = 1;
    private const int CasPlanesMaximumValue = 15;
    private const int CasPlanesDefault = 7;
    // ffmpeg levels (lutyuv): the two thumbs pick the adjusted luminance window in 0..255 space
    // like Photoshop's Levels; the gap (>= 2) keeps the window non-empty so the mapping stays defined.
    private const int LevelsRangeMinimumValue = 0;
    private const int LevelsRangeMaximumValue = 255;
    private const int LevelsRangeMinDefault = 0;
    private const int LevelsRangeMaxDefault = 255;
    private const int LevelsRangeMinimumGapValue = 2;
    // FFmpeg Levels plane bitmask (lutyuv y/u/v): bit 0 = Y, bit 1 = U, bit 2 = V; default Y only.
    private const int LevelsRangePlanesDefault = 1;
    // ffmpeg eq: brightness ticks -10..10 scaled by 0.1 cover -1.0..1.0. Contrast switches range via
    // the extreme-value checkboxes: normal ticks -10..30 scaled by 0.1 (-1.0..3.0, step 0.1); extreme
    // positive 3..903 and extreme negative -900..-1 use step 50 and are emitted as-is. Blackening
    // gamma maps to 0.1..0.9, whitening to 1.0..2.5.
    // A zero tick means "no change", so the param is omitted from the emitted filter.
    private const int EqBrightnessTickMinimum = -10;
    private const int EqBrightnessTickMaximum = 10;
    private const int EqBrightnessTickDefault = 0;
    private const double EqBrightnessScale = 0.1;
    private const int EqContrastNormalTickMinimum = -10;
    private const int EqContrastNormalTickMaximum = 30;
    private const int EqContrastNormalStep = 1;
    private const int EqContrastExtremePositiveTickMinimum = 3;
    private const int EqContrastExtremePositiveTickMaximum = 903;
    private const int EqContrastExtremeNegativeTickMinimum = -900;
    private const int EqContrastExtremeNegativeTickMaximum = -1;
    private const int EqContrastExtremeStep = 50;
    // Normal mode ticks are scaled by 0.1, so tick 10 is the ffmpeg default contrast of 1.0.
    private const int EqContrastTickDefault = 10;
    private const int EqSaturationTickMinimum = 0;
    private const int EqSaturationTickMaximum = 30;
    private const int EqSaturationTickDefault = 10;
    private const double EqSaturationScale = 0.1;
    private const int EqGammaWhitenTickMinimum = 10;
    private const int EqGammaWhitenTickMaximum = 25;
    private const int EqGammaWhitenTickDefault = 10;
    private const int EqGammaBlackenTickMinimum = 1;
    private const int EqGammaBlackenTickMaximum = 9;
    private const int EqGammaBlackenTickDefault = 9;
    private const double EqGammaScale = 0.1;
    private const int EqGammaWeightTickMinimum = 0;
    private const int EqGammaWeightTickMaximum = 10;
    private const int EqGammaWeightTickDefault = 10;
    private const double EqGammaWeightScale = 0.1;
    // ffmpeg colorbalance: ticks -100..100 scaled by 0.01 so the emitted step is 0.01; 0 is neutral.
    private const int ColorBalanceTickMinimum = -100;
    private const int ColorBalanceTickMaximum = 100;
    private const int ColorBalanceTickDefault = 0;
    private const double ColorBalanceScale = 0.01;
    // ColorBalance_x64.dll dither: 0 none, 1 ordered, 2 Floyd-Steinberg (plugin default 1).
    private const int AvsColorBalanceDitherNoneValue = 0;
    private const int AvsColorBalanceDitherOrderedValue = 1;
    private const int AvsColorBalanceDitherFloydSteinbergValue = 2;
    // ColorBalance_x64.dll rs..bh: integer values -100..100; 0 is neutral and omitted.
    private const int AvsColorBalanceTickMinimum = -100;
    private const int AvsColorBalanceTickMaximum = 100;
    private const int AvsColorBalanceTickDefault = 0;
    // ffmpeg unsharp matrix sizes are odd integers stepped by two.
    private const int UnsharpMatrixSizeMinimumValue = 3;
    private const int UnsharpMatrixSizeMaximumValue = 23;
    private const int UnsharpMatrixSizeDefault = 5;
    private const int UnsharpMatrixSizeStepValue = 2;
    private const int UnsharpMatrixSizeTickCountValue = 11;
    // unsharp strengths use 3..15 ticks scaled by 0.1 (0.3..1.5); blur mode negates the range.
    private const int UnsharpStrengthMinimumTick = 3;
    private const int UnsharpStrengthMaximumTick = 15;
    private const int UnsharpStrengthDefaultTick = 10;
    private const int UnsharpBlurStrengthMinimumTick = -15;
    private const int UnsharpBlurStrengthMaximumTick = -3;
    private const int UnsharpBlurStrengthDefaultTick = -10;
    private const double UnsharpStrengthScale = 0.1;
    // hqdn3d strengths are emitted as floats; temporal chroma uses half-unit ticks so its 4.5 default is exact.
    private const int Hqdn3dSpatialMinimumValue = 1;
    private const int Hqdn3dSpatialMaximumValue = 20;
    private const int Hqdn3dSpatialDefaultLuma = 4;
    private const int Hqdn3dSpatialDefaultChroma = 3;
    private const int Hqdn3dTemporalMinimumValue = 1;
    private const int Hqdn3dTemporalMaximumValue = 30;
    private const int Hqdn3dTemporalDefaultLuma = 6;
    private const double Hqdn3dHalfTickScale = 0.5;
    private const int Hqdn3dHalfTickMinimumValue = 2;
    private const int Hqdn3dHalfTickMaximumValue = 60;
    // 6.0 * 3.0 / 4.0 = 4.5, represented as 9 half-unit ticks.
    private const int Hqdn3dChromaTemporalDefaultTick = 9;
    // AviSynth Tweak(): hue/bright/dither_strength are emitted as their integer tick values
    // (hue and bright step by 3.0, dither_strength from 1.0 by 3.0); sat/cont keep 0.1-step
    // ticks scaled to a decimal. Tweak is a built-in core filter, so no plugin load line is
    // emitted; parameters at their filter defaults are omitted, sse=true is added only for
    // YUY2 sources, and dither_strength only travels with dither=true. The VapourSynth
    // counterpart is tweak_vs.dll (core.tweak.Tweak), which keeps the same AviSynth defaults,
    // emits the same hue/sat/bright/cont parameters and has no dither parameter at all.
    private const int TweakHueMinimumValue = -180;
    private const int TweakHueMaximumValue = 180;
    private const int TweakHueDefault = 0;
    private const int TweakSatTickMinimum = 0;
    private const int TweakSatTickMaximum = 100;
    private const int TweakSatTickDefault = 10;
    private const double TweakSatScale = 0.1;
    private const int TweakBrightMinimumValue = -255;
    private const int TweakBrightMaximumValue = 255;
    private const int TweakBrightDefault = 0;
    private const int TweakContTickMinimum = 0;
    private const int TweakContTickMaximum = 100;
    private const int TweakContTickDefault = 10;
    private const double TweakContScale = 0.1;
    private const int TweakDitherStrengthMinimumValue = 1;
    private const int TweakDitherStrengthMaximumValue = 256;
    private const int TweakDitherStrengthDefault = 1;
    // AviSynth Levels() and VapourSynth std.Levels gamma (the Tweak gamma counterpart): ticks
    // mirror the ffmpeg eq gamma range, blacken 0.1..0.9 and whiten 1.0..2.5 scaled by 0.1.
    // The AviSynth Tweak filter itself has no gamma parameter, so this control serves both
    // native Levels filters.
    private const int LevelsGammaWhitenTickMinimum = 10;
    private const int LevelsGammaWhitenTickMaximum = 25;
    private const int LevelsGammaWhitenTickDefault = 10;
    private const int LevelsGammaBlackenTickMinimum = 1;
    private const int LevelsGammaBlackenTickMaximum = 9;
    private const int LevelsGammaBlackenTickDefault = 9;
    private const double LevelsGammaScale = 0.1;
    // Plane bitmask behind the Levels plane checkboxes; default is plane 0 only.
    private const int LevelsGammaPlanesDefault = 1;
    // vsTAAmbk_lite is a VapourSynth-only Python AA script; the AA kernel supports
    // Eedi3 (2) and NNEDI3 (3) via vszip, or disabled (0), so the AA plane checkboxes map
    // to aatype/aatypeu/aatypev = kernel/0. Float parameters use 0.1-scaled integer slider ticks.
    private const string TAAmbkModuleName = "vsTAAmbk_lite";
    // Shared by every bundled-script import row (vsTAAmbk_lite, ApplyGradationCurves.avsi):
    // the real script line is replaced by this summary on the filter row.
    private const string ScriptImportDisplayPrefix = "$ Import: ";
    private const int TAAmbkAaTypeDisabledValue = 0;
    private const int TAAmbkAaTypeEedi3Value = 2;
    private const int TAAmbkAaTypeNnedi3Value = 3;
    private const int TAAmbkAaTypeDefaultValue = TAAmbkAaTypeNnedi3Value;
    private const int TAAmbkStrengthMinimumTick = 0;
    private const int TAAmbkStrengthMaximumTick = 5;
    private const int TAAmbkStrengthDefaultTick = 0;
    private const double TAAmbkStrengthScale = 0.1;
    private const int TAAmbkCycleMinimum = 0;
    private const int TAAmbkCycleMaximum = 5;
    private const int TAAmbkCycleDefault = 0;
    private const int TAAmbkMTypeMinimum = 0;
    private const int TAAmbkMTypeMaximum = 5;
    private const int TAAmbkMTypeDefault = 1;
    private const int TAAmbkMThrMinimum = 0;
    private const int TAAmbkMThrMaximum = 255;
    private const int TAAmbkMThrDefault = 24;
    private const int TAAmbkTxtMaskMinimum = 0;
    private const int TAAmbkTxtMaskMaximum = 255;
    private const int TAAmbkTxtMaskDefault = 0;
    private const int TAAmbkTxtFadeMinimum = 0;
    private const int TAAmbkTxtFadeMaximum = 60;
    private const int TAAmbkTxtFadeDefault = 0;
    private const int TAAmbkThinMinimum = 0;
    private const int TAAmbkThinMaximum = 16;
    private const int TAAmbkThinDefault = 0;
    private const int TAAmbkSharpMinimumTick = 1;
    private const int TAAmbkSharpMaximumTick = 9;
    private const int TAAmbkSharpDefaultTick = 5;
    private const double TAAmbkSharpScale = 0.1;
    private const string TAAmbkSharpOffValue = "off";
    private const string TAAmbkSharpConvolutionValue = "convolution";
    private const string TAAmbkSharpContraValue = "contra";
    private const int TAAmbkAaRepairMinimum = -24;
    private const int TAAmbkAaRepairMaximum = 24;
    private const int TAAmbkAaRepairDefault = 0;
    private const string TAAmbkPostAaAutoValue = "auto";
    private const string TAAmbkPostAaOnValue = "on";
    private const string TAAmbkPostAaOffValue = "off";
    private const int TAAmbkStabilizeMinimum = 0;
    private const int TAAmbkStabilizeMaximum = 3;
    private const int TAAmbkStabilizeDefault = 0;
    private const bool TAAmbkDown8Default = true;
    // FFmpeg native rotate (arbitrary degrees): the ±180° half turn is split into
    // FreeRotateTotalDivisions equal wedges (16 × 22.5°). The coarse slider steps one wedge per
    // tick (0..7 per direction) and the fine slider spans exactly one wedge (0.01..22.50°); both
    // derive from the same wedge size so changing the division count keeps their ticks in sync.
    private const int FreeRotateTotalDivisions = 16;
    private const int FreeRotateHalfTurnDivisions = FreeRotateTotalDivisions / 2;
    private const int FreeRotateHundredthsPerDegree = 100;
    private const int FreeRotateHalfTurnHundredths = 180 * FreeRotateHundredthsPerDegree;
    private const int FreeRotateCoarseStepHundredths =
        FreeRotateHalfTurnHundredths / FreeRotateHalfTurnDivisions;
    private const int FreeRotateFineTickMinimum = 1;
    private const int FreeRotateFineTickMaximum = FreeRotateCoarseStepHundredths;
    private const int FreeRotateFineTickDefault = 100;
    private const double FreeRotateFineScale = 0.01;
    private const int FreeRotateCoarseTickMinimum = 0;
    private const int FreeRotateCoarseTickMaximum = FreeRotateHalfTurnDivisions - 1;
    private const int FreeRotateCoarseTickDefault = 0;
    private ColorSpaceAnalysisM _colorSpaceAnalysis = ColorSpaceConverter.Analyze(null);
    private PixelFormatDescriptor _sourceFormat = PixelFormatDescriptor.Empty;
    private int _sourceBitDepth;
    private string? _sourceColorRange;
    private bool _hasSourceAnalysis;
    private bool _sourceIsProgressive = true;
    private string _colorSpacePeakNits = string.Empty;
    private string _vszipclDeviceId = "0";
    private int _vszipclNumStreams = VSZipCLNumStreamsDefault;
    private int _vszipclDebandIterations = VSZipCLDebandIterationsDefault;
    private int _vszipclDebandThreshold = VSZipCLDebandThresholdDefaultTick;
    private int _vszipclDebandRadius = VSZipCLDebandRadiusDefaultTick;
    private int _vszipclDebandGrain = VSZipCLDebandGrainDefaultTick;
    private int _vszipclDebandDitherAlgo = VSZipCLDebandDitherAlgoDefault;
    private bool _vszipclDebandDither = true;
    private bool _vszipclDebandDitherExplicit;
    private bool _vszipclDebandPlane0 = true;
    private bool _vszipclDebandPlane1 = true;
    private bool _vszipclDebandPlane2 = true;
    private bool _vszipclDebandPlane3 = true;
    private int _vszipclNLMeansTemporalRadius = VSZipCLNLMeansTemporalRadiusDefault;
    private int _vszipclNLMeansSpatialRadius = VSZipCLNLMeansSpatialRadiusDefault;
    private int _vszipclNLMeansPatchRadius = VSZipCLNLMeansPatchRadiusDefault;
    private int _vszipclNLMeansStrength = VSZipCLNLMeansStrengthDefaultTick;
    private int _vszipclNLMeansWMode = VSZipCLNLMeansWModeDefault;
    private int _vszipclNLMeansWRef = VSZipCLNLMeansWRefDefaultTick;
    private string _vszipclNLMeansChannels = VSZipCLNLMeansChannelsAutoValue;
    private int _vszipclGaussBlurSigma = VSZipCLGaussBlurSigmaDefaultTick;
    private string _nlmVramGb = "8";
    private string _nlmVkDeviceId = "0";
    private int _nlmResearchRadius = NlmResearchRadiusDefault;
    private int _asharpMaxStrength = AsharpMaxStrengthDefault;
    private int _asharpSensitivity = AsharpSensitivityDefault;
    private int _asharpBlockEdge = AsharpBlockEdgeDefault;
    private int _histeqStrength = HisteqStrengthDefault;
    private int _histeqIntensity = HisteqIntensityDefault;
    private string _histeqAntibanding = HisteqAntibandingNoneValue;
    private int _claheLimit = ClaheLimitDefault;
    private bool _claheLimitMapToBitDepth = true;
    private int _claheTilesHorizontal = ClaheTilesDefault;
    private int _claheTilesVertical = ClaheTilesDefault;
    private int _casStrength = CasStrengthDefault;
    private int _casPlanes = CasPlanesDefault;
    private bool _avsCasApplyY = true;
    private bool _avsCasApplyU = true;
    private bool _avsCasApplyV = true;
    private int _levelsRangeMin = LevelsRangeMinDefault;
    private int _levelsRangeMax = LevelsRangeMaxDefault;
    private int _levelsRangeUChromaMin = LevelsRangeMinDefault;
    private int _levelsRangeUChromaMax = LevelsRangeMaxDefault;
    private int _levelsRangeVChromaMin = LevelsRangeMinDefault;
    private int _levelsRangeVChromaMax = LevelsRangeMaxDefault;
    private int _levelsRangePlanes = LevelsRangePlanesDefault;
    private bool _levelsRangeStretch = true;
    private int _eqBrightnessTick = EqBrightnessTickDefault;
    private bool _eqContrastExtremePositive;
    private bool _eqContrastExtremeNegative;
    private int _eqContrastTick = EqContrastTickDefault;
    private int _eqSaturationTick = EqSaturationTickDefault;
    private bool _eqGammaUseRgb;
    private bool _eqGammaBlacken;
    private int _eqGammaTick = EqGammaWhitenTickDefault;
    private bool _eqGammaRBlacken;
    private int _eqGammaRTick = EqGammaWhitenTickDefault;
    private bool _eqGammaGBlacken;
    private int _eqGammaGTick = EqGammaWhitenTickDefault;
    private bool _eqGammaBBlacken;
    private int _eqGammaBTick = EqGammaWhitenTickDefault;
    private int _eqGammaWeightTick = EqGammaWeightTickDefault;
    private bool _colorBalanceAdvanced;
    private int _colorBalanceRTick = ColorBalanceTickDefault;
    private int _colorBalanceGTick = ColorBalanceTickDefault;
    private int _colorBalanceBTick = ColorBalanceTickDefault;
    private int _colorBalanceRmTick = ColorBalanceTickDefault;
    private int _colorBalanceGmTick = ColorBalanceTickDefault;
    private int _colorBalanceBmTick = ColorBalanceTickDefault;
    private int _colorBalanceRsTick = ColorBalanceTickDefault;
    private int _colorBalanceGsTick = ColorBalanceTickDefault;
    private int _colorBalanceBsTick = ColorBalanceTickDefault;
    private int _colorBalanceRhTick = ColorBalanceTickDefault;
    private int _colorBalanceGhTick = ColorBalanceTickDefault;
    private int _colorBalanceBhTick = ColorBalanceTickDefault;
    private readonly CurveModel _curvesModel = new();
    private readonly CurvePointRow[] _curvesRows;
    private CurvePoint? _curvesSelectedPoint;
    private string _curvesAddInputText = string.Empty;
    private string _curvesAddOutputText = string.Empty;
    private CurveNotice _curvesNotice;
    // ColorBalance_x64.dll state shared by the AVS and VS tabs; the rs..bh fields mirror the ffmpeg colorbalance
    // layout (basic mode drives one channel across all three tones, advanced mode is independent),
    // keep_luma / curve_mode / dither follow the plugin defaults.
    private bool _avsColorBalanceAdvanced;
    private int _avsColorBalanceRTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceGTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceBTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceRsTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceGsTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceBsTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceRmTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceGmTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceBmTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceRhTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceGhTick = AvsColorBalanceTickDefault;
    private int _avsColorBalanceBhTick = AvsColorBalanceTickDefault;
    private bool _avsColorBalanceKeepLuma = true;
    private int _avsColorBalanceDither = AvsColorBalanceDitherOrderedValue;
    private int _unsharpLx = UnsharpMatrixSizeDefault;
    private int _unsharpLy = UnsharpMatrixSizeDefault;
    private bool _unsharpReuseLumaWidth = true;
    private int _unsharpLumaStrength = UnsharpStrengthDefaultTick;
    private bool _unsharpLumaUseAsBlur;
    private bool _unsharpChromaEnabled;
    private bool _unsharpChromaProportional = true;
    private int _unsharpCx = UnsharpMatrixSizeDefault;
    private int _unsharpCy = UnsharpMatrixSizeDefault;
    private int _unsharpChromaStrength = UnsharpStrengthDefaultTick;
    private bool _unsharpChromaUseAsBlur;
    private bool _unsharpAlphaEnabled;
    private int _unsharpAx = UnsharpMatrixSizeDefault;
    private int _unsharpAy = UnsharpMatrixSizeDefault;
    private bool _unsharpReuseAlphaWidth = true;
    private int _unsharpAlphaStrength = UnsharpStrengthDefaultTick;
    private bool _unsharpAlphaUseAsBlur;
    private int _avsHqdn3dLumaSpatial = Hqdn3dSpatialDefaultLuma;
    private bool _avsHqdn3dChromaSpatialEnabled;
    private int _avsHqdn3dChromaSpatial = Hqdn3dSpatialDefaultChroma;
    private bool _avsHqdn3dLumaTemporalEnabled;
    private int _avsHqdn3dLumaTemporal = Hqdn3dTemporalDefaultLuma;
    private bool _avsHqdn3dChromaTemporalEnabled;
    private int _avsHqdn3dChromaTemporalTicks = Hqdn3dChromaTemporalDefaultTick;
    private bool _avsHqdn3dApplyY = true;
    private bool _avsHqdn3dApplyU = true;
    private bool _avsHqdn3dApplyV = true;
    private int _ffmpegHqdn3dLumaSpatial = Hqdn3dSpatialDefaultLuma;
    private bool _ffmpegHqdn3dChromaSpatialEnabled;
    private int _ffmpegHqdn3dChromaSpatial = Hqdn3dSpatialDefaultChroma;
    private bool _ffmpegHqdn3dLumaTmpEnabled;
    private int _ffmpegHqdn3dLumaTmp = Hqdn3dTemporalDefaultLuma;
    private bool _ffmpegHqdn3dChromaTmpEnabled;
    private int _ffmpegHqdn3dChromaTmpTicks = Hqdn3dChromaTemporalDefaultTick;
    private int _tweakHue = TweakHueDefault;
    private int _tweakSat = TweakSatTickDefault;
    private int _tweakBright = TweakBrightDefault;
    private int _tweakCont = TweakContTickDefault;
    private bool _tweakDither;
    private int _tweakDitherStrength = TweakDitherStrengthDefault;
    private bool _levelsGammaBlacken;
    private int _levelsGammaTick = LevelsGammaWhitenTickDefault;
    private int _levelsGammaPlanes = LevelsGammaPlanesDefault;
    private bool _taaMbkAaY = true;
    private bool _taaMbkAaU = true;
    private bool _taaMbkAaV = true;
    private int _taaMbkAaType = TAAmbkAaTypeDefaultValue;
    private int _taaMbkStrength = TAAmbkStrengthDefaultTick;
    private int _taaMbkCycle = TAAmbkCycleDefault;
    private int _taaMbkMType = TAAmbkMTypeDefault;
    private int _taaMbkMThr = TAAmbkMThrDefault;
    private int _taaMbkTxtMask = TAAmbkTxtMaskDefault;
    private int _taaMbkTxtFade = TAAmbkTxtFadeDefault;
    private int _taaMbkThin = TAAmbkThinDefault;
    private string _taaMbkSharp = TAAmbkSharpOffValue;
    private int _taaMbkSharpStrength = TAAmbkSharpDefaultTick;
    private int _taaMbkAaRepair = TAAmbkAaRepairDefault;
    private string _taaMbkPostAa = TAAmbkPostAaAutoValue;
    private int _taaMbkStabilize = TAAmbkStabilizeDefault;
    private bool _taaMbkDown8 = TAAmbkDown8Default;
    private bool _blurUseAsSharpen;
    private int _blurRadius = BlurNormalRadiusDefault;
    private int _vszipBlurRadius = VSZipBlurRadiusMinimum;
    private int _vszipBlurCycles = VSZipBlurCyclesMinimum;
    private (int Min, int Max, List<string> Labels)? _blurRadiusTickLabelCache;
    private (int Min, int Max, List<int> Values)? _blurRadiusTickValueCache;
    private (int Min, int Max, List<string> Labels)? _asharpMaxStrengthTickLabelCache;
    private (int Min, int Max, List<string> Labels)? _asharpSensitivityTickLabelCache;
    private (int Min, int Max, List<string> Labels)? _asharpBlockEdgeTickLabelCache;
    private readonly System.Windows.Threading.DispatcherTimer _cropRefreshTimer;
    private bool _cropRefreshPending;
    public CloseModalCmd CloseCmd { get; }
    public ObservableCollection<AppConfItem> SettingsListing { get; } = [];
    public bool IsConcatMode => _isConcatRoute?.Invoke() == true || IsRepartMode;
    public bool IsRepartMode => _isRepartRoute?.Invoke() == true;
    // 0: AVS, 1: VS, 2: ffmpeg
    private int _selectedTabIndex;
    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (SetProperty(ref _selectedTabIndex, value))
            {
                // The L / T / R / B sliders are the AviSynth Crop() parameters, so leaving that tab
                // drops them instead of letting a hidden setting keep shrinking the other scripts.
                if (value != 0)
                    ResetCropEdges();
                NotifyTabDependentProperties();
            }
        }
    }
    public bool IsAvsTabSelected => _selectedTabIndex == 0;
    public bool IsVpyTabSelected => _selectedTabIndex == 1;
    public bool IsFFmpegTabSelected => _selectedTabIndex == 2;
    public bool IsScriptTabSelected => IsAvsTabSelected || IsVpyTabSelected;
    public bool IsAvsOrFFmpegTabSelected => IsAvsTabSelected || IsFFmpegTabSelected;
    public bool IsDenoiseSectionVisible => IsFFmpegTabSelected || IsAvsTabSelected;
    public bool IsDebandSectionVisible => IsFFmpegTabSelected || IsVpyTabSelected;

    public string SelectedRotateFilterDisplay =>
        GetSelectedTabFilter(AvsRotateFilterDisplay, VpyRotateFilterDisplay, FFmpegRotateFilterDisplay);

    public string SelectedRotateFilter =>
        GetSelectedTabFilter(AvsRotateFilter, VpyRotateFilter, FFmpegRotateFilter);

    public string SelectedHFlipFilter =>
        GetSelectedTabFilter(AvsHFlipFilter, VpyHFlipFilter, LangProviderBase.NAText);

    public string SelectedVFlipFilter =>
        GetSelectedTabFilter(AvsVFlipFilter, VpyVFlipFilter, LangProviderBase.NAText);

    public string SelectedCropFilterDisplay =>
        GetSelectedTabFilter(AviSynthCropFilter, VapourSynthCropFilter, FFmpegCropFilterDisplay);

    public string SelectedCropFilter =>
        GetSelectedTabFilter(AviSynthCropFilter, VapourSynthCropFilter, FFmpegCropFilter);

    public string SelectedResizeFilterDisplay =>
        GetSelectedTabFilter(BuildPluginLoadDisplay(AviSynthResizeFilterWithImport), BuildPluginLoadDisplay(VapourSynthResizeFilterWithImport), FFmpegResizeFilterDisplay);

    public string SelectedResizeFilter =>
        GetSelectedTabFilter(AviSynthResizeFilterWithImport, VapourSynthResizeFilterWithImport, FFmpegResizeFilter);

    public string SelectedNearestNeighborFilterDisplay =>
        GetSelectedTabFilter(AviSynthNearestNeighborFilter, VapourSynthNearestNeighborFilter, FFmpegNearestNeighborFilterDisplay);

    public string SelectedNearestNeighborFilter =>
        GetSelectedTabFilter(AviSynthNearestNeighborFilter, VapourSynthNearestNeighborFilter, FFmpegNearestNeighborFilter);

    public string SelectedMmpxFilterDisplay =>
        GetSelectedTabFilter(AviSynthMmpxFilterDisplay, VapourSynthMmpxFilterDisplay, LangProviderBase.NAText);

    public string SelectedMmpxFilter =>
        GetSelectedTabFilter(AviSynthMmpxFilter, VapourSynthMmpxFilter, LangProviderBase.NAText);

    public string SelectedChroma422FilterDisplay =>
        GetSelectedTabFilter(AviSynthChroma422FilterDisplay, VapourSynthChroma422FilterDisplay, FFmpegChroma422FilterDisplay);

    public string SelectedChroma422Filter =>
        GetSelectedTabFilter(AviSynthChroma422Filter, VapourSynthChroma422Filter, FFmpegChroma422Filter);

    public string SelectedChroma420FilterDisplay =>
        GetSelectedTabFilter(AviSynthChroma420FilterDisplay, VapourSynthChroma420FilterDisplay, FFmpegChroma420FilterDisplay);

    public string SelectedChroma420Filter =>
        GetSelectedTabFilter(AviSynthChroma420Filter, VapourSynthChroma420Filter, FFmpegChroma420Filter);

    public string SelectedBlurFilterDisplay =>
        GetSelectedTabFilter(AviSynthBlurFilter, VapourSynthBlurFilterDisplay, LangProviderBase.NAText);

    public string SelectedBlurFilter =>
        GetSelectedTabFilter(AviSynthBlurFilter, VSZipBlurFilter, LangProviderBase.NAText);

    public string SelectedAsharpFilterDisplay =>
        GetSelectedTabFilter(AviSynthAsharpFilterDisplay, VapourSynthASharpFilterDisplay, LangProviderBase.NAText);

    public string SelectedAsharpFilter =>
        GetSelectedTabFilter(AviSynthAsharpFilter, VapourSynthASharpFilter, LangProviderBase.NAText);

    public string SelectedGBlurFilterDisplay =>
        GetSelectedTabFilter(AvsGBlurFilterDisplay, VpyGBlurFilterDisplay, LangProviderBase.NAText);
    public string SelectedGBlurFilter =>
        GetSelectedTabFilter(AvsGBlurFilter, VpyGBlurFilter, LangProviderBase.NAText);
    public string SelectedF2QBlurFilterDisplay =>
        GetSelectedTabFilter(AvsF2QBlurFilterDisplay, VpyF2QBlurFilterDisplay, LangProviderBase.NAText);
    public string SelectedF2QBlurFilter =>
        GetSelectedTabFilter(AvsF2QBlurFilter, VpyF2QBlurFilter, LangProviderBase.NAText);
    public string SelectedF2QSharpFilterDisplay =>
        GetSelectedTabFilter(AvsF2QSharpFilterDisplay, VpyF2QSharpFilterDisplay, LangProviderBase.NAText);
    public string SelectedF2QSharpFilter =>
        GetSelectedTabFilter(AvsF2QSharpFilter, VpyF2QSharpFilter, LangProviderBase.NAText);
    public string SelectedMorphFilterDisplay =>
        GetSelectedTabFilter(AvsMorphFilterDisplay, LangProviderBase.NAText, LangProviderBase.NAText);
    public string SelectedMorphFilter =>
        GetSelectedTabFilter(AvsMorphFilter, LangProviderBase.NAText, LangProviderBase.NAText);
    public string SelectedF1QCleanFilterDisplay =>
        GetSelectedTabFilter(AvsF1QCleanFilterDisplay, VpyF1QCleanFilterDisplay, LangProviderBase.NAText);
    public string SelectedF1QCleanFilter =>
        GetSelectedTabFilter(AvsF1QCleanFilter, VpyF1QCleanFilter, LangProviderBase.NAText);
    public string SelectedF1QLimitFilterDisplay =>
        GetSelectedTabFilter(LangProviderBase.NAText, VpyF1QLimitFilterDisplay, LangProviderBase.NAText);
    public string SelectedF1QLimitFilter =>
        GetSelectedTabFilter(LangProviderBase.NAText, VpyF1QLimitFilter, LangProviderBase.NAText);
    public string SelectedF2QLimitFilterDisplay =>
        GetSelectedTabFilter(LangProviderBase.NAText, VpyF2QLimitFilterDisplay, LangProviderBase.NAText);
    public string SelectedF2QLimitFilter =>
        GetSelectedTabFilter(LangProviderBase.NAText, VpyF2QLimitFilter, LangProviderBase.NAText);

    public string SelectedDenoiseFilterDisplay =>
        GetSelectedTabFilter(AviSynthHqdn3dDsnoiseFilterDisplay, LangProviderBase.NAText, FFmpegHqdn3dDenoiseFilterDisplay);

    public string SelectedDenoiseFilter =>
        GetSelectedTabFilter(AviSynthHqdn3dDenoiseFilter, LangProviderBase.NAText, FFmpegHqdn3dDenoiseFilter);

    public string SelectedSubtitleFilterDisplay =>
        GetSelectedTabFilter(AviSynthAssRenderFilter, VapourSynthSubtitleFilter, FFmpegSubtitleFilterDisplay);

    public string SelectedPlaceboLoadCommandDisplay =>
        GetSelectedTabFilter(AviSynthPlaceboLoadCommandDisplay, VapourSynthPlaceboLoadCommandDisplay, LangProviderBase.NAText);

    public string SelectedPlaceboLoadCommand =>
        GetSelectedTabFilter(AviSynthPlaceboLoadCommand, VapourSynthPlaceboLoadCommand, LangProviderBase.NAText);

    public string SelectedHlgTargetLabel => IsVpyTabSelected ? "HLG→SDR" : "HLG→709";
    public static string SelectedDoviSdrTargetLabel => "DOVI SDR→709";
    public string SelectedDoviHdrTargetLabel => IsVpyTabSelected ? "DOVI HDR→SDR709" : "DOVI HDR→709";

    public string SelectedLowToHighColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthLowToHighColorFilterDisplay, VapourSynthLowToHighColorFilterDisplay, FFmpegLowToHighColorFilterDisplay);

    public string SelectedLowToHighColorFilter =>
        GetSelectedTabFilter(AviSynthLowToHighColorFilterDisplay, VapourSynthLowToHighColorFilterDisplay, FFmpegLowToHighColorFilter);

    public string SelectedHighToLowColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthHighToLowColorFilterDisplay, VapourSynthHighToLowColorFilterDisplay, FFmpegHighToLowColorFilterDisplay);

    public string SelectedHighToLowColorFilter =>
        GetSelectedTabFilter(AviSynthHighToLowColorFilterDisplay, VapourSynthHighToLowColorFilterDisplay, FFmpegHighToLowColorFilter);

    public string SelectedHdrToSdrColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthHdrToSdrColorFilterDisplay, VapourSynthHdrToSdrColorFilterDisplay, FFmpegHdrToSdrColorFilterDisplay);

    public string SelectedHdrToSdrColorFilter =>
        GetSelectedTabFilter(AviSynthHdrToSdrColorFilterDisplay, VapourSynthHdrToSdrColorFilterDisplay, FFmpegHdrToSdrColorFilter);

    public string SelectedHighHdrToLowSdrColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthHighHdrToLowSdrColorFilterDisplay, VapourSynthHighHdrToLowSdrColorFilterDisplay, FFmpegHighHdrToLowSdrColorFilterDisplay);

    public string SelectedHighHdrToLowSdrColorFilter =>
        GetSelectedTabFilter(AviSynthHighHdrToLowSdrColorFilterDisplay, VapourSynthHighHdrToLowSdrColorFilterDisplay, FFmpegHighHdrToLowSdrColorFilter);

    public string SelectedHlgToSdrColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthHlgToSdrColorFilterDisplay, VapourSynthHlgToSdrColorFilterDisplay, FFmpegHlgToSdrColorFilterDisplay);

    public string SelectedHlgToSdrColorFilter =>
        GetSelectedTabFilter(AviSynthHlgToSdrColorFilterDisplay, VapourSynthHlgToSdrColorFilterDisplay, FFmpegHlgToSdrColorFilter);

    public string SelectedDoviSdrTo709ColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthDoviSdrTo709ColorFilterDisplay, VapourSynthDoviSdrTo709ColorFilterDisplay, FFmpegDoviSdrTo709ColorFilterDisplay);

    public string SelectedDoviSdrTo709ColorFilter =>
        GetSelectedTabFilter(AviSynthDoviSdrTo709ColorFilterDisplay, VapourSynthDoviSdrTo709ColorFilterDisplay, FFmpegDoviSdrTo709ColorFilter);

    public string SelectedDoviHdrToSdrColorFilterDisplay =>
        GetSelectedTabFilter(AviSynthDoviHdrToSdrColorFilterDisplay, VapourSynthDoviHdrToSdrColorFilterDisplay, FFmpegDoviHdrToSdrColorFilterDisplay);

    public string SelectedDoviHdrToSdrColorFilter =>
        GetSelectedTabFilter(AviSynthDoviHdrToSdrColorFilterDisplay, VapourSynthDoviHdrToSdrColorFilterDisplay, FFmpegDoviHdrToSdrColorFilter);

    private string GetSelectedTabFilter(string avsFilter, string vpyFilter, string ffmpegFilter) =>
        _selectedTabIndex switch
        {
            0 => avsFilter,
            1 => vpyFilter,
            2 => ffmpegFilter,
            _ => LangProviderBase.NAText
        };

    // The bundled plugin folder is only known at run time and says nothing about the filter,
    // so the filter rows never print it: every plugin load is summarised on one line.
    private const string PluginLoadDisplayPrefix = "$ LoadPlugin: ";
    private static readonly string[] PluginLoadLinePrefixes = ["core.std.LoadPlugin(", "LoadPlugin("];
    // Guard whose only statement is a plugin load; the summary line already covers it.
    private const string PluginLoadGuardPrefix = "if not hasattr(core, 'fmtc'):";

    /// <summary>
    /// Turns a generated command into the text shown on its filter row: plugin paths are
    /// reduced to file names and collected into a single "$ LoadPlugin: a.dll, b.dll" line,
    /// which keeps the row short and free of the user's folder layout.
    /// The real command is still what gets inserted into the script box.
    /// </summary>
    private static string BuildPluginLoadDisplay(string command)
    {
        List<string> pluginNames = [];
        List<string> filterLines = [];
        foreach (string line in command.Split("\r\n"))
        {
            string trimmed = line.Trim();
            if (IsPluginLoadLine(trimmed))
            {
                string name = Path.GetFileName(GetQuotedPluginPath(trimmed));
                if (name.Length > 0 && !pluginNames.Contains(name, StringComparer.OrdinalIgnoreCase))
                    pluginNames.Add(name);
                continue;
            }

            if (trimmed.StartsWith(PluginLoadGuardPrefix, StringComparison.Ordinal)) continue;

            filterLines.Add(line);
        }

        if (pluginNames.Count == 0)
            return string.Join("\r\n", filterLines);

        // Prepend the summary and drop the blank lines left by the removed loads.
        filterLines.RemoveAll(static line => string.IsNullOrWhiteSpace(line));
        filterLines.Insert(0, PluginLoadDisplayPrefix + string.Join(", ", pluginNames));
        return string.Join("\r\n", filterLines);
    }

    private static bool IsPluginLoadLine(string trimmedLine) =>
        PluginLoadLinePrefixes.Any(prefix => trimmedLine.StartsWith(prefix, StringComparison.Ordinal));

    private static string GetQuotedPluginPath(string trimmedLine)
    {
        int start = trimmedLine.IndexOf('"');
        int end = trimmedLine.LastIndexOf('"');
        return start < 0 || end <= start ? string.Empty : trimmedLine[(start + 1)..end];
    }

    private void NotifyTabDependentProperties()
    {
        NotifyProperties(
            nameof(IsAvsTabSelected),
            nameof(IsVpyTabSelected),
            nameof(IsFFmpegTabSelected),
            nameof(IsScriptTabSelected),
            nameof(IsAvsOrFFmpegTabSelected),
            nameof(IsFFmpegOrVpyTabSelected),
            nameof(SelectedLevelsRangeFilter),
            nameof(SelectedLevelsRangeFilterDisplay),
            nameof(IsLevelsRangeLumaVisible),
            nameof(IsLevelsRangeUVisible),
            nameof(IsLevelsRangeVVisible),
            nameof(SelectedLevelsGammaFilter),
            nameof(SelectedLevelsGammaFilterDisplay),
            nameof(IsDenoiseSectionVisible),
            nameof(IsDebandSectionVisible),
            nameof(SelectedRotateFilterDisplay),
            nameof(SelectedRotateFilter),
            nameof(SelectedHFlipFilter),
            nameof(SelectedVFlipFilter),
            nameof(IsCropEdgeApplicable),
            nameof(HasCropFilter),
            nameof(FFmpegCropFilter),
            nameof(FFmpegCropFilterDisplay),
            nameof(VapourSynthCropFilter),
            nameof(AviSynthCropFilter),
            nameof(SelectedCropFilterDisplay),
            nameof(SelectedCropFilter),
            nameof(SelectedResizeFilterDisplay),
            nameof(SelectedResizeFilter),
            nameof(SelectedNearestNeighborFilterDisplay),
            nameof(SelectedNearestNeighborFilter),
            nameof(SelectedMmpxFilterDisplay),
            nameof(SelectedMmpxFilter),
            nameof(SelectedChroma422FilterDisplay),
            nameof(SelectedChroma422Filter),
            nameof(SelectedChroma420FilterDisplay),
            nameof(SelectedChroma420Filter),
            nameof(SelectedBlurFilterDisplay),
            nameof(SelectedBlurFilter),
            nameof(SelectedAsharpFilterDisplay),
            nameof(SelectedAsharpFilter),
            nameof(SelectedGBlurFilterDisplay),
            nameof(SelectedGBlurFilter),
            nameof(SelectedF2QBlurFilterDisplay),
            nameof(SelectedF2QBlurFilter),
            nameof(SelectedF2QSharpFilterDisplay),
            nameof(SelectedF2QSharpFilter),
            nameof(SelectedMorphFilterDisplay),
            nameof(SelectedMorphFilter),
            nameof(SelectedF1QCleanFilterDisplay),
            nameof(SelectedF1QCleanFilter),
            nameof(SelectedF1QLimitFilterDisplay),
            nameof(SelectedF1QLimitFilter),
            nameof(SelectedF2QLimitFilterDisplay),
            nameof(SelectedF2QLimitFilter),
            nameof(SelectedCasFilterDisplay),
            nameof(SelectedCasFilter),
            nameof(SelectedColorBalanceFilterDisplay),
            nameof(SelectedColorBalanceFilter),
            nameof(SelectedTweakFilterDisplay),
            nameof(SelectedTweakFilter),
            nameof(SelectedCurvesFilterDisplay),
            nameof(SelectedCurvesFilter),
            nameof(SelectedDenoiseFilterDisplay),
            nameof(SelectedDenoiseFilter),
            nameof(SelectedSubtitleFilterDisplay),
            nameof(SelectedPlaceboLoadCommandDisplay),
            nameof(SelectedPlaceboLoadCommand),
            nameof(SelectedHlgTargetLabel),
            nameof(SelectedDoviSdrTargetLabel),
            nameof(SelectedDoviHdrTargetLabel),
            nameof(SelectedLowToHighColorFilterDisplay),
            nameof(SelectedLowToHighColorFilter),
            nameof(SelectedHighToLowColorFilterDisplay),
            nameof(SelectedHighToLowColorFilter),
            nameof(SelectedHdrToSdrColorFilterDisplay),
            nameof(SelectedHdrToSdrColorFilter),
            nameof(SelectedHighHdrToLowSdrColorFilterDisplay),
            nameof(SelectedHighHdrToLowSdrColorFilter),
            nameof(SelectedHlgToSdrColorFilterDisplay),
            nameof(SelectedHlgToSdrColorFilter),
            nameof(SelectedDoviSdrTo709ColorFilterDisplay),
            nameof(SelectedDoviSdrTo709ColorFilter),
            nameof(SelectedDoviHdrToSdrColorFilterDisplay),
            nameof(SelectedDoviHdrToSdrColorFilter),
            nameof(IsLowToHighColorFilterVisible),
            nameof(IsHighToLowColorFilterVisible),
            nameof(IsHdrToSdrColorFilterVisible),
            nameof(IsHighHdrToLowSdrColorFilterVisible),
            nameof(IsHlgToSdrColorFilterVisible),
            nameof(IsDoviSdrTo709ColorFilterVisible),
            nameof(IsDoviHdrToSdrColorFilterVisible),
            nameof(CanClearFilters));
        ClearFiltersCommand?.OnCanExecuteChanged();

        // Every tab previews with its own frame server, the panel shows the one of the selected tab.
        PreviewVM = PreviewerFor(CurrentPreviewKind);
        RefreshPreviewCommandStates();
    }

    private void NotifyProperties(params string[] propertyNames)
    {
        foreach (string propertyName in propertyNames)
            OnPropertyChanged(propertyName);
    }

    private void NotifySourceDimensionProperties()
    {
        NotifyProperties(
            nameof(HasSource),
            nameof(IsScaleApplicable),
            nameof(ResolutionWidthMinimum),
            nameof(ResolutionWidthMaximum),
            nameof(ResolutionHeightMinimum),
            nameof(ResolutionHeightMaximum),
            nameof(ResolutionWidthTickLabels),
            nameof(ResolutionHeightTickLabels),
            nameof(ResolutionStep),
            nameof(IsRgbToYuvConversionApplicable),
            nameof(ScaleNotApplicableText));
        NotifyFreeRotateFilterProperties();
        NotifyF2QBlurProperties();
        NotifyF2QSharpProperties();
        NotifyFanProperties();
        NotifyDeJitterProperties();
        NotifyStepFilterProperties();
        RefreshTAAmbkSourceDependentProperties();
    }

    private void NotifyResolutionFilterProperties()
    {
        NotifyProperties(
            nameof(IsResolutionUpscale),
            nameof(IsResolutionShrink),
            nameof(IsResolutionAspectLocked),
            nameof(ResolutionModeLabel),
            nameof(ResolutionWidth),
            nameof(ResolutionHeight),
            nameof(ResolutionWidthMinimum),
            nameof(ResolutionWidthMaximum),
            nameof(ResolutionHeightMinimum),
            nameof(ResolutionHeightMaximum),
            nameof(ResolutionWidthTickLabels),
            nameof(ResolutionHeightTickLabels),
            nameof(ResolutionTargetDisplay),
            nameof(TargetDisplay),
            nameof(FFmpegResizeFilter),
            nameof(FFmpegResizeFilterDisplay),
            nameof(FFmpegUpscaleFilter),
            nameof(FFmpegUpscaleFilterDisplay),
            nameof(VapourSynthResizeFilter),
            nameof(AviSynthResizeFilter),
            nameof(VapourSynthResizeFilterWithImport),
            nameof(AviSynthResizeFilterWithImport),
            nameof(CanInsertAviSynthResizeFilter),
            nameof(CanInsertVapourSynthResizeFilter),
            nameof(CanInsertFFmpegResizeFilter),
            nameof(CanInsertFFmpegUpscaleFilter),
            nameof(UpscaleTargetDisplay),
            nameof(SelectedResizeFilterDisplay),
            nameof(SelectedResizeFilter),
            nameof(VapourSynthResolutionPlaceboLoadCommand),
            nameof(AviSynthResolutionPlaceboLoadCommand));
    }

    private void NotifyCropFilterProperties()
    {
        NotifyProperties(
            nameof(CropTargetDisplay),
            nameof(HasCropFilter),
            nameof(FFmpegCropFilter),
            nameof(FFmpegCropFilterDisplay),
            nameof(VapourSynthCropFilter),
            nameof(AviSynthCropFilter),
            nameof(SelectedCropFilterDisplay),
            nameof(SelectedCropFilter),
            nameof(CropHorizontalMinimum),
            nameof(CropHorizontalMaximum),
            nameof(CropHorizontalMinValue),
            nameof(CropHorizontalMaxValue),
            nameof(CropVerticalMinimum),
            nameof(CropVerticalMaximum),
            nameof(CropVerticalMinValue),
            nameof(CropVerticalMaxValue),
            nameof(CropHorizontalTickLabels),
            nameof(CropVerticalTickLabels),
            nameof(CanInsertAviSynthCropFilter),
            nameof(CanInsertVapourSynthCropFilter),
            nameof(CanInsertFFmpegCropFilter));
    }

    private void NotifyScaleFilterProperties()
    {
        NotifyProperties(
            nameof(TargetDisplay),
            nameof(FFmpegResizeFilter),
            nameof(FFmpegResizeFilterDisplay),
            nameof(FFmpegFpsScaleFilter),
            nameof(FFmpegFpsColorScaleFilter),
            nameof(FFmpegFullChainFilter),
            nameof(FFmpegHqdn3dFullChainFilter),
            nameof(CanInsertAviSynthResizeFilter),
            nameof(CanInsertVapourSynthResizeFilter),
             nameof(CanInsertFFmpegResizeFilter),
             nameof(VapourSynthResizeFilter),
             nameof(AviSynthResizeFilter),
             nameof(VapourSynthResizeFilterWithImport),
             nameof(AviSynthResizeFilterWithImport),
             nameof(SelectedResizeFilterDisplay),
             nameof(SelectedResizeFilter));
    }

    // Avs/VpyPrefix becomes instance property to support dynamic fpsnum/fpsden
    // Avs/VpyPrefix2 is a guidance comment to keep
    #region Script text
    private string _baseAvsPrefix;
    public string AvsPrefix
    {
        get
        {
            if (IsConcatMode)
            {
                int fpsnum = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateNum : 0;
                int fpsden = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateDen : 0;
                string[] paths = GetDisplayConcatFilePaths();
                return paths.Length > 1
                    ? ScriptTemplate.BuildConcatAvsSourceHeader(paths, fpsnum, fpsden, AvsSourceFormat)
                    : string.Empty;
            }
            string sourceLine = _isFrameRateVariable && _avsEnableFpsParams && _frameRateNum > 0 && _frameRateDen > 0
                ? $"LWLibavVideoSource(\"video file path\", fpsnum={_frameRateNum}, fpsden={_frameRateDen})"
                : _baseAvsPrefix;
            return LsmashPluginPathProvider.WithAvsLoadPlugin(
                AppendSourceFormat(sourceLine, AvsSourceFormat));
        }
    }
    public static string AvsPrefix2 => FilterScribeModalLangProvider.Current["SrcScribe.AvsPrefix2"];
    private string _avsUserInput = "";
    public string AvsUserInput
    {
        get => _avsUserInput;
        set
        {
            if (SetProperty(ref _avsUserInput, value))
                OnFilterInputChanged();
        }
    }
    public static string AvsSuffix => FilterScribeModalLangProvider.Current["SrcScribe.AvsSuffix"];

    private string _baseVpyPrefix;
    public string VpyPrefix
    {
        get
        {
            if (IsConcatMode)
            {
                int fpsnum = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateNum : 0;
                int fpsden = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateDen : 0;
                string[] paths = GetDisplayConcatFilePaths();
                return paths.Length > 1
                    ? ScriptTemplate.BuildConcatVpySourceHeader(paths, fpsnum, fpsden, VpySourceFormat)
                    : string.Empty;
            }
            string sourcePrefix = _isFrameRateVariable && _vpyEnableFpsParams && _frameRateNum > 0 && _frameRateDen > 0
                ? $"import vapoursynth as vs\r\ncore = vs.core\r\nsrc = core.lsmas.LWLibavSource(source=r\"video file path\", fpsnum={_frameRateNum}, fpsden={_frameRateDen})"
                : _baseVpyPrefix;
            return LsmashPluginPathProvider.WithVpyLoadPlugin(
                AppendSourceFormat(sourcePrefix, VpySourceFormat));
        }
    }

    /// <summary>
    /// LSMASH output format for RGB sources, or null when no source-level conversion
    /// is needed. All RGB sources are decoded straight to YUV444 because the y4m pipe
    /// only carries YUV/Gray; the per-tab checkbox can opt out for RGB-only filters.
    /// </summary>
    private string? RgbYuv444SourceFormat =>
        FFProbePixelFormatRules.GetRgbYuv444SourceFormat(
            _sourceFormat,
            _sourceBitDepth);

    /// <summary>VapourSynth source format after applying the per-tab RGB→YUV checkbox.</summary>
    private string? VpySourceFormat => _vpyEnableRgbToYuv ? RgbYuv444SourceFormat : null;

    /// <summary>AviSynth source format after applying the per-tab RGB→YUV checkbox.</summary>
    private string? AvsSourceFormat => _avsEnableRgbToYuv ? RgbYuv444SourceFormat : null;

    private static string AppendSourceFormat(string sourceLine, string? sourceFormat)
    {
        if (string.IsNullOrWhiteSpace(sourceFormat)) return sourceLine;

        int closingParenthesis = sourceLine.LastIndexOf(')');
        return closingParenthesis < 0
            ? sourceLine
            : sourceLine.Insert(closingParenthesis, $", format=\"{sourceFormat}\"");
    }
    private string _vpyUserInput = "";
    public string VpyUserInput
    {
        get => _vpyUserInput;
        set
        {
            if (SetProperty(ref _vpyUserInput, value))
                OnFilterInputChanged();
        }
    }
    public static string VpyPrefix2 => FilterScribeModalLangProvider.Current["SrcScribe.VpyPrefix2"];
    public static string VpySuffix => FilterScribeModalLangProvider.Current["SrcScribe.VpySuffix"];
    public static FilterScribeModalLangProvider Lang => FilterScribeModalLangProvider.Current;
    #endregion

    #region Resolution scaling
    public bool HasSource => SourceWidth > 0 && SourceHeight > 0;

    private int _sourceWidth;
    public int SourceWidth
    {
        get => _sourceWidth;
        set
        {
            if (SetProperty(ref _sourceWidth, value))
            {
                NotifySourceDimensionProperties();
                RecomputeCrop();
                OnPropertyChanged(nameof(AviSynthAssRenderFilter));
                OnPropertyChanged(nameof(SelectedSubtitleFilterDisplay));
                RecomputeTarget();
                NotifyScaleFilterProperties();
            }
        }
    }

    private int _sourceHeight;
    public int SourceHeight
    {
        get => _sourceHeight;
        set
        {
            if (SetProperty(ref _sourceHeight, value))
            {
                NotifySourceDimensionProperties();
                RecomputeCrop();
                OnPropertyChanged(nameof(AviSynthAssRenderFilter));
                OnPropertyChanged(nameof(SelectedSubtitleFilterDisplay));
                RecomputeTarget();
                NotifyScaleFilterProperties();
            }
        }
    }

    private int ScaleSourceWidth => HasCropFilter ? CropWidth : SourceWidth;
    private int ScaleSourceHeight => HasCropFilter ? CropHeight : SourceHeight;

    public bool IsScaleApplicable => HasSource;

    // Crop() is the only filter here with four parameters, so its section belongs to the AviSynth tab.
    public bool IsCropSectionVisible => HasSource && IsAvsTabSelected;

    // Crop is the four AviSynth parameters (left, top, right, bottom), each one the number of
    // pixels removed from that edge. The sliders expose the kept rectangle instead: one min/max
    // pair per axis, pushing the opposite bound when the minimum remaining size is reached.
    private int _cropLeft;
    public int CropLeft
    {
        get => _cropLeft;
        set => CropHorizontalMinValue = value;
    }

    private int _cropTop;
    public int CropTop
    {
        get => _cropTop;
        set => CropVerticalMinValue = value;
    }

    private int _cropRight;
    public int CropRight
    {
        get => _cropRight;
        set => CropHorizontalMaxValue = HasSource ? SourceWidth - value : 0;
    }

    private int _cropBottom;
    public int CropBottom
    {
        get => _cropBottom;
        set => CropVerticalMaxValue = HasSource ? SourceHeight - value : 0;
    }

    public static int CropWidthMinimum => 120; // Arbitrary but small enough, if user needs lower, just edit manually in textbox
    public static int CropHeightMinimum => 120;  // Arbitrary but small enough
    public static int CropEdgeMinimum => 0;
    public int CropWidthStep => CropCalculator.GetWidthMod(_sourceFormat);
    public int CropHeightStep => CropCalculator.GetHeightMod(_sourceFormat, _sourceIsProgressive);

    public int CropHorizontalMinimum => CropEdgeMinimum;
    public int CropHorizontalMaximum => HasSource ? SourceWidth : 0;
    public int CropHorizontalMinimumGap => CropWidthMinimum;
    public int CropHorizontalStep => CropWidthStep;

    public int CropHorizontalMinValue
    {
        get => _cropLeft;
        set
        {
            int rightBoundary = HasSource ? SourceWidth - _cropRight : 0;
            int maxAllowed = Math.Max(CropEdgeMinimum, rightBoundary - CropWidthMinimum);
            int clamped = Math.Clamp(value, CropEdgeMinimum, maxAllowed);
            if (!SetProperty(ref _cropLeft, clamped, nameof(CropHorizontalMinValue))) return;
            OnPropertyChanged(nameof(CropLeft));
            OnCropBoundaryChanged();
        }
    }

    public int CropHorizontalMaxValue
    {
        get => HasSource ? SourceWidth - _cropRight : 0;
        set
        {
            int trackMax = HasSource ? SourceWidth : 0;
            int minAllowed = Math.Max(CropEdgeMinimum, _cropLeft + CropWidthMinimum);
            int clampedBoundary = Math.Clamp(value, Math.Min(minAllowed, trackMax), trackMax);
            int newRight = Math.Max(CropEdgeMinimum, trackMax - clampedBoundary);
            if (!SetProperty(ref _cropRight, newRight, nameof(CropHorizontalMaxValue))) return;
            OnPropertyChanged(nameof(CropRight));
            OnCropBoundaryChanged();
        }
    }

    public int CropVerticalMinimum => CropEdgeMinimum;
    public int CropVerticalMaximum => HasSource ? SourceHeight : 0;
    public int CropVerticalMinimumGap => CropHeightMinimum;
    public int CropVerticalStep => CropHeightStep;

    public int CropVerticalMinValue
    {
        get => _cropTop;
        set
        {
            int bottomBoundary = HasSource ? SourceHeight - _cropBottom : 0;
            int maxAllowed = Math.Max(CropEdgeMinimum, bottomBoundary - CropHeightMinimum);
            int clamped = Math.Clamp(value, CropEdgeMinimum, maxAllowed);
            if (!SetProperty(ref _cropTop, clamped, nameof(CropVerticalMinValue))) return;
            OnPropertyChanged(nameof(CropTop));
            OnCropBoundaryChanged();
        }
    }

    public int CropVerticalMaxValue
    {
        get => HasSource ? SourceHeight - _cropBottom : 0;
        set
        {
            int trackMax = HasSource ? SourceHeight : 0;
            int minAllowed = Math.Max(CropEdgeMinimum, _cropTop + CropHeightMinimum);
            int clampedBoundary = Math.Clamp(value, Math.Min(minAllowed, trackMax), trackMax);
            int newBottom = Math.Max(CropEdgeMinimum, trackMax - clampedBoundary);
            if (!SetProperty(ref _cropBottom, newBottom, nameof(CropVerticalMaxValue))) return;
            OnPropertyChanged(nameof(CropBottom));
            OnCropBoundaryChanged();
        }
    }

    private void OnCropBoundaryChanged()
    {
        OnPropertyChanged(nameof(CropWidth));
        OnPropertyChanged(nameof(CropHeight));
        NotifyCropFilterProperties();
        ScheduleCropRefresh();
    }

    // Reusing the same list instance keeps WPF from regenerating every tick-label container
    // when only the value changed; the range is what actually defines the labels.
    private (int Min, int Max, List<string> Labels)? _cropHorizontalTickLabelCache;
    private (int Min, int Max, List<string> Labels)? _cropVerticalTickLabelCache;

    public List<string> CropHorizontalTickLabels =>
        GetCachedTickLabels(ref _cropHorizontalTickLabelCache, CropHorizontalMinimum, CropHorizontalMaximum,
            static (min, max) => GenerateCropTickLabels(min, max, 5));

    public List<string> CropVerticalTickLabels =>
        GetCachedTickLabels(ref _cropVerticalTickLabelCache, CropVerticalMinimum, CropVerticalMaximum,
            static (min, max) => GenerateCropTickLabels(min, max, 5));

    public int CropWidth => HasSource ? SourceWidth - _cropLeft - _cropRight : 0;
    public int CropHeight => HasSource ? SourceHeight - _cropTop - _cropBottom : 0;

    // Only AviSynth Crop() takes all four parameters; the ffmpeg and VapourSynth rows are written
    // from the resulting size and keep their offsets at 0, so their sliders stay hidden.
    public bool IsCropEdgeApplicable => IsAvsTabSelected;

    public bool HasCropFilter => HasSource
        && (_cropLeft != 0 || _cropTop != 0 || _cropRight != 0 || _cropBottom != 0);

    public string CropTargetDisplay => !HasSource ? "--" : $"{CropWidth}x{CropHeight}";

    public string ScaleNotApplicableText =>
        !HasSource
            ? FilterScribeModalLangProvider.Current["SrcScribe.NoVidSrcWarning"]
            : string.Format(FilterScribeModalLangProvider.Current["SrcScribe.ScaleNotApplicable"], 16);

    private bool _isResolutionUpscale;
    public bool IsResolutionUpscale
    {
        get => _isResolutionUpscale;
        set
        {
            if (!SetProperty(ref _isResolutionUpscale, value)) return;
            ResetResolutionTarget();
            NotifyResolutionFilterProperties();
        }
    }

    public bool IsResolutionShrink => !IsResolutionUpscale;

    private bool _isResolutionAspectLocked = true;
    public bool IsResolutionAspectLocked
    {
        get => _isResolutionAspectLocked;
        set
        {
            if (!SetProperty(ref _isResolutionAspectLocked, value)) return;
            if (value) SetResolutionHeight(_resolutionHeight);
            NotifyResolutionFilterProperties();
        }
    }

    private int _resolutionWidth;
    public int ResolutionWidth
    {
        get => _resolutionWidth;
        set
        {
            int clamped = ResolutionScale.EnsureEven(Math.Clamp(value, ResolutionWidthMinimum, ResolutionWidthMaximum));
            if (!SetProperty(ref _resolutionWidth, clamped)) return;
            if (IsResolutionAspectLocked)
                SetResolutionHeightFromWidth(clamped);
            NotifyResolutionFilterProperties();
        }
    }

    private int _resolutionHeight;
    public int ResolutionHeight
    {
        get => _resolutionHeight;
        set => SetResolutionHeight(value);
    }

    private void SetResolutionHeight(int value)
    {
        int clamped = ResolutionScale.EnsureEven(Math.Clamp(value, ResolutionHeightMinimum, ResolutionHeightMaximum));
        if (!SetProperty(ref _resolutionHeight, clamped)) return;
        if (IsResolutionAspectLocked)
            SetResolutionWidthFromHeight(clamped);
        NotifyResolutionFilterProperties();
    }

    private void SetResolutionHeightFromWidth(int width)
    {
        if (!HasSource || ScaleSourceWidth <= 0) return;
        int height = ResolutionScale.EnsureValid((int)Math.Round(width * (double)ScaleSourceHeight / ScaleSourceWidth));
        SetProperty(ref _resolutionHeight, Math.Clamp(height, ResolutionHeightMinimum, ResolutionHeightMaximum), nameof(ResolutionHeight));
    }

    private void SetResolutionWidthFromHeight(int height)
    {
        if (!HasSource || ScaleSourceHeight <= 0) return;
        int width = ResolutionScale.EnsureValid((int)Math.Round(height * (double)ScaleSourceWidth / ScaleSourceHeight));
        SetProperty(ref _resolutionWidth, Math.Clamp(width, ResolutionWidthMinimum, ResolutionWidthMaximum), nameof(ResolutionWidth));
    }

    public int ResolutionWidthMinimum => ResolutionMinimum(ScaleSourceWidth);
    public int ResolutionWidthMaximum => ResolutionMaximum(ScaleSourceWidth);
    public int ResolutionHeightMinimum => ResolutionMinimum(ScaleSourceHeight);
    public int ResolutionHeightMaximum => ResolutionMaximum(ScaleSourceHeight);
    public int ResolutionStep => FFProbePixelFormatRules.GetResolutionScaleStep(_sourceFormat);

    public List<string> ResolutionWidthTickLabels =>
        GetCachedTickLabels(ref _resolutionWidthTickLabelCache, ResolutionWidthMinimum, ResolutionWidthMaximum,
            static (min, max) => ResolutionScale.GenerateHeightTickLabels(min, max, 5));
    public List<string> ResolutionHeightTickLabels =>
        GetCachedTickLabels(ref _resolutionHeightTickLabelCache, ResolutionHeightMinimum, ResolutionHeightMaximum,
            static (min, max) => ResolutionScale.GenerateHeightTickLabels(min, max, 5));

    private (int Min, int Max, List<string> Labels)? _resolutionWidthTickLabelCache;
    private (int Min, int Max, List<string> Labels)? _resolutionHeightTickLabelCache;

    /// <summary>
    /// Returns the same list instance while the range is unchanged so tick-label
    /// containers are not rebuilt on every value change.
    /// </summary>
    private static List<string> GetCachedTickLabels(
        ref (int Min, int Max, List<string> Labels)? cache,
        int min,
        int max,
        Func<int, int, List<string>> factory) =>
        GetCachedTickValues(ref cache, min, max, factory);

    private static List<T> GetCachedTickValues<T>(
        ref (int Min, int Max, List<T> Values)? cache,
        int min,
        int max,
        Func<int, int, List<T>> factory)
    {
        if (cache is { } cached && cached.Min == min && cached.Max == max)
            return cached.Values;

        List<T> values = factory(min, max);
        cache = (min, max, values);
        return values;
    }

    private int ResolutionMinimum(int sourceDimension) => IsResolutionUpscale
        ? ResolutionScale.EnsureValid(sourceDimension)
        : ResolutionScale.MinimumTargetHeight;

    private int ResolutionMaximum(int sourceDimension) => !HasSource
        ? ResolutionScale.MinimumTargetHeight
        : IsResolutionUpscale
            ? ResolutionScale.EnsureValid((int)Math.Min(int.MaxValue, (long)sourceDimension * 4))
            : ResolutionScale.EnsureValid(sourceDimension);

    public string ResolutionTargetDisplay => !HasSource ? "--" : $"{ResolutionWidth}x{ResolutionHeight}";
    public string UpscaleTargetDisplay => ResolutionTargetDisplay;

    private bool HasResolutionFilter => HasSource
        && (ResolutionWidth != ScaleSourceWidth || ResolutionHeight != ScaleSourceHeight);

    private bool HasScaleFilter => HasResolutionFilter;
    private bool HasUpscaleFilter => IsResolutionUpscale && HasResolutionFilter;
    public bool HasUpscaleOutput => HasUpscaleFilter;
    public int UpscaleTargetWidth => HasUpscaleFilter ? ResolutionWidth : 0;
    public int UpscaleTargetHeight => HasUpscaleFilter ? ResolutionHeight : 0;

    // These aliases keep the source reviser and existing filter-chain callers on the unified target.
    public int TargetWidth => ResolutionWidth;
    public int TargetHeight => ResolutionHeight;
    public string TargetDisplay => ResolutionTargetDisplay;

    private void ResetResolutionTarget()
    {
        int width = IsResolutionUpscale
            ? ResolutionWidthMinimum
            : ResolutionWidthMaximum;
        int height = IsResolutionUpscale
            ? ResolutionHeightMinimum
            : ResolutionHeightMaximum;

        _resolutionWidth = width;
        _resolutionHeight = height;
        if (IsResolutionAspectLocked && HasSource)
            SetResolutionWidthFromHeight(height);

        OnPropertyChanged(nameof(ResolutionWidth));
        OnPropertyChanged(nameof(ResolutionHeight));
        NotifyResolutionFilterProperties();
    }

    private FFProbeAspectRatio _sourceAspectRatio = FFProbeAspectRatioResolver.Resolve((string?)null);
    private string SourceDar => _sourceAspectRatio.Dar.ToString();
    private string SourceSar => _sourceAspectRatio.Sar.ToString();

    private bool HasFpsFilter => IsFrameRateApplicable;

    private bool HasSarRepairFilter => _hasSarRepairWarning();

    private bool HasColorSpaceFilter =>
        !_hasSourceValidationError()
        && _colorSpaceAnalysis.IsApplicable
        && !string.IsNullOrWhiteSpace(_colorSpaceAnalysis.FFmpegColorFilter);

    private bool RequiresManualColorSpacePeakNits =>
        _colorSpaceAnalysis.Strategy is ColorSpaceStrategy.HdrToSdr
            or ColorSpaceStrategy.HighHdrToSdr
            or ColorSpaceStrategy.HlgToSdr
            or ColorSpaceStrategy.DoviHdrToSdr;

    public string ColorSpacePeakNits
    {
        get => _colorSpacePeakNits;
        set
        {
            if (!SetProperty(ref _colorSpacePeakNits, value)) return;

            OnPropertyChanged(nameof(HasColorSpacePeakNits));
            RefreshColorSpaceFilters();
        }
    }

    public bool HasColorSpacePeakNits =>
        double.TryParse(ColorSpacePeakNits, NumberStyles.Float, CultureInfo.InvariantCulture, out double peakNits)
        && double.IsFinite(peakNits)
        && peakNits > 0;

    public bool IsColorSpacePeakNitsVisible => RequiresManualColorSpacePeakNits;

    private static bool RequiresColorSpacePeakNits(ColorSpaceStrategy strategy) =>
        strategy is ColorSpaceStrategy.HdrToSdr
            or ColorSpaceStrategy.HighHdrToSdr
            or ColorSpaceStrategy.HlgToSdr
            or ColorSpaceStrategy.DoviHdrToSdr;

    // public bool HasResizeAspectRatioLock => IsResolutionAspectLocked;

    private string? ResolutionFilterChain => HasResolutionFilter
        ? $"libplacebo=w={ResolutionWidth}:h={ResolutionHeight}{(IsResolutionAspectLocked
            ? ":force_original_aspect_ratio=decrease"
            : string.Empty)}:normalize_sar=true:upscaler=spline36:downscaler=spline36:antiringing=0.1"
        : null;

    private string? FpsFilterChain => HasFpsFilter ? $"fps={_frameRateNum}/{_frameRateDen}" : null;

    private string? SarRepairFilterChain => HasSarRepairFilter ? "libplacebo=reset_sar=1" : null;

    private string? ColorSpaceFilterChain => HasColorSpaceFilter
        ? GetColorSpaceStrategyFilterChain(_colorSpaceAnalysis.Strategy)
        : null;

    // The L / T / R / B sliders are AviSynth-only, so the other frame servers keep the 0:0 offsets
    // and only take the resulting size.
    private string? CropFilterChain => HasCropFilter ? $"crop={CropWidth}:{CropHeight}:0:0" : null;

    private bool IsColorSpaceStrategyShown(ColorSpaceStrategy strategy) =>
        !_hasSourceValidationError()
        && ColorSpaceConverter.IsStrategyApplicable(
            strategy,
            _colorSpaceAnalysis.ColorPrimaries,
            _colorSpaceAnalysis.ColorTransfer,
            _colorSpaceAnalysis.HasDolbyVision)
        && (!string.IsNullOrWhiteSpace(BuildColorSpaceStrategyFilterChain(strategy))
            || !string.IsNullOrWhiteSpace(ColorSpaceConverter.BuildVapourSynthFilter(
                strategy,
                _colorSpaceAnalysis.ColorTransfer))
            || IsUsableColorSpaceFilter(ColorSpaceConverter.BuildAviSynthFilter(
                strategy,
                _colorSpaceAnalysis.ColorTransfer,
                _colorSpaceAnalysis.ColorPrimaries,
                _colorSpaceAnalysis.ColorMatrix,
                _colorSpaceAnalysis.FrameRate)));

    private static bool IsUsableColorSpaceFilter(string? filter) =>
        !string.IsNullOrWhiteSpace(filter)
        && !filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal);

    // Every strategy that does not apply to the source, including an unreadable CSP, is hidden
    // instead of rendered as an N/A row: the heading hint names the source CSP so the section
    // never looks like the feature itself is missing.
    private bool IsColorSpaceRowVisible(ColorSpaceStrategy strategy) => IsColorSpaceStrategyShown(strategy);

    // VapourSynth has no Bt601 preset, so the narrow-gamut row only exists on the other tabs.
    public bool IsLowToHighColorFilterVisible =>
        IsAvsOrFFmpegTabSelected && IsColorSpaceRowVisible(ColorSpaceStrategy.LowToHigh);
    public bool IsHighToLowColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.HighToLow);
    public bool IsHdrToSdrColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.HdrToSdr);
    public bool IsHighHdrToLowSdrColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.HighHdrToSdr);
    public bool IsHlgToSdrColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.HlgToSdr);
    public bool IsDoviSdrTo709ColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.DoviSdrTo709);
    public bool IsDoviHdrToSdrColorFilterVisible => IsColorSpaceRowVisible(ColorSpaceStrategy.DoviHdrToSdr);

    /// <summary>
    /// Detected source CSP shown under the section heading: it tells the user which metadata
    /// drove the row list, so a hidden conversion never reads as a missing feature.
    /// </summary>
    public string ColorSpaceSourceHint =>
        $"{_colorSpaceAnalysis.StrategyDisplayName} · {ColorSpaceConverter.DescribeColorMeta(_colorSpaceAnalysis)}";

    public string FFmpegResizeFilter =>
        ResolutionFilterChain is string filter
            ? $"-filter:v \"{filter}\""
            : LangProviderBase.NAText;

    public string FFmpegResizeFilterDisplay =>
        ResolutionFilterChain ?? LangProviderBase.NAText;

    public string FFmpegCropFilter =>
        HasCropFilter
            ? BuildFFmpegFilterArgs(includeSwsFlags: true, includeCsp709Flags: false, CropFilterChain)
            : LangProviderBase.NAText;

    public string FFmpegCropFilterDisplay =>
        CropFilterChain ?? LangProviderBase.NAText;

    public string FFmpegFpsFilter =>
        HasFpsFilter
            ? BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: false, FpsFilterChain)
            : LangProviderBase.NAText;

    public string FFmpegFpsFilterDisplay =>
        FpsFilterChain ?? LangProviderBase.NAText;

    public string FFmpegSarRepairFilter =>
        HasSarRepairFilter
            ? "-filter:v \"libplacebo=reset_sar=1\""
            : LangProviderBase.NAText;

    public string FFmpegSarRepairFilterDisplay =>
        SarRepairFilterChain ?? LangProviderBase.NAText;

    public static string FFmpegDebandFilter =>
        "-filter:v \"libplacebo=deband=true:deband_iterations=3:deband_radius=8:deband_threshold=6\"";

    public static string FFmpegDebandFilterDisplay =>
        "libplacebo=deband=true:deband_iterations=3:deband_radius=8:deband_threshold=6";

    public string FFmpegRotateFilter =>
        RotateMode > 0
            ? $"-filter:v \"libplacebo=rotate={RotateMode}\""
            : LangProviderBase.NAText;

    public string FFmpegRotateFilterDisplay =>
        RotateMode > 0 ? $"libplacebo=rotate={RotateMode}" : LangProviderBase.NAText;

    public string AvsRotateFilter =>
        RotateMode switch
        {
            1 => "TurnRight()",
            2 => "Turn180()",
            3 => "TurnLeft()",
            _ => LangProviderBase.NAText
        };

    public string AvsRotateFilterDisplay => AvsRotateFilter;

    public string VpyRotateFilter =>
        RotateMode switch
        {
            1 => "src = core.std.FlipHorizontal(core.std.Transpose(src))",
            2 => "src = core.std.Turn180(src)",
            3 => "src = core.std.FlipVertical(core.std.Transpose(src))",
            _ => LangProviderBase.NAText
        };

    public string VpyRotateFilterDisplay => VpyRotateFilter;

    public string FFmpegUpscaleFilter => HasUpscaleFilter ? FFmpegResizeFilter : LangProviderBase.NAText;
    public string FFmpegUpscaleFilterDisplay => HasUpscaleFilter ? FFmpegResizeFilterDisplay : LangProviderBase.NAText;

    public string FFmpegFlipFilter
    {
        get
        {
            if (!HorizontalFlipEnabled && !VerticalFlipEnabled)
                return LangProviderBase.NAText;

            string chain = HorizontalFlipEnabled && VerticalFlipEnabled
                ? "hflip,vflip"
                : HorizontalFlipEnabled ? "hflip" : "vflip";
            return $"-filter:v \"{chain}\"";
        }
    }

    public string FFmpegFlipFilterDisplay =>
        !HorizontalFlipEnabled && !VerticalFlipEnabled
            ? LangProviderBase.NAText
            : HorizontalFlipEnabled && VerticalFlipEnabled
                ? "hflip,vflip"
                : HorizontalFlipEnabled ? "hflip" : "vflip";

    public static string AvsHFlipFilter => "FlipHorizontal()";
    public static string AvsVFlipFilter => "FlipVertical()";
    public static string VpyHFlipFilter => "src = core.std.FlipHorizontal(src)";
    public static string VpyVFlipFilter => "src = core.std.FlipVertical(src)";

    private void NotifyRotateFilterProperties()
    {
        NotifyProperties(
            nameof(IsRotate90),
            nameof(IsRotate180),
            nameof(IsRotate270),
            nameof(FFmpegRotateFilter),
            nameof(FFmpegRotateFilterDisplay),
            nameof(CanInsertFFmpegRotateFilter),
            nameof(AvsRotateFilter),
            nameof(AvsRotateFilterDisplay),
            nameof(CanInsertAvsRotateFilter),
            nameof(VpyRotateFilter),
            nameof(VpyRotateFilterDisplay),
            nameof(CanInsertVpyRotateFilter),
            nameof(SelectedRotateFilterDisplay),
            nameof(SelectedRotateFilter));
    }

    private void NotifyFlipFilterProperties()
    {
        NotifyProperties(
            nameof(FFmpegFlipFilter),
            nameof(FFmpegFlipFilterDisplay),
            nameof(CanInsertFFmpegFlipFilter));
    }

    public static bool DebandEnabled => true;

    private int _rotateMode;
    private int _freeRotateFineTick = FreeRotateFineTickDefault;
    private int _freeRotateCoarseTick = FreeRotateCoarseTickDefault;
    private bool _freeRotateNegative;
    private bool _freeRotateAutoPad;
    private string _freeRotateFillColor = "000000";
    public int RotateMode
    {
        get => _rotateMode;
        set
        {
            int clamped = Math.Clamp(value, 0, 3);
            if (SetProperty(ref _rotateMode, clamped))
                NotifyRotateFilterProperties();
        }
    }

    // Single-select rotation checkboxes in 90/180/270 order: checking one selects that
    // angle, clicking the checked one again clears rotation back to mode 0.
    public bool IsRotate90
    {
        get => RotateMode == 1;
        set
        {
            if (value) RotateMode = 1;
            else if (RotateMode == 1) RotateMode = 0;
        }
    }
    public bool IsRotate180
    {
        get => RotateMode == 2;
        set
        {
            if (value) RotateMode = 2;
            else if (RotateMode == 2) RotateMode = 0;
        }
    }
    public bool IsRotate270
    {
        get => RotateMode == 3;
        set
        {
            if (value) RotateMode = 3;
            else if (RotateMode == 3) RotateMode = 0;
        }
    }

    private bool _horizontalFlipEnabled;
    public bool HorizontalFlipEnabled
    {
        get => _horizontalFlipEnabled;
        set
        {
            if (SetProperty(ref _horizontalFlipEnabled, value))
                NotifyFlipFilterProperties();
        }
    }

    private bool _verticalFlipEnabled;
    public bool VerticalFlipEnabled
    {
        get => _verticalFlipEnabled;
        set
        {
            if (SetProperty(ref _verticalFlipEnabled, value))
                NotifyFlipFilterProperties();
        }
    }

    public bool CanInsertFFmpegRotateFilter => RotateMode > 0;
    public bool CanInsertFFmpegUpscaleFilter => HasUpscaleOutput;
    public bool CanInsertFFmpegFlipFilter => HorizontalFlipEnabled || VerticalFlipEnabled;

    public static string FreeRotateTitle => Lang.FreeRotate;
    public static string FreeRotateFineLabel => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateFineLabel"];
    public static string FreeRotateCoarseLabel => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateCoarseLabel"];
    public static string FreeRotateNegativeLabel => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateNegativeLabel"];
    public static string FreeRotateAutoPadLabel => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateAutoPadLabel"];
    public static string FreeRotateFillColorLabel => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateFillColorLabel"];
    public static string FreeRotateHint => FilterScribeModalLangProvider.Current["SrcScribe.FreeRotateHint"];

    private static readonly List<int> FreeRotateFineTickValues =
        GenerateTickValues(FreeRotateFineTickMinimum, FreeRotateFineTickMaximum, 5);
    private static readonly List<int> FreeRotateCoarseTickValues =
        [.. Enumerable.Range(FreeRotateCoarseTickMinimum, FreeRotateCoarseTickMaximum - FreeRotateCoarseTickMinimum + 1)];

    public static List<int> FreeRotateFineTickValuesList => FreeRotateFineTickValues;
    public static List<int> FreeRotateCoarseTickValuesList => FreeRotateCoarseTickValues;
    public static List<string> FreeRotateFineTickLabels =>
        GenerateScaledTickLabels(FreeRotateFineTickValues, FreeRotateFineScale);
    public static List<string> FreeRotateCoarseTickLabels =>
        [.. FreeRotateCoarseTickValues.Select(value => $"{FormatHundredths(value * FreeRotateCoarseStepHundredths)}°")];
    public static int FreeRotateFineTickCount => FreeRotateFineTickValues.Count;
    public static int FreeRotateCoarseTickCount => FreeRotateCoarseTickValues.Count;

    public static int FreeRotateFineMinimum => FreeRotateFineTickMinimum;
    public static int FreeRotateFineMaximum => FreeRotateFineTickMaximum;
    public static int FreeRotateCoarseMinimum => FreeRotateCoarseTickMinimum;
    public static int FreeRotateCoarseMaximum => FreeRotateCoarseTickMaximum;

    public int FreeRotateFineTick
    {
        get => _freeRotateFineTick;
        set
        {
            int clamped = Math.Clamp(value, FreeRotateFineTickMinimum, FreeRotateFineTickMaximum);
            if (!SetProperty(ref _freeRotateFineTick, clamped)) return;
            NotifyFreeRotateFilterProperties();
        }
    }

    public int FreeRotateCoarseTick
    {
        get => _freeRotateCoarseTick;
        set
        {
            int clamped = Math.Clamp(value, FreeRotateCoarseTickMinimum, FreeRotateCoarseTickMaximum);
            if (!SetProperty(ref _freeRotateCoarseTick, clamped)) return;
            NotifyFreeRotateFilterProperties();
        }
    }

    public bool FreeRotateNegative
    {
        get => _freeRotateNegative;
        set
        {
            if (!SetProperty(ref _freeRotateNegative, value)) return;
            NotifyFreeRotateFilterProperties();
        }
    }

    public bool FreeRotateAutoPad
    {
        get => _freeRotateAutoPad;
        set
        {
            if (!SetProperty(ref _freeRotateAutoPad, value)) return;
            NotifyFreeRotateFilterProperties();
        }
    }

    public string FreeRotateFillColor
    {
        get => _freeRotateFillColor;
        set
        {
            string normalized = NormalizeHexColor(value);
            if (!SetProperty(ref _freeRotateFillColor, normalized)) return;
            NotifyFreeRotateFilterProperties();
        }
    }

    public ObservableCollection<AppConfItem> FreeRotateSettingsListing { get; } = [];

    // FFmpeg needs a full 0xRRGGBB value; a partially typed value pads with trailing zeros.
    private string FreeRotateFillColorValue =>
        string.IsNullOrEmpty(_freeRotateFillColor) ? "000000" : _freeRotateFillColor.PadRight(6, '0');

    public string FreeRotateFineText => FormatTrimmedDecimal(_freeRotateFineTick * FreeRotateFineScale);
    public string FreeRotateCoarseText =>
        $"{FormatHundredths(_freeRotateCoarseTick * FreeRotateCoarseStepHundredths)}°";

    private int FreeRotateAngleHundredths =>
        (_freeRotateFineTick + _freeRotateCoarseTick * FreeRotateCoarseStepHundredths)
        * (_freeRotateNegative ? -1 : 1);

    public string FreeRotateAngleText => FormatHundredths(FreeRotateAngleHundredths);
    public string FFmpegFreeRotateFilter => $"-filter:v \"{FFmpegFreeRotateFilterDisplay}\"";
    public string FFmpegFreeRotateFilterDisplay
    {
        get
        {
            string filter = $"rotate={FreeRotateAngleText}*PI/180";
            string fillColor = $"fillcolor=0x{FreeRotateFillColorValue}";
            if (!_freeRotateAutoPad || !HasSource) return $"{filter}:{fillColor}";

            (int width, int height) = RotateGeometryM.ComputeFreeRotatePaddedSize(
                SourceWidth, SourceHeight, FreeRotateAngleHundredths);
            return $"{filter}:ow={width}:oh={height}:{fillColor}";
        }
    }
    public bool CanInsertFFmpegFreeRotateFilter => FreeRotateAngleHundredths != 0;

    // manyPlus.dll ships in both bitness plugin folders; its Turn() filter provides the
    // arbitrary-angle rotation that the FFmpeg tab gets from the native rotate filter.
    private static string ManyPlusPluginPath =>
        Path.Combine(
            Environment.Is64BitProcess
                ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
                : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins"),
            "manyPlus.dll");

    // VapourSynth counterpart of manyPlus.dll Turn(): vcm.dll Rotate() provides the same
    // arbitrary-angle rotation on the VapourSynth tab.
    private static string VcmPluginPath =>
        Path.Combine(
            Environment.Is64BitProcess
                ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
                : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins"),
            "vcm.dll");

    private (int R, int G, int B) FreeRotateFillColorRgb
    {
        get
        {
            string value = FreeRotateFillColorValue;
            return (
                Convert.ToInt32(value[..2], 16),
                Convert.ToInt32(value[2..4], 16),
                Convert.ToInt32(value[4..6], 16));
        }
    }

    // Same control set as the FFmpeg rotate row, different script structure: Turn() keeps the
    // canvas size and never pads by itself, so auto pad first grows the frame with AddBorders
    // using the same padded bounding box the FFmpeg ow/oh receives, filled with the background
    // color. Turn then only needs the angle and its interpolation quality.
    public string AvsFreeRotateFilter
    {
        get
        {
            if (FreeRotateAngleHundredths == 0)
                return LangProviderBase.NAText;

            List<string> lines = [$"LoadPlugin(\"{ManyPlusPluginPath}\")"];
            if (_freeRotateAutoPad && HasSource)
            {
                (int paddedWidth, int paddedHeight) = RotateGeometryM.ComputeFreeRotatePaddedSize(
                    SourceWidth, SourceHeight, FreeRotateAngleHundredths);
                int padLeft = (paddedWidth - SourceWidth) / 2;
                int padTop = (paddedHeight - SourceHeight) / 2;

                // Unfortunately, AddBorder requires even input only, even if both sides are padded with odd numbers
                padLeft = padLeft % 2 == 0 ? padLeft : padLeft + 1;
                padTop = padTop % 2 == 0 ? padTop : padTop + 1;

                lines.Add($"AddBorders({padLeft}, {padTop}, " +
                          $"{paddedWidth - SourceWidth - padLeft}, {paddedHeight - SourceHeight - padTop}, " +
                          $"color=${FreeRotateFillColorValue})");
            }

            // angle is +ve clockwise, the same convention as the FFmpeg rotate filter;
            // q=4 is Turn's highest interpolation quality.
            lines.Add($"Turn(angle={FreeRotateAngleText}, q=4)");
            return string.Join("\r\n", lines);
        }
    }

    public string AvsFreeRotateFilterDisplay => BuildPluginLoadDisplay(AvsFreeRotateFilter);
    public bool CanInsertAvsFreeRotateFilter => FreeRotateAngleHundredths != 0;

    // VapourSynth vcm.Rotate keeps the canvas size and fills uncovered pixels from its
    // background clip, so auto pad first grows the frame with AddBorders using the same
    // padded bounding box as the other tabs, then Rotate uses src itself as the background.
    public string VpyFreeRotateFilter
    {
        get
        {
            if (FreeRotateAngleHundredths == 0)
                return LangProviderBase.NAText;

            List<string> lines = [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")"];
            if (_freeRotateAutoPad && HasSource)
            {
                (int paddedWidth, int paddedHeight) = RotateGeometryM.ComputeFreeRotatePaddedSize(
                    SourceWidth, SourceHeight, FreeRotateAngleHundredths);
                int padLeft = (paddedWidth - SourceWidth) / 2;
                int padTop = (paddedHeight - SourceHeight) / 2;

                // VapourSynth AddBorders also requires even borders for chroma-subsampled clips.
                padLeft = padLeft % 2 == 0 ? padLeft : padLeft + 1;
                padTop = padTop % 2 == 0 ? padTop : padTop + 1;

                (int r, int g, int b) = FreeRotateFillColorRgb;
                lines.Add($"src = core.std.AddBorders(src, left={padLeft}, " +
                          $"right={paddedWidth - SourceWidth - padLeft}, top={padTop}, " +
                          $"bottom={paddedHeight - SourceHeight - padTop}, color=[{r}, {g}, {b}])");
            }

            // vcm.Rotate takes its background clip as the second argument; passing src matches
            // the other tabs' original-clip fallback when auto pad is off. Its positive angle
            // is counter-clockwise, so negate to keep the UI's positive-clockwise convention.
            lines.Add($"src = core.vcm.Rotate(src, src, {FormatHundredths(-FreeRotateAngleHundredths)}, intq=3)");
            return string.Join("\r\n", lines);
        }
    }

    public string VpyFreeRotateFilterDisplay => BuildPluginLoadDisplay(VpyFreeRotateFilter);
    public bool CanInsertVpyFreeRotateFilter => FreeRotateAngleHundredths != 0;

    private static string NormalizeHexColor(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        StringBuilder builder = new(6);
        foreach (char character in value)
        {
            if (builder.Length == 6) break;
            if (character is >= '0' and <= '9'
                or >= 'A' and <= 'F'
                or >= 'a' and <= 'f')
                builder.Append(char.ToUpperInvariant(character));
        }
        return builder.ToString();
    }

    private static string FormatHundredths(int hundredths)
    {
        int absolute = Math.Abs(hundredths);
        string sign = hundredths < 0 ? "-" : string.Empty;
        int whole = absolute / 100;
        int fraction = absolute % 100;
        if (fraction == 0) return $"{sign}{whole}";
        string fractionText = fraction.ToString("00", CultureInfo.InvariantCulture).TrimEnd('0');
        return $"{sign}{whole}.{fractionText}";
    }

    private void NotifyFreeRotateFilterProperties()
    {
        NotifyProperties(
            nameof(FreeRotateFineTick),
            nameof(FreeRotateCoarseTick),
            nameof(FreeRotateNegative),
            nameof(FreeRotateAutoPad),
            nameof(FreeRotateFillColor),
            nameof(FreeRotateFineText),
            nameof(FreeRotateCoarseText),
            nameof(FreeRotateAngleText),
            nameof(FFmpegFreeRotateFilter),
            nameof(FFmpegFreeRotateFilterDisplay),
            nameof(CanInsertFFmpegFreeRotateFilter),
            nameof(AvsFreeRotateFilter),
            nameof(AvsFreeRotateFilterDisplay),
            nameof(CanInsertAvsFreeRotateFilter),
            nameof(VpyFreeRotateFilter),
            nameof(VpyFreeRotateFilterDisplay),
            nameof(CanInsertVpyFreeRotateFilter));
    }

    // ---- manyPlus / vcm blur filters (plan: ManyPlus-Vcm-Filter-Plan.md) ----
    // Per-backend state wherever signatures diverge (Avs*/Vpy*). Script-only:
    // FFmpeg gets N/A via the Selected* dispatch. F2Q filters require a
    // source because x/y maxima are W/8 and H/8.
    public static string GBlurTitle => FilterScribeModalLangProvider.Current["SrcScribe.GBlurTitle"];
    public static string GBlurRadiusLabel => FilterScribeModalLangProvider.Current["SrcScribe.GBlurRadiusLabel"];
    public static string GBlurSdLabel => FilterScribeModalLangProvider.Current["SrcScribe.GBlurSdLabel"];
    public static string GBlurUPlaneLabel => FilterScribeModalLangProvider.Current["SrcScribe.GBlurUPlaneLabel"];
    public static string GBlurVPlaneLabel => FilterScribeModalLangProvider.Current["SrcScribe.GBlurVPlaneLabel"];
    public static string GBlurHint => FilterScribeModalLangProvider.Current["SrcScribe.GBlurHint"];
    public static string F2QBlurTitle => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurTitle"];
    public static string F2QBlurLinearLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurLinearLabel"];
    public static string F2QBlurFocusLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurFocusLabel"];
    public static string F2QBlurXLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurXLabel"];
    public static string F2QBlurYLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurYLabel"];
    public static string F2QBlurNegativeLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QBlurNegativeLabel"];
    public static string F2QSharpTitle => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpTitle"];
    public static string F2QSharpLinearLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpLinearLabel"];
    public static string F2QSharpFocusLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpFocusLabel"];
    public static string F2QSharpXLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpXLabel"];
    public static string F2QSharpYLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpYLabel"];
    public static string F2QSharpNegativeLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpNegativeLabel"];
    public static string F2QSharpWnLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpWnLabel"];
    public static string F2QSharpScaleLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpScaleLabel"];
    public static string F2QSharpScaleX1000Label => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpScaleX1000Label"];
    public static string F2QSharpFradLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpFradLabel"];
    public static string F2QSharpHamLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpHamLabel"];
    public static string F2QSharpUvLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpUvLabel"];
    public static string F2QSharpPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QSharpPlanesLabel"];
    public static string MorphTitle => FilterScribeModalLangProvider.Current["SrcScribe.MorphTitle"];
    public static string MorphOptLabel => FilterScribeModalLangProvider.Current["SrcScribe.MorphOptLabel"];
    public static string MorphStrLabel => FilterScribeModalLangProvider.Current["SrcScribe.MorphStrLabel"];
    public static string MorphIterLabel => FilterScribeModalLangProvider.Current["SrcScribe.MorphIterLabel"];
    public static string MorphIterEnabledLabel => FilterScribeModalLangProvider.Current["SrcScribe.MorphIterEnabledLabel"];
    public static string MorphHint => FilterScribeModalLangProvider.Current["SrcScribe.MorphHint"];

    private static List<string> GenerateRangeTickLabels(int min, int max) =>
        GenerateIntegerTickLabels(GenerateTickValues(min, max, 5));

    // GBlur
    private int _avsGBlurRad = 3, _avsGBlurSdTick = 15, _vpyGBlurKsize = 5, _vpyGBlurSdTick = 15;
    private bool _avsGBlurU, _avsGBlurV;
    public int AvsGBlurRad { get => _avsGBlurRad; set { if (SetProperty(ref _avsGBlurRad, Math.Clamp(value, 3, 32))) NotifyGBlurProperties(); } }
    public int AvsGBlurSdTick { get => _avsGBlurSdTick; set { if (SetProperty(ref _avsGBlurSdTick, Math.Clamp(value, 1, 30))) NotifyGBlurProperties(); } }
    public string AvsGBlurSdText => FormatHundredths(_avsGBlurSdTick * 10);
    public bool AvsGBlurU { get => _avsGBlurU; set { if (SetProperty(ref _avsGBlurU, value)) NotifyGBlurProperties(); } }
    public bool AvsGBlurV { get => _avsGBlurV; set { if (SetProperty(ref _avsGBlurV, value)) NotifyGBlurProperties(); } }
    public int VpyGBlurKsize { get => _vpyGBlurKsize; set { if (SetProperty(ref _vpyGBlurKsize, Math.Clamp(value, 3, 11))) NotifyGBlurProperties(); } }
    public int VpyGBlurSdTick { get => _vpyGBlurSdTick; set { if (SetProperty(ref _vpyGBlurSdTick, Math.Clamp(value, 1, 30))) NotifyGBlurProperties(); } }
    public string VpyGBlurSdText => FormatHundredths(_vpyGBlurSdTick * 10);
    public static List<string> GBlurSdTickLabels => GenerateScaledTickLabels(GenerateTickValues(1, 30, 5), 0.1);
    // Paired raw tick values: without them the labels ("0.1", "0.8", …) are
    // positioned by parsing their leading number on the 1–30 range, i.e. all
    // squeezed at the left end.
    public static List<int> GBlurSdTickValues => GenerateTickValues(1, 30, 5);
    public static List<string> AvsGBlurRadTickLabels => GenerateRangeTickLabels(3, 32);
    public static List<string> VpyGBlurKsizeTickLabels => GenerateRangeTickLabels(3, 11);
    public bool ShowVpyGBlurHint => _vpyGBlurKsize >= 9 && _vpyGBlurSdTick < 10;
    public string VpyGBlurHintText => ShowVpyGBlurHint ? GBlurHint : string.Empty;
    public string AvsGBlurFilter => string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"GBlur(rad={_avsGBlurRad}, sd={AvsGBlurSdText}, u={_avsGBlurU.ToString().ToLowerInvariant()}, v={_avsGBlurV.ToString().ToLowerInvariant()})"]);
    public string AvsGBlurFilterDisplay => BuildPluginLoadDisplay(AvsGBlurFilter);
    public string VpyGBlurFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.GBlur(src, ksize={_vpyGBlurKsize}, sd={VpyGBlurSdText})"]);
    public string VpyGBlurFilterDisplay => BuildPluginLoadDisplay(VpyGBlurFilter);
    private void NotifyGBlurProperties() => NotifyProperties(
        nameof(AvsGBlurRad), nameof(AvsGBlurSdTick), nameof(AvsGBlurSdText),
        nameof(AvsGBlurU), nameof(AvsGBlurV), nameof(VpyGBlurKsize),
        nameof(VpyGBlurSdTick), nameof(VpyGBlurSdText), nameof(ShowVpyGBlurHint),
        nameof(VpyGBlurHintText), nameof(AvsGBlurFilter), nameof(AvsGBlurFilterDisplay),
        nameof(VpyGBlurFilter), nameof(VpyGBlurFilterDisplay),
        nameof(SelectedGBlurFilter), nameof(SelectedGBlurFilterDisplay));

    // F2QBlur: single-select Linear/Focus (mirrors IsRotate90 pattern), y as
    // magnitude + Negative sign flip. Circular/focus requires x >= 1.
    private bool _avsF2QBlurLinear = true, _vpyF2QBlurLinear = true;
    private int _avsF2QBlurX = 6, _avsF2QBlurYMag = 2, _vpyF2QBlurX = 2, _vpyF2QBlurYMag = 2;
    private bool _avsF2QBlurYNegative, _vpyF2QBlurYNegative;
    public int F2QBlurXMaximum => HasSource ? Math.Max(1, SourceWidth / 8) : 8;
    public int F2QBlurYMaximum => HasSource ? Math.Max(1, SourceHeight / 8) : 8;
    public List<string> AvsF2QBlurXTickLabels => GenerateRangeTickLabels(_avsF2QBlurLinear ? 0 : 1, F2QBlurXMaximum);
    public List<string> AvsF2QBlurYTickLabels => GenerateRangeTickLabels(0, F2QBlurYMaximum);
    public List<string> VpyF2QBlurXTickLabels => GenerateRangeTickLabels(_vpyF2QBlurLinear ? 0 : 1, F2QBlurXMaximum);
    public List<string> VpyF2QBlurYTickLabels => GenerateRangeTickLabels(0, F2QBlurYMaximum);
    private void SetF2QBlurLinear(bool avs, bool linear)
    {
        bool cur = avs ? _avsF2QBlurLinear : _vpyF2QBlurLinear;
        if (cur == linear) return;
        if (avs) { _avsF2QBlurLinear = linear; if (!linear && _avsF2QBlurX < 1) _avsF2QBlurX = 1; }
        else { _vpyF2QBlurLinear = linear; if (!linear && _vpyF2QBlurX < 1) _vpyF2QBlurX = 1; }
        NotifyF2QBlurProperties();
    }
    public bool IsAvsF2QBlurLinear { get => _avsF2QBlurLinear; set => SetF2QBlurLinear(true, value); }
    public bool IsAvsF2QBlurFocus { get => !_avsF2QBlurLinear; set { if (value) SetF2QBlurLinear(true, false); else if (!_avsF2QBlurLinear) SetF2QBlurLinear(true, true); } }
    public bool IsVpyF2QBlurLinear { get => _vpyF2QBlurLinear; set => SetF2QBlurLinear(false, value); }
    public bool IsVpyF2QBlurFocus { get => !_vpyF2QBlurLinear; set { if (value) SetF2QBlurLinear(false, false); else if (!_vpyF2QBlurLinear) SetF2QBlurLinear(false, true); } }
    public int AvsF2QBlurX { get => _avsF2QBlurX; set { if (SetProperty(ref _avsF2QBlurX, Math.Clamp(value, _avsF2QBlurLinear ? 0 : 1, F2QBlurXMaximum))) NotifyF2QBlurProperties(); } }
    public int AvsF2QBlurYMag { get => _avsF2QBlurYMag; set { if (SetProperty(ref _avsF2QBlurYMag, Math.Clamp(value, 0, F2QBlurYMaximum))) NotifyF2QBlurProperties(); } }
    public bool AvsF2QBlurYNegative { get => _avsF2QBlurYNegative; set { if (SetProperty(ref _avsF2QBlurYNegative, value)) NotifyF2QBlurProperties(); } }
    public int VpyF2QBlurX { get => _vpyF2QBlurX; set { if (SetProperty(ref _vpyF2QBlurX, Math.Clamp(value, _vpyF2QBlurLinear ? 0 : 1, F2QBlurXMaximum))) NotifyF2QBlurProperties(); } }
    public int VpyF2QBlurYMag { get => _vpyF2QBlurYMag; set { if (SetProperty(ref _vpyF2QBlurYMag, Math.Clamp(value, 0, F2QBlurYMaximum))) NotifyF2QBlurProperties(); } }
    public bool VpyF2QBlurYNegative { get => _vpyF2QBlurYNegative; set { if (SetProperty(ref _vpyF2QBlurYNegative, value)) NotifyF2QBlurProperties(); } }
    private int AvsF2QBlurY => _avsF2QBlurYNegative ? -_avsF2QBlurYMag : _avsF2QBlurYMag;
    private int VpyF2QBlurY => _vpyF2QBlurYNegative ? -_vpyF2QBlurYMag : _vpyF2QBlurYMag;
    public string AvsF2QBlurFilter
    {
        get
        {
            if (!HasSource || (_avsF2QBlurX == 0 && AvsF2QBlurY == 0)) return LangProviderBase.NAText;
            return string.Join("\r\n", [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
                "AssumeFrameBased().SeparateFields()",
                $"F2QBlur(psf={(_avsF2QBlurLinear ? "\"line\"" : "\"focus\"")}, x={_avsF2QBlurX}, y={AvsF2QBlurY})"]);
        }
    }
    public string AvsF2QBlurFilterDisplay => BuildPluginLoadDisplay(AvsF2QBlurFilter);
    public string VpyF2QBlurFilter
    {
        get
        {
            if (!HasSource || (_vpyF2QBlurX == 0 && VpyF2QBlurY == 0)) return LangProviderBase.NAText;
            return string.Join("\r\n", [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
                $"src = core.vcm.F2QBlur(src, line={(_vpyF2QBlurLinear ? 1 : 0)}, x={_vpyF2QBlurX}, y={VpyF2QBlurY})"]);
        }
    }
    public string VpyF2QBlurFilterDisplay => BuildPluginLoadDisplay(VpyF2QBlurFilter);
    private void NotifyF2QBlurProperties() => NotifyProperties(
        nameof(IsAvsF2QBlurLinear), nameof(IsAvsF2QBlurFocus), nameof(IsVpyF2QBlurLinear),
        nameof(IsVpyF2QBlurFocus), nameof(AvsF2QBlurX), nameof(AvsF2QBlurYMag),
        nameof(AvsF2QBlurYNegative), nameof(VpyF2QBlurX), nameof(VpyF2QBlurYMag),
        nameof(VpyF2QBlurYNegative), nameof(F2QBlurXMaximum), nameof(F2QBlurYMaximum),
        nameof(AvsF2QBlurXTickLabels), nameof(AvsF2QBlurYTickLabels),
        nameof(VpyF2QBlurXTickLabels), nameof(VpyF2QBlurYTickLabels),
        nameof(AvsF2QBlurFilter), nameof(AvsF2QBlurFilterDisplay),
        nameof(VpyF2QBlurFilter), nameof(VpyF2QBlurFilterDisplay),
        nameof(SelectedF2QBlurFilter), nameof(SelectedF2QBlurFilterDisplay));

    // F2QSharp: same Linear/Focus + magnitude/negative y pattern as F2QBlur.
    private bool _avsF2QSharpLinear = true, _vpyF2QSharpLinear;
    private int _avsF2QSharpWnTick = 5, _vpyF2QSharpWnTick = 5;
    private int _avsF2QSharpX = 6, _avsF2QSharpYMag = 2, _vpyF2QSharpX = 2, _vpyF2QSharpYMag = 2;
    private bool _avsF2QSharpYNegative, _vpyF2QSharpYNegative;
    public int F2QSharpXMaximum => HasSource ? Math.Max(1, SourceWidth / 8) : 8;
    public int F2QSharpYMaximum => HasSource ? Math.Max(1, SourceHeight / 8) : 8;
    public List<string> AvsF2QSharpXTickLabels => GenerateRangeTickLabels(_avsF2QSharpLinear ? 0 : 1, F2QSharpXMaximum);
    public List<string> AvsF2QSharpYTickLabels => GenerateRangeTickLabels(0, F2QSharpYMaximum);
    public List<string> VpyF2QSharpXTickLabels => GenerateRangeTickLabels(_vpyF2QSharpLinear ? 0 : 1, F2QSharpXMaximum);
    public List<string> VpyF2QSharpYTickLabels => GenerateRangeTickLabels(0, F2QSharpYMaximum);
    public static List<string> F2QSharpWnTickLabels => GenerateScaledTickLabels(GenerateTickValues(1, 99, 5), 0.01);
    // Same squeeze bug as GBlur sd: scaled labels ("0.01", "0.26", …) need
    // their raw tick values to be positioned on the 1–99 range.
    public static List<int> F2QSharpWnTickValues => GenerateTickValues(1, 99, 5);
    public static List<string> F2QSharpScaleTickLabels => GenerateIntegerTickLabels(GenerateTickValues(1, 100, 5));
    public static List<string> F2QSharpFradTickLabels => GenerateRangeTickLabels(10, 50);
    private void SetF2QSharpLinear(bool avs, bool linear)
    {
        bool cur = avs ? _avsF2QSharpLinear : _vpyF2QSharpLinear;
        if (cur == linear) return;
        if (avs) { _avsF2QSharpLinear = linear; if (!linear && _avsF2QSharpX < 1) _avsF2QSharpX = 1; }
        else { _vpyF2QSharpLinear = linear; if (!linear && _vpyF2QSharpX < 1) _vpyF2QSharpX = 1; }
        NotifyF2QSharpProperties();
    }
    public bool IsAvsF2QSharpLinear { get => _avsF2QSharpLinear; set => SetF2QSharpLinear(true, value); }
    public bool IsAvsF2QSharpFocus { get => !_avsF2QSharpLinear; set { if (value) SetF2QSharpLinear(true, false); else if (!_avsF2QSharpLinear) SetF2QSharpLinear(true, true); } }
    public bool IsVpyF2QSharpLinear { get => _vpyF2QSharpLinear; set => SetF2QSharpLinear(false, value); }
    public bool IsVpyF2QSharpFocus { get => !_vpyF2QSharpLinear; set { if (value) SetF2QSharpLinear(false, false); else if (!_vpyF2QSharpLinear) SetF2QSharpLinear(false, true); } }
    public int AvsF2QSharpWnTick { get => _avsF2QSharpWnTick; set { if (SetProperty(ref _avsF2QSharpWnTick, Math.Clamp(value, 1, 99))) NotifyF2QSharpProperties(); } }
    public int VpyF2QSharpWnTick { get => _vpyF2QSharpWnTick; set { if (SetProperty(ref _vpyF2QSharpWnTick, Math.Clamp(value, 1, 99))) NotifyF2QSharpProperties(); } }
    public string AvsF2QSharpWnText => FormatHundredths(_avsF2QSharpWnTick);
    public string VpyF2QSharpWnText => FormatHundredths(_vpyF2QSharpWnTick);
    public int AvsF2QSharpX { get => _avsF2QSharpX; set { if (SetProperty(ref _avsF2QSharpX, Math.Clamp(value, _avsF2QSharpLinear ? 0 : 1, F2QSharpXMaximum))) NotifyF2QSharpProperties(); } }
    public int AvsF2QSharpYMag { get => _avsF2QSharpYMag; set { if (SetProperty(ref _avsF2QSharpYMag, Math.Clamp(value, 0, F2QSharpYMaximum))) NotifyF2QSharpProperties(); } }
    public bool AvsF2QSharpYNegative { get => _avsF2QSharpYNegative; set { if (SetProperty(ref _avsF2QSharpYNegative, value)) NotifyF2QSharpProperties(); } }
    public int VpyF2QSharpX { get => _vpyF2QSharpX; set { if (SetProperty(ref _vpyF2QSharpX, Math.Clamp(value, _vpyF2QSharpLinear ? 0 : 1, F2QSharpXMaximum))) NotifyF2QSharpProperties(); } }
    public int VpyF2QSharpYMag { get => _vpyF2QSharpYMag; set { if (SetProperty(ref _vpyF2QSharpYMag, Math.Clamp(value, 0, F2QSharpYMaximum))) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpYNegative { get => _vpyF2QSharpYNegative; set { if (SetProperty(ref _vpyF2QSharpYNegative, value)) NotifyF2QSharpProperties(); } }
    private int AvsF2QSharpY => _avsF2QSharpYNegative ? -_avsF2QSharpYMag : _avsF2QSharpYMag;
    private int VpyF2QSharpY => _vpyF2QSharpYNegative ? -_vpyF2QSharpYMag : _vpyF2QSharpYMag;

    // F2QSharp (cont.): scale as integer 1..100 + x1000 toggle (values <1 or
    // >100000 not offered); frad 10..50; VCM ham doubles as the optional-slider
    // toggle revealing frad; VCM planes rgb/yuv, >=1 enabled per row.
    private int _avsF2QSharpScaleTick = 1, _vpyF2QSharpScaleTick = 1;
    private bool _avsF2QSharpScaleX1000, _vpyF2QSharpScaleX1000;
    private int _avsF2QSharpFrad = 30, _vpyF2QSharpFrad = 30;
    private bool _avsF2QSharpHam = true, _vpyF2QSharpHam, _avsF2QSharpUv;
    // Merged plane control: one selection drives both rgb and yuv arrays
    // (the input format decides which one the plugin reads).
    private bool _vpyF2QSharpPlane0 = true, _vpyF2QSharpPlane1 = true, _vpyF2QSharpPlane2 = true;
    public int AvsF2QSharpScaleTick { get => _avsF2QSharpScaleTick; set { if (SetProperty(ref _avsF2QSharpScaleTick, Math.Clamp(value, 1, 100))) NotifyF2QSharpProperties(); } }
    public int VpyF2QSharpScaleTick { get => _vpyF2QSharpScaleTick; set { if (SetProperty(ref _vpyF2QSharpScaleTick, Math.Clamp(value, 1, 100))) NotifyF2QSharpProperties(); } }
    public bool AvsF2QSharpScaleX1000 { get => _avsF2QSharpScaleX1000; set { if (SetProperty(ref _avsF2QSharpScaleX1000, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpScaleX1000 { get => _vpyF2QSharpScaleX1000; set { if (SetProperty(ref _vpyF2QSharpScaleX1000, value)) NotifyF2QSharpProperties(); } }
    public string AvsF2QSharpScaleText => (_avsF2QSharpScaleTick * (_avsF2QSharpScaleX1000 ? 1000 : 1)).ToString(CultureInfo.InvariantCulture);
    public string VpyF2QSharpScaleText => (_vpyF2QSharpScaleTick * (_vpyF2QSharpScaleX1000 ? 1000 : 1)).ToString(CultureInfo.InvariantCulture);
    public int AvsF2QSharpFrad { get => _avsF2QSharpFrad; set { if (SetProperty(ref _avsF2QSharpFrad, Math.Clamp(value, 10, 50))) NotifyF2QSharpProperties(); } }
    public int VpyF2QSharpFrad { get => _vpyF2QSharpFrad; set { if (SetProperty(ref _vpyF2QSharpFrad, Math.Clamp(value, 10, 50))) NotifyF2QSharpProperties(); } }
    public bool AvsF2QSharpHam { get => _avsF2QSharpHam; set { if (SetProperty(ref _avsF2QSharpHam, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpHam { get => _vpyF2QSharpHam; set { if (SetProperty(ref _vpyF2QSharpHam, value)) NotifyF2QSharpProperties(); } }
    public bool AvsF2QSharpUv { get => _avsF2QSharpUv; set { if (SetProperty(ref _avsF2QSharpUv, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpPlane0 { get => _vpyF2QSharpPlane0; set { if (SetProperty(ref _vpyF2QSharpPlane0, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpPlane1 { get => _vpyF2QSharpPlane1; set { if (SetProperty(ref _vpyF2QSharpPlane1, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpPlane2 { get => _vpyF2QSharpPlane2; set { if (SetProperty(ref _vpyF2QSharpPlane2, value)) NotifyF2QSharpProperties(); } }
    public bool VpyF2QSharpHasPlane => _vpyF2QSharpPlane0 || _vpyF2QSharpPlane1 || _vpyF2QSharpPlane2;
    public string AvsF2QSharpFilter
    {
        get
        {
            if (!HasSource || (_avsF2QSharpX == 0 && AvsF2QSharpY == 0)) return LangProviderBase.NAText;
            return string.Join("\r\n", [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
                "AssumeFrameBased().SeparateFields()",
                $"F2QSharp(psf={(_avsF2QSharpLinear ? "\"line\"" : "\"focus\"")}, wn={AvsF2QSharpWnText}, x={_avsF2QSharpX}, y={AvsF2QSharpY}, scale={AvsF2QSharpScaleText}, frad={_avsF2QSharpFrad}, ham={_avsF2QSharpHam.ToString().ToLowerInvariant()}, uv={_avsF2QSharpUv.ToString().ToLowerInvariant()})"]);
        }
    }
    public string AvsF2QSharpFilterDisplay => BuildPluginLoadDisplay(AvsF2QSharpFilter);
    public string VpyF2QSharpFilter
    {
        get
        {
            if (!HasSource || (_vpyF2QSharpX == 0 && VpyF2QSharpY == 0)
                || !VpyF2QSharpHasPlane) return LangProviderBase.NAText;
            string planes = $"[{(_vpyF2QSharpPlane0 ? 1 : 0)}, {(_vpyF2QSharpPlane1 ? 1 : 0)}, {(_vpyF2QSharpPlane2 ? 1 : 0)}]";
            string rgb = $"rgb={planes}";
            string yuv = $"yuv={planes}";
            string fradPart = _vpyF2QSharpHam ? $", frad={_vpyF2QSharpFrad}" : string.Empty;
            return string.Join("\r\n", [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
                $"src = core.vcm.F2QSharp(src, line={(_vpyF2QSharpLinear ? 1 : 0)}, wn={VpyF2QSharpWnText}, x={_vpyF2QSharpX}, y={VpyF2QSharpY}, scale={VpyF2QSharpScaleText}, ham={(_vpyF2QSharpHam ? 1 : 0)}{fradPart}, {rgb}, {yuv})"]);
        }
    }
    public string VpyF2QSharpFilterDisplay => BuildPluginLoadDisplay(VpyF2QSharpFilter);
    private void NotifyF2QSharpProperties() => NotifyProperties(
        nameof(IsAvsF2QSharpLinear), nameof(IsAvsF2QSharpFocus), nameof(IsVpyF2QSharpLinear),
        nameof(IsVpyF2QSharpFocus), nameof(AvsF2QSharpWnTick), nameof(VpyF2QSharpWnTick),
        nameof(AvsF2QSharpWnText), nameof(VpyF2QSharpWnText), nameof(AvsF2QSharpX),
        nameof(AvsF2QSharpYMag), nameof(AvsF2QSharpYNegative), nameof(VpyF2QSharpX),
        nameof(VpyF2QSharpYMag), nameof(VpyF2QSharpYNegative), nameof(F2QSharpXMaximum),
        nameof(F2QSharpYMaximum), nameof(AvsF2QSharpXTickLabels), nameof(AvsF2QSharpYTickLabels),
        nameof(VpyF2QSharpXTickLabels), nameof(VpyF2QSharpYTickLabels),
        nameof(AvsF2QSharpScaleTick), nameof(VpyF2QSharpScaleTick),
        nameof(AvsF2QSharpScaleX1000), nameof(VpyF2QSharpScaleX1000),
        nameof(AvsF2QSharpScaleText), nameof(VpyF2QSharpScaleText),
        nameof(AvsF2QSharpFrad), nameof(VpyF2QSharpFrad), nameof(AvsF2QSharpHam),
        nameof(VpyF2QSharpHam), nameof(AvsF2QSharpUv), nameof(VpyF2QSharpPlane0),
        nameof(VpyF2QSharpPlane1), nameof(VpyF2QSharpPlane2), nameof(VpyF2QSharpHasPlane),
        nameof(AvsF2QSharpFilter),
        nameof(AvsF2QSharpFilterDisplay), nameof(VpyF2QSharpFilter),
        nameof(VpyF2QSharpFilterDisplay), nameof(SelectedF2QSharpFilter),
        nameof(SelectedF2QSharpFilterDisplay));

    // Morph (AVS only): opt/str as integer sliders with ValueText = name;
    // iter via optional slider, only applicable for dilate/erode.
    private int _morphOpt, _morphStr, _morphIter = 1;
    private bool _morphIterEnabled;
    public static List<string> MorphOptNames => ["dilate", "erode", "open", "close", "median"];
    public static List<string> MorphStrNames => ["square", "plus", "x", "y", "z", "H", "-", "l", "l45", "l135"];
    // Name labels parse to 0 without paired values, so every tick would sit
    // at the left end; pair them with the slider values instead.
    public static List<int> MorphOptTickValues => [.. Enumerable.Range(0, 5)];
    public static List<int> MorphStrTickValues => [.. Enumerable.Range(0, 10)];
    public static List<string> MorphIterTickLabels => ["1", "2", "3", "4", "5", "6"];
    public static List<int> MorphIterTickValues => [.. Enumerable.Range(1, 6)];
    public int MorphOpt { get => _morphOpt; set { if (SetProperty(ref _morphOpt, Math.Clamp(value, 0, 4))) NotifyMorphProperties(); } }
    public int MorphStr { get => _morphStr; set { if (SetProperty(ref _morphStr, Math.Clamp(value, 0, 9))) NotifyMorphProperties(); } }
    public int MorphIter { get => _morphIter; set { if (SetProperty(ref _morphIter, Math.Clamp(value, 1, 6))) NotifyMorphProperties(); } }
    public bool MorphIterEnabled { get => _morphIterEnabled; set { if (SetProperty(ref _morphIterEnabled, value)) NotifyMorphProperties(); } }
    public bool IsMorphIterApplicable => _morphOpt is 0 or 1;
    public string MorphOptText => MorphOptNames[_morphOpt];
    public string MorphStrText => MorphStrNames[_morphStr];
    public string AvsMorphFilter
    {
        get
        {
            string iterPart = _morphIterEnabled && IsMorphIterApplicable ? $", iter={_morphIter}" : string.Empty;
            return string.Join("\r\n", [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
                $"Morph(opt=\"{MorphOptText}\"{iterPart}, str=\"{MorphStrText}\")"]);
        }
    }
    public string AvsMorphFilterDisplay => BuildPluginLoadDisplay(AvsMorphFilter);
    private void NotifyMorphProperties() => NotifyProperties(
        nameof(MorphOpt), nameof(MorphStr), nameof(MorphIter), nameof(MorphIterEnabled),
        nameof(IsMorphIterApplicable), nameof(MorphOptText), nameof(MorphStrText),
        nameof(AvsMorphFilter), nameof(AvsMorphFilterDisplay),
        nameof(SelectedMorphFilter), nameof(SelectedMorphFilterDisplay));

    // ---- Frequency-domain denoise (plan: ManyPlus-Vcm-Filter-Plan.md) ----
    // F1QClean (both), F1QLimit / F2QLimit (VCM only, single frequency group
    // only). Script-only via the Selected* dispatch. AVS F1QClean is
    // option=0 only and preceded by AssumeFrameBased().SeparateFields().
    public static string F1QCleanTitle => FilterScribeModalLangProvider.Current["SrcScribe.F1QCleanTitle"];
    public static string F1QCleanSpanLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QCleanSpanLabel"];
    public static string F1QCleanFromLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QCleanFromLabel"];
    public static string F1QCleanUptoLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QCleanUptoLabel"];
    public static string F1QLimitTitle => FilterScribeModalLangProvider.Current["SrcScribe.F1QLimitTitle"];
    public static string F1QLimitSpanLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QLimitSpanLabel"];
    public static string F1QLimitLimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QLimitLimitLabel"];
    public static string F1QLimitFreqsLabel => FilterScribeModalLangProvider.Current["SrcScribe.F1QLimitFreqsLabel"];
    public static string F2QLimitTitle => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitTitle"];
    public static string F2QLimitGridLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitGridLabel"];
    public static string F2QLimitInnerLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitInnerLabel"];
    public static string F2QLimitWarnLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitWarnLabel"];
    public static string F2QLimitWarnAcceptAllLabel => FilterScribeModalLangProvider.Current.All;
    public static string F2QLimitWarnOriginLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitWarnOriginLabel"];
    public static string F2QLimitWarnAxesLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitWarnAxesLabel"];
    public static string F2QLimitHorizontalLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitHorizontalLabel"];
    public static string F2QLimitVerticalLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitVerticalLabel"];
    public static string F2QLimitLimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.F2QLimitLimitLabel"];

    private static int SnapToOdd(int value, int min, int max)
    {
        value = Math.Clamp(value, min, max);
        if (value % 2 == 0)
            value = value + 1 <= max ? value + 1 : value - 1;
        return value;
    }

    public static List<string> F1QCleanRangeTickLabels => GenerateRangeTickLabels(0, 512);
    // manyPlus uses the half scale (Nyquist 256), unlike VCM's full 0..512.
    public static List<string> AvsF1QCleanRangeTickLabels => GenerateRangeTickLabels(0, 256);
    public static List<string> AvsF1QCleanSpanTickLabels => GenerateRangeTickLabels(5, 49);
    // Odd-only spans (Step 2 from 3): tick values must stay odd, so they are
    // spaced by 12 instead of the naive 5-point spread (3, 18, 33, …).
    public static List<int> OddSpanTickValues => [3, 15, 27, 39, 51, 63];
    public static List<string> OddSpanTickLabels => GenerateIntegerTickLabels(OddSpanTickValues);

    // F1QClean (AVS): half scale 0..256 — span 5..49; from in
    // span/2+1 .. 256-span/2-span (so upto >= from+span stays feasible),
    // upto in from+span .. 256-span/2. Track 0..256 with
    // MinimumGap = span (dragging pushes the other thumb); setters
    // clamp against the driver span.
    private int _avsF1QCleanSpan = 7, _avsF1QCleanFrom = 30, _avsF1QCleanUpto = 200;
    private int AvsF1QCleanFromMinimum => _avsF1QCleanSpan / 2 + 1;
    private int AvsF1QCleanFromMaximum => 256 - _avsF1QCleanSpan / 2 - _avsF1QCleanSpan;
    private int AvsF1QCleanUptoMaximum => 256 - _avsF1QCleanSpan / 2;
    public int AvsF1QCleanSpan
    {
        get => _avsF1QCleanSpan;
        set
        {
            if (!SetProperty(ref _avsF1QCleanSpan, Math.Clamp(value, 5, 49))) return;
            // Clamp from against its absolute bounds first, then push upto
            // up to from+span: clamping against upto-span first can invert
            // the range when upto was dragged low before span grew.
            SetProperty(ref _avsF1QCleanFrom,
                Math.Clamp(_avsF1QCleanFrom, AvsF1QCleanFromMinimum, AvsF1QCleanFromMaximum),
                nameof(AvsF1QCleanFrom));
            SetProperty(ref _avsF1QCleanUpto,
                Math.Clamp(_avsF1QCleanUpto, _avsF1QCleanFrom + _avsF1QCleanSpan, AvsF1QCleanUptoMaximum),
                nameof(AvsF1QCleanUpto));
            NotifyF1QCleanProperties();
        }
    }
    public int AvsF1QCleanFrom
    {
        get => _avsF1QCleanFrom;
        set
        {
            if (SetProperty(ref _avsF1QCleanFrom, Math.Clamp(value, AvsF1QCleanFromMinimum,
                    Math.Min(AvsF1QCleanFromMaximum, _avsF1QCleanUpto - _avsF1QCleanSpan))))
                NotifyF1QCleanProperties();
        }
    }
    public int AvsF1QCleanUpto
    {
        get => _avsF1QCleanUpto;
        set
        {
            if (SetProperty(ref _avsF1QCleanUpto, Math.Clamp(value, _avsF1QCleanFrom + _avsF1QCleanSpan, AvsF1QCleanUptoMaximum)))
                NotifyF1QCleanProperties();
        }
    }
    public string AvsF1QCleanFilter
    {
        get
        {
            return string.Join("\r\n", [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
                "AssumeFrameBased().SeparateFields()",
                $"F1QClean({_avsF1QCleanFrom}, {_avsF1QCleanUpto}, option=0, span={_avsF1QCleanSpan})"]);
        }
    }
    public string AvsF1QCleanFilterDisplay => BuildPluginLoadDisplay(AvsF1QCleanFilter);

    // F1QClean (VCM): span odd 3..63; fromf in 10+span/2 .. 245-span/2,
    // upto in fromf+span .. 502-span. Setters clamp against the driver span.
    private int _vpyF1QCleanSpan = 5, _vpyF1QCleanFromf = 30, _vpyF1QCleanUpto = 497;
    private int VpyF1QCleanFromMinimum => 10 + _vpyF1QCleanSpan / 2;
    private int VpyF1QCleanFromMaximum => 245 - _vpyF1QCleanSpan / 2;
    private int VpyF1QCleanUptoMaximum => 502 - _vpyF1QCleanSpan;
    public int VpyF1QCleanSpan
    {
        get => _vpyF1QCleanSpan;
        set
        {
            if (!SetProperty(ref _vpyF1QCleanSpan, SnapToOdd(value, 3, 63))) return;
            // Same order as AVS: absolute from bounds first, then push upto.
            SetProperty(ref _vpyF1QCleanFromf,
                Math.Clamp(_vpyF1QCleanFromf, VpyF1QCleanFromMinimum, VpyF1QCleanFromMaximum),
                nameof(VpyF1QCleanFromf));
            SetProperty(ref _vpyF1QCleanUpto,
                Math.Clamp(_vpyF1QCleanUpto, _vpyF1QCleanFromf + _vpyF1QCleanSpan, VpyF1QCleanUptoMaximum),
                nameof(VpyF1QCleanUpto));
            NotifyF1QCleanProperties();
        }
    }
    public int VpyF1QCleanFromf
    {
        get => _vpyF1QCleanFromf;
        set
        {
            if (SetProperty(ref _vpyF1QCleanFromf, Math.Clamp(value, VpyF1QCleanFromMinimum,
                    Math.Min(VpyF1QCleanFromMaximum, _vpyF1QCleanUpto - _vpyF1QCleanSpan))))
                NotifyF1QCleanProperties();
        }
    }
    public int VpyF1QCleanUpto
    {
        get => _vpyF1QCleanUpto;
        set
        {
            if (SetProperty(ref _vpyF1QCleanUpto, Math.Clamp(value, _vpyF1QCleanFromf + _vpyF1QCleanSpan, VpyF1QCleanUptoMaximum)))
                NotifyF1QCleanProperties();
        }
    }
    public string VpyF1QCleanFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.F1QClean(src, span={_vpyF1QCleanSpan}, fromf={_vpyF1QCleanFromf}, upto={_vpyF1QCleanUpto})"]);
    public string VpyF1QCleanFilterDisplay => BuildPluginLoadDisplay(VpyF1QCleanFilter);
    private void NotifyF1QCleanProperties() => NotifyProperties(
        nameof(AvsF1QCleanSpan), nameof(AvsF1QCleanFrom), nameof(AvsF1QCleanUpto),
        nameof(VpyF1QCleanSpan), nameof(VpyF1QCleanFromf), nameof(VpyF1QCleanUpto),
        nameof(AvsF1QCleanFilter), nameof(AvsF1QCleanFilterDisplay),
        nameof(VpyF1QCleanFilter), nameof(VpyF1QCleanFilterDisplay),
        nameof(SelectedF1QCleanFilter), nameof(SelectedF1QCleanFilterDisplay));

    // F1QLimit (VCM only): single freqs group; span odd 3..63 drives the
    // freqs bounds 10+span/2 .. 502-span/2.
    private int _vpyF1QLimitSpan = 15, _vpyF1QLimitLimit = 50, _vpyF1QLimitFreqs = 256;
    public int F1QLimitFreqMinimum => 10 + _vpyF1QLimitSpan / 2;
    public int F1QLimitFreqMaximum => 502 - _vpyF1QLimitSpan / 2;
    public List<string> F1QLimitFreqTickLabels => GenerateRangeTickLabels(F1QLimitFreqMinimum, F1QLimitFreqMaximum);
    public static List<string> F1QLimitLimitTickLabels => GenerateRangeTickLabels(0, 99);
    public int VpyF1QLimitSpan
    {
        get => _vpyF1QLimitSpan;
        set
        {
            if (!SetProperty(ref _vpyF1QLimitSpan, SnapToOdd(value, 3, 63))) return;
            SetProperty(ref _vpyF1QLimitFreqs, Math.Clamp(_vpyF1QLimitFreqs, F1QLimitFreqMinimum, F1QLimitFreqMaximum),
                nameof(VpyF1QLimitFreqs));
            NotifyF1QLimitProperties();
        }
    }
    public int VpyF1QLimitLimit { get => _vpyF1QLimitLimit; set { if (SetProperty(ref _vpyF1QLimitLimit, Math.Clamp(value, 0, 99))) NotifyF1QLimitProperties(); } }
    public int VpyF1QLimitFreqs
    {
        get => _vpyF1QLimitFreqs;
        set { if (SetProperty(ref _vpyF1QLimitFreqs, Math.Clamp(value, F1QLimitFreqMinimum, F1QLimitFreqMaximum))) NotifyF1QLimitProperties(); }
    }
    public string VpyF1QLimitFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.F1QLimit(src, span={_vpyF1QLimitSpan}, limit={_vpyF1QLimitLimit}, freqs=[{_vpyF1QLimitFreqs}])"]);
    public string VpyF1QLimitFilterDisplay => BuildPluginLoadDisplay(VpyF1QLimitFilter);
    private void NotifyF1QLimitProperties() => NotifyProperties(
        nameof(VpyF1QLimitSpan), nameof(VpyF1QLimitLimit), nameof(VpyF1QLimitFreqs),
        nameof(F1QLimitFreqMinimum), nameof(F1QLimitFreqMaximum),
        nameof(F1QLimitFreqTickLabels),
        nameof(VpyF1QLimitFilter), nameof(VpyF1QLimitFilterDisplay),
        nameof(SelectedF1QLimitFilter), nameof(SelectedF1QLimitFilterDisplay));

    // F2QLimit (VCM only): single fspec group; grid drives inner's maximum.
    // warn is a single-select checkbox row (0 accept all / 1 origin / 2 axes).
    private int _vpyF2QLimitGrid = 10, _vpyF2QLimitInner = 1, _vpyF2QLimitWarn = 1;
    private int _vpyF2QLimitHorizontal = 64, _vpyF2QLimitVertical = 64, _vpyF2QLimitLimit = 50;
    public int VpyF2QLimitGrid
    {
        get => _vpyF2QLimitGrid;
        set
        {
            if (!SetProperty(ref _vpyF2QLimitGrid, Math.Clamp(value, 1, 50))) return;
            SetProperty(ref _vpyF2QLimitInner, Math.Clamp(_vpyF2QLimitInner, 0, _vpyF2QLimitGrid),
                nameof(VpyF2QLimitInner));
            NotifyF2QLimitProperties();
        }
    }
    public int VpyF2QLimitInner { get => _vpyF2QLimitInner; set { if (SetProperty(ref _vpyF2QLimitInner, Math.Clamp(value, 0, _vpyF2QLimitGrid))) NotifyF2QLimitProperties(); } }
    // inner's maximum follows grid, so its tick labels are derived too.
    public List<string> VpyF2QLimitInnerTickLabels => GenerateRangeTickLabels(0, _vpyF2QLimitGrid);
    public List<int> VpyF2QLimitInnerTickValues => GenerateTickValues(0, _vpyF2QLimitGrid, 5);
    public static List<string> F2QLimitGridTickLabels => GenerateRangeTickLabels(1, 50);
    public static List<string> F2QLimitHorizontalTickLabels => GenerateRangeTickLabels(0, 255);
    // Negative range: pair labels with their raw values so positions are exact.
    public static List<int> F2QLimitVerticalTickValues => GenerateTickValues(-256, 255, 5);
    public static List<string> F2QLimitVerticalTickLabels => GenerateIntegerTickLabels(F2QLimitVerticalTickValues);
    public static List<string> F2QLimitLimitTickLabels => GenerateRangeTickLabels(0, 99);
    public bool IsF2QLimitWarnAcceptAll { get => _vpyF2QLimitWarn == 0; set { if (value) SetF2QLimitWarn(0); } }
    public bool IsF2QLimitWarnOrigin { get => _vpyF2QLimitWarn == 1; set { if (value) SetF2QLimitWarn(1); } }
    public bool IsF2QLimitWarnAxes { get => _vpyF2QLimitWarn == 2; set { if (value) SetF2QLimitWarn(2); } }
    private void SetF2QLimitWarn(int warn)
    {
        if (_vpyF2QLimitWarn == warn) return;
        _vpyF2QLimitWarn = warn;
        NotifyF2QLimitProperties();
    }
    public int VpyF2QLimitHorizontal { get => _vpyF2QLimitHorizontal; set { if (SetProperty(ref _vpyF2QLimitHorizontal, Math.Clamp(value, 0, 255))) NotifyF2QLimitProperties(); } }
    public int VpyF2QLimitVertical { get => _vpyF2QLimitVertical; set { if (SetProperty(ref _vpyF2QLimitVertical, Math.Clamp(value, -256, 255))) NotifyF2QLimitProperties(); } }
    public int VpyF2QLimitLimit { get => _vpyF2QLimitLimit; set { if (SetProperty(ref _vpyF2QLimitLimit, Math.Clamp(value, 0, 99))) NotifyF2QLimitProperties(); } }
    public string VpyF2QLimitFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.F2QLimit(src, grid={_vpyF2QLimitGrid}, inner={_vpyF2QLimitInner}, warn={_vpyF2QLimitWarn}, fspec=[{_vpyF2QLimitHorizontal}, {_vpyF2QLimitVertical}, {_vpyF2QLimitLimit}])"]);
    public string VpyF2QLimitFilterDisplay => BuildPluginLoadDisplay(VpyF2QLimitFilter);
    private void NotifyF2QLimitProperties() => NotifyProperties(
        nameof(VpyF2QLimitGrid), nameof(VpyF2QLimitInner),
        nameof(VpyF2QLimitInnerTickLabels), nameof(VpyF2QLimitInnerTickValues),
        nameof(IsF2QLimitWarnAcceptAll), nameof(IsF2QLimitWarnOrigin), nameof(IsF2QLimitWarnAxes),
        nameof(VpyF2QLimitHorizontal), nameof(VpyF2QLimitVertical), nameof(VpyF2QLimitLimit),
        nameof(VpyF2QLimitFilter), nameof(VpyF2QLimitFilterDisplay),
        nameof(SelectedF2QLimitFilter), nameof(SelectedF2QLimitFilterDisplay));

    // ---- Spatial denoise: split into Denoise (ManyPlus) / Denoise (VCM)
    // Expanders, each visible only on its own tab, so buttons bind directly
    // to the backend filter (no Selected* dispatch). Per-backend state
    // wherever signatures diverge (Avs*/Vpy*). Script-only.
    public static string DenoiseManyPlusGroupTitle => FilterScribeModalLangProvider.Current["SrcScribe.DenoiseManyPlusGroupTitle"];
    public static string DenoiseVcmGroupTitle => FilterScribeModalLangProvider.Current["SrcScribe.DenoiseVcmGroupTitle"];
    public static string FanTitle => FilterScribeModalLangProvider.Current["SrcScribe.FanTitle"];
    public static string FanSpanLabel => FilterScribeModalLangProvider.Current["SrcScribe.FanSpanLabel"];
    public static string FanEdgeLabel => FilterScribeModalLangProvider.Current["SrcScribe.FanEdgeLabel"];
    public static string FanUvLabel => FilterScribeModalLangProvider.Current["SrcScribe.FanUvLabel"];
    public static string FanPlusLabel => FilterScribeModalLangProvider.Current["SrcScribe.FanPlusLabel"];
    public static string FanMinusLabel => FilterScribeModalLangProvider.Current["SrcScribe.FanMinusLabel"];
    public static string MedianTitle => FilterScribeModalLangProvider.Current["SrcScribe.MedianTitle"];
    public static string MedianMaxgridLabel => FilterScribeModalLangProvider.Current["SrcScribe.MedianMaxgridLabel"];
    public static string MedianYPlaneLabel => FilterScribeModalLangProvider.Current["SrcScribe.MedianYPlaneLabel"];
    public static string MedianUPlaneLabel => FilterScribeModalLangProvider.Current["SrcScribe.MedianUPlaneLabel"];
    public static string MedianVPlaneLabel => FilterScribeModalLangProvider.Current["SrcScribe.MedianVPlaneLabel"];
    public static string MedianPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.MedianPlanesLabel"];
    public static string MeanTitle => FilterScribeModalLangProvider.Current["SrcScribe.MeanTitle"];
    public static string MeanGridLabel => FilterScribeModalLangProvider.Current["SrcScribe.MeanGridLabel"];
    public static string MeanTolLabel => FilterScribeModalLangProvider.Current["SrcScribe.MeanTolLabel"];
    public static string MeanUvLabel => FilterScribeModalLangProvider.Current["SrcScribe.MeanUvLabel"];
    public static string DeJitterTitle => FilterScribeModalLangProvider.Current["SrcScribe.DeJitterTitle"];
    public static string DeJitterJmaxLabel => FilterScribeModalLangProvider.Current["SrcScribe.DeJitterJmaxLabel"];
    public static string DeJitterThLabel => FilterScribeModalLangProvider.Current["SrcScribe.DeJitterThLabel"];
    public static string DeJitterWsynLabel => FilterScribeModalLangProvider.Current["SrcScribe.DeJitterWsynLabel"];
    public static string StepFilterTitle => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterTitle"];
    public static string StepFilterAddLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterAddLabel"];
    public static string StepFilterBoostLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterBoostLabel"];
    public static string StepFilterSegmentHorLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterSegmentHorLabel"];
    public static string StepFilterSegmentVertLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterSegmentVertLabel"];
    public static string StepFilterClipLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterClipLabel"];
    public static string StepFilterLimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.StepFilterLimitLabel"];
    public static string VeedTitle => FilterScribeModalLangProvider.Current["SrcScribe.VeedTitle"];
    public static string VeedRadLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedRadLabel"];
    public static string VeedStrLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedStrLabel"];
    public static string VeedRyLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedRyLabel"];
    public static string VeedGuLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedGuLabel"];
    public static string VeedBvLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedBvLabel"];
    public static string VeedPryLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedPryLabel"];
    public static string VeedPguLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedPguLabel"];
    public static string VeedPbvLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedPbvLabel"];
    public static string VeedPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedPlanesLabel"];
    public static string VeedPlimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedPlimitLabel"];
    public static string VeedMlimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedMlimitLabel"];
    public static string VeedIndividualPlimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedIndividualPlimitLabel"];
    public static string VeedIndividualMlimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.VeedIndividualMlimitLabel"];
    public static string SaltPepperTitle => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperTitle"];
    public static string SaltPepperOptLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperOptLabel"];
    public static string SaltPepperSaltLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperSaltLabel"];
    public static string SaltPepperPepperLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperPepperLabel"];
    public static string SaltPepperBothLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperBothLabel"];
    public static string SaltPepperUvLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperUvLabel"];
    public static string SaltPepperAvgLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperAvgLabel"];
    public static string SaltPepperFeedbackLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperFeedbackLabel"];
    public static string SaltPepperFeedbackEnabledLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperFeedbackEnabledLabel"];
    public static string SaltPepperPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperPlanesLabel"];
    public static string SaltPepperTolLabel => FilterScribeModalLangProvider.Current["SrcScribe.SaltPepperTolLabel"];
    public static List<string> FanToleranceTickLabels => GenerateScaledTickLabels(GenerateTickValues(0, 5, 6), 0.1);
    public static List<int> FanToleranceTickValues => GenerateTickValues(0, 5, 6);
    public static List<string> FanVpySpanTickLabels => GenerateIntegerTickLabels([3, 15, 27, 39, 51]);
    public static List<int> FanVpySpanTickValues => [3, 15, 27, 39, 51];
    public static List<string> MedianMaxgridTickLabels => GenerateIntegerTickLabels([3, 5, 7, 9, 11]);
    public static List<int> MedianMaxgridTickValues => [3, 5, 7, 9, 11];
    public static List<string> MeanVpyGridTickLabels => GenerateIntegerTickLabels([3, 5, 7, 9, 11]);
    public static List<int> MeanVpyGridTickValues => [3, 5, 7, 9, 11];
    public static List<string> MeanAvsGridTickLabels => GenerateIntegerTickLabels([3, 5, 7, 9, 11, 13, 15]);
    public static List<int> MeanAvsGridTickValues => [3, 5, 7, 9, 11, 13, 15];
    public static List<string> DeJitterThTickLabels => GenerateScaledTickLabels(GenerateTickValues(1, 10, 5), 0.05);
    public static List<int> DeJitterThTickValues => GenerateTickValues(1, 10, 5);
    public static List<string> StepFilterBoostTickLabels => GenerateScaledTickLabels(GenerateTickValues(5, 50, 5), 0.1);
    public static List<int> StepFilterBoostTickValues => GenerateTickValues(5, 50, 5);
    public static List<string> VeedLimitTickLabels => GenerateRangeTickLabels(0, 10);
    public static List<string> MeanTolTickLabels => GenerateScaledTickLabels(GenerateTickValues(2, 100, 5), 0.01);
    public static List<int> MeanTolTickValues => GenerateTickValues(2, 100, 5);
    public static List<string> VeedRadTickLabels => GenerateRangeTickLabels(1, 8);
    public static List<string> AvsVeedStrTickLabels => GenerateRangeTickLabels(1, 10);
    public static List<string> VpyVeedStrTickLabels => GenerateRangeTickLabels(1, 8);
    public static List<string> SaltPepperFeedbackTickLabels => GenerateRangeTickLabels(0, 10);
    public static List<string> SaltPepperTolTickLabels => GenerateIntegerTickLabels([0, 1, 2, 3, 4, 5]);

    // Fan: AVS span odd 3..W/4 (51 fallback without a source); VCM span
    // odd 3..51. plus/minus are tenths 0..5 (0.0..0.5).
    private int _avsFanSpan = 7, _vpyFanSpan = 5;
    private int _avsFanPlusTick = 1, _avsFanMinusTick = 1, _vpyFanPlusTick = 1, _vpyFanMinusTick = 1;
    private bool _avsFanEdge = true, _avsFanUv = true, _vpyFanEdge = true, _vpyFanUv = true;
    public int AvsFanSpanMaximum => HasSource ? Math.Max(3, SourceWidth / 4) : 51;
    public List<string> AvsFanSpanTickLabels => GenerateRangeTickLabels(3, AvsFanSpanMaximum);
    public int AvsFanSpan { get => _avsFanSpan; set { if (SetProperty(ref _avsFanSpan, SnapToOdd(value, 3, AvsFanSpanMaximum))) NotifyFanProperties(); } }
    public int VpyFanSpan { get => _vpyFanSpan; set { if (SetProperty(ref _vpyFanSpan, SnapToOdd(value, 3, 51))) NotifyFanProperties(); } }
    public int AvsFanPlusTick { get => _avsFanPlusTick; set { if (SetProperty(ref _avsFanPlusTick, Math.Clamp(value, 0, 5))) NotifyFanProperties(); } }
    public int AvsFanMinusTick { get => _avsFanMinusTick; set { if (SetProperty(ref _avsFanMinusTick, Math.Clamp(value, 0, 5))) NotifyFanProperties(); } }
    public int VpyFanPlusTick { get => _vpyFanPlusTick; set { if (SetProperty(ref _vpyFanPlusTick, Math.Clamp(value, 0, 5))) NotifyFanProperties(); } }
    public int VpyFanMinusTick { get => _vpyFanMinusTick; set { if (SetProperty(ref _vpyFanMinusTick, Math.Clamp(value, 0, 5))) NotifyFanProperties(); } }
    public string AvsFanPlusText => FormatTrimmedDecimal(_avsFanPlusTick * 0.1);
    public string AvsFanMinusText => FormatTrimmedDecimal(_avsFanMinusTick * 0.1);
    public string VpyFanPlusText => FormatTrimmedDecimal(_vpyFanPlusTick * 0.1);
    public string VpyFanMinusText => FormatTrimmedDecimal(_vpyFanMinusTick * 0.1);
    public bool AvsFanEdge { get => _avsFanEdge; set { if (SetProperty(ref _avsFanEdge, value)) NotifyFanProperties(); } }
    public bool AvsFanUv { get => _avsFanUv; set { if (SetProperty(ref _avsFanUv, value)) NotifyFanProperties(); } }
    public bool VpyFanEdge { get => _vpyFanEdge; set { if (SetProperty(ref _vpyFanEdge, value)) NotifyFanProperties(); } }
    public bool VpyFanUv { get => _vpyFanUv; set { if (SetProperty(ref _vpyFanUv, value)) NotifyFanProperties(); } }
    public string AvsFanFilter => string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"Fan(span={_avsFanSpan}, edge={_avsFanEdge.ToString().ToLowerInvariant()}, uv={_avsFanUv.ToString().ToLowerInvariant()}, plus={AvsFanPlusText}, minus={AvsFanMinusText})"]);
    public string AvsFanFilterDisplay => BuildPluginLoadDisplay(AvsFanFilter);
    public string VpyFanFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.Fan(src, span={_vpyFanSpan}, edge={(_vpyFanEdge ? 1 : 0)}, plus={VpyFanPlusText}, minus={VpyFanMinusText}, uv={(_vpyFanUv ? 1 : 0)})"]);
    public string VpyFanFilterDisplay => BuildPluginLoadDisplay(VpyFanFilter);
    private void NotifyFanProperties() => NotifyProperties(
        nameof(AvsFanSpan), nameof(AvsFanSpanMaximum), nameof(AvsFanSpanTickLabels),
        nameof(VpyFanSpan), nameof(AvsFanPlusTick), nameof(AvsFanMinusTick),
        nameof(VpyFanPlusTick), nameof(VpyFanMinusTick), nameof(AvsFanPlusText),
        nameof(AvsFanMinusText), nameof(VpyFanPlusText), nameof(VpyFanMinusText),
        nameof(AvsFanEdge), nameof(AvsFanUv), nameof(VpyFanEdge), nameof(VpyFanUv),
        nameof(AvsFanFilter), nameof(AvsFanFilterDisplay),
        nameof(VpyFanFilter), nameof(VpyFanFilterDisplay));

    // Median: AVS yy/uu/vv booleans, VCM plane[3]; at least one plane.
    private int _avsMedianMaxgrid = 5, _vpyMedianMaxgrid = 5;
    private bool _avsMedianYy = true, _avsMedianUu, _avsMedianVv;
    private bool _vpyMedianPlane0 = true, _vpyMedianPlane1 = true, _vpyMedianPlane2 = true;
    public int AvsMedianMaxgrid { get => _avsMedianMaxgrid; set { if (SetProperty(ref _avsMedianMaxgrid, SnapToOdd(value, 3, 11))) NotifyMedianProperties(); } }
    public int VpyMedianMaxgrid { get => _vpyMedianMaxgrid; set { if (SetProperty(ref _vpyMedianMaxgrid, SnapToOdd(value, 3, 11))) NotifyMedianProperties(); } }
    public bool AvsMedianYy { get => _avsMedianYy; set { if (SetProperty(ref _avsMedianYy, value)) NotifyMedianProperties(); } }
    public bool AvsMedianUu { get => _avsMedianUu; set { if (SetProperty(ref _avsMedianUu, value)) NotifyMedianProperties(); } }
    public bool AvsMedianVv { get => _avsMedianVv; set { if (SetProperty(ref _avsMedianVv, value)) NotifyMedianProperties(); } }
    public bool VpyMedianPlane0 { get => _vpyMedianPlane0; set { if (SetProperty(ref _vpyMedianPlane0, value)) NotifyMedianProperties(); } }
    public bool VpyMedianPlane1 { get => _vpyMedianPlane1; set { if (SetProperty(ref _vpyMedianPlane1, value)) NotifyMedianProperties(); } }
    public bool VpyMedianPlane2 { get => _vpyMedianPlane2; set { if (SetProperty(ref _vpyMedianPlane2, value)) NotifyMedianProperties(); } }
    public bool AvsMedianHasPlane => _avsMedianYy || _avsMedianUu || _avsMedianVv;
    public bool VpyMedianHasPlane => _vpyMedianPlane0 || _vpyMedianPlane1 || _vpyMedianPlane2;
    public string AvsMedianFilter => AvsMedianHasPlane ? string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"Median(maxgrid={_avsMedianMaxgrid}, yy={_avsMedianYy.ToString().ToLowerInvariant()}, uu={_avsMedianUu.ToString().ToLowerInvariant()}, vv={_avsMedianVv.ToString().ToLowerInvariant()})"])
        : LangProviderBase.NAText;
    public string AvsMedianFilterDisplay => BuildPluginLoadDisplay(AvsMedianFilter);
    public string VpyMedianFilter => VpyMedianHasPlane ? string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.Median(src, maxgrid={_vpyMedianMaxgrid}, plane=[{(_vpyMedianPlane0 ? 1 : 0)}, {(_vpyMedianPlane1 ? 1 : 0)}, {(_vpyMedianPlane2 ? 1 : 0)}])"])
        : LangProviderBase.NAText;
    public string VpyMedianFilterDisplay => BuildPluginLoadDisplay(VpyMedianFilter);
    private void NotifyMedianProperties() => NotifyProperties(
        nameof(AvsMedianMaxgrid), nameof(VpyMedianMaxgrid), nameof(AvsMedianYy),
        nameof(AvsMedianUu), nameof(AvsMedianVv), nameof(VpyMedianPlane0),
        nameof(VpyMedianPlane1), nameof(VpyMedianPlane2), nameof(AvsMedianHasPlane),
        nameof(VpyMedianHasPlane), nameof(AvsMedianFilter), nameof(AvsMedianFilterDisplay),
        nameof(VpyMedianFilter), nameof(VpyMedianFilterDisplay));

    // Mean: AVS grid odd 3..15, tol hundredths (0.02..1.0, default 0.1),
    // uv; VCM grid odd 3..11, tol hundredths (default 0.05).
    private int _avsMeanGrid = 5, _vpyMeanGrid = 5;
    private int _avsMeanTolTick = 10, _vpyMeanTolTick = 5;
    private bool _avsMeanUv = true;
    public int AvsMeanGrid { get => _avsMeanGrid; set { if (SetProperty(ref _avsMeanGrid, SnapToOdd(value, 3, 15))) NotifyMeanProperties(); } }
    public int VpyMeanGrid { get => _vpyMeanGrid; set { if (SetProperty(ref _vpyMeanGrid, SnapToOdd(value, 3, 11))) NotifyMeanProperties(); } }
    public int AvsMeanTolTick { get => _avsMeanTolTick; set { if (SetProperty(ref _avsMeanTolTick, Math.Clamp(value, 2, 100))) NotifyMeanProperties(); } }
    public int VpyMeanTolTick { get => _vpyMeanTolTick; set { if (SetProperty(ref _vpyMeanTolTick, Math.Clamp(value, 2, 100))) NotifyMeanProperties(); } }
    public string AvsMeanTolText => FormatHundredths(_avsMeanTolTick);
    public string VpyMeanTolText => FormatHundredths(_vpyMeanTolTick);
    public bool AvsMeanUv { get => _avsMeanUv; set { if (SetProperty(ref _avsMeanUv, value)) NotifyMeanProperties(); } }
    public string AvsMeanFilter => string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"Mean(grid={_avsMeanGrid}, tol={AvsMeanTolText}, uv={_avsMeanUv.ToString().ToLowerInvariant()})"]);
    public string AvsMeanFilterDisplay => BuildPluginLoadDisplay(AvsMeanFilter);
    public string VpyMeanFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.Mean(src, grid={_vpyMeanGrid}, tol={VpyMeanTolText})"]);
    public string VpyMeanFilterDisplay => BuildPluginLoadDisplay(VpyMeanFilter);
    private void NotifyMeanProperties() => NotifyProperties(
        nameof(AvsMeanGrid), nameof(VpyMeanGrid), nameof(AvsMeanTolTick),
        nameof(VpyMeanTolTick), nameof(AvsMeanTolText), nameof(VpyMeanTolText),
        nameof(AvsMeanUv), nameof(AvsMeanFilter), nameof(AvsMeanFilterDisplay),
        nameof(VpyMeanFilter), nameof(VpyMeanFilterDisplay));

    // DeJitter: jmax dynamic <= W/4; th/thresh ticks 1..10 (0.05..0.50);
    // wsyn <= W - jmax (VCM also <= 40). jmax re-clamps wsyn.
    private int _avsDeJitterJmax = 32, _vpyDeJitterJmax = 40;
    private int _avsDeJitterThTick = 5, _vpyDeJitterThTick = 2;
    private int _avsDeJitterWsyn = 10, _vpyDeJitterWsyn = 20;
    public int AvsDeJitterJmaxMaximum => HasSource ? Math.Max(4, SourceWidth / 4) : 32;
    public int VpyDeJitterJmaxMaximum => HasSource ? Math.Max(1, SourceWidth / 4) : 40;
    public int AvsDeJitterWsynMaximum => HasSource ? Math.Max(0, SourceWidth - _avsDeJitterJmax) : 320;
    public int VpyDeJitterWsynMaximum => HasSource ? Math.Min(40, Math.Max(0, SourceWidth - _vpyDeJitterJmax)) : 40;
    public List<string> AvsDeJitterJmaxTickLabels => GenerateRangeTickLabels(4, AvsDeJitterJmaxMaximum);
    public List<string> VpyDeJitterJmaxTickLabels => GenerateRangeTickLabels(1, VpyDeJitterJmaxMaximum);
    public List<string> AvsDeJitterWsynTickLabels => GenerateRangeTickLabels(0, AvsDeJitterWsynMaximum);
    public List<string> VpyDeJitterWsynTickLabels => GenerateRangeTickLabels(0, VpyDeJitterWsynMaximum);
    public int AvsDeJitterJmax
    {
        get => _avsDeJitterJmax;
        set
        {
            if (!SetProperty(ref _avsDeJitterJmax, Math.Clamp(value, 4, AvsDeJitterJmaxMaximum))) return;
            SetProperty(ref _avsDeJitterWsyn, Math.Clamp(_avsDeJitterWsyn, 0, AvsDeJitterWsynMaximum), nameof(AvsDeJitterWsyn));
            NotifyDeJitterProperties();
        }
    }
    public int VpyDeJitterJmax
    {
        get => _vpyDeJitterJmax;
        set
        {
            if (!SetProperty(ref _vpyDeJitterJmax, Math.Clamp(value, 1, VpyDeJitterJmaxMaximum))) return;
            SetProperty(ref _vpyDeJitterWsyn, Math.Clamp(_vpyDeJitterWsyn, 0, VpyDeJitterWsynMaximum), nameof(VpyDeJitterWsyn));
            NotifyDeJitterProperties();
        }
    }
    public int AvsDeJitterThTick { get => _avsDeJitterThTick; set { if (SetProperty(ref _avsDeJitterThTick, Math.Clamp(value, 1, 10))) NotifyDeJitterProperties(); } }
    public int VpyDeJitterThTick { get => _vpyDeJitterThTick; set { if (SetProperty(ref _vpyDeJitterThTick, Math.Clamp(value, 1, 10))) NotifyDeJitterProperties(); } }
    public string AvsDeJitterThText => FormatTrimmedDecimal(_avsDeJitterThTick * 0.05);
    public string VpyDeJitterThText => FormatTrimmedDecimal(_vpyDeJitterThTick * 0.05);
    public int AvsDeJitterWsyn { get => _avsDeJitterWsyn; set { if (SetProperty(ref _avsDeJitterWsyn, Math.Clamp(value, 0, AvsDeJitterWsynMaximum))) NotifyDeJitterProperties(); } }
    public int VpyDeJitterWsyn { get => _vpyDeJitterWsyn; set { if (SetProperty(ref _vpyDeJitterWsyn, Math.Clamp(value, 0, VpyDeJitterWsynMaximum))) NotifyDeJitterProperties(); } }
    // DeJitter requires full-resolution planes (YUV444). When the source is
    // YUV420/YUV422, wrap it in fmtconv resample calls: up to YUV444, filter,
    // then back to the source subsampling (spline36, chroma placed left, as in
    // the chroma-subsampling filters). Gray sources skip the wrapper: a gray
    // clip is a single full-resolution plane already accepted directly (VCM
    // accepts RGB / YUV444 / Gray; AVS accepts planar), so there is no chroma
    // to upsample. Already-YUV444 / unknown sources likewise skip it.
    private static string FmtconvPluginPath => Path.Combine(
        Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins"),
        "fmtconv.dll");

    private string? DeJitterSourceCss => _sourceFormat.LooksLikeGray ? null : SourceChromaSubsampling switch
    {
        ChromaSubsampling.Yuv420 => "420",
        ChromaSubsampling.Yuv422 => "422",
        _ => null
    };

    public string AvsDeJitterFilter
    {
        get
        {
            string filter = $"DeJitter(jmax={_avsDeJitterJmax}, th={AvsDeJitterThText}, wsyn={_avsDeJitterWsyn})";
            if (DeJitterSourceCss is not string css) return string.Join("\r\n",
                [$"LoadPlugin(\"{ManyPlusPluginPath}\")", filter]);
            string upPlacement = SourceChromaSubsampling == ChromaSubsampling.Yuv422 && SourceChromaLocation != null
                ? $"cplaces=\"{SourceChromaLocation}\", cplaced=\"left\""
                : "cplace=\"left\"";
            return string.Join("\r\n",
                [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
                 $"LoadPlugin(\"{FmtconvPluginPath}\")",
                 $"fmtc_resample(css=\"444\", kernel=\"spline36\", {upPlacement})",
                 filter,
                 $"fmtc_resample(css=\"{css}\", kernel=\"spline36\", cplace=\"left\")"]);
        }
    }
    public string AvsDeJitterFilterDisplay => BuildPluginLoadDisplay(AvsDeJitterFilter);
    public string VpyDeJitterFilter
    {
        get
        {
            string filter = $"src = core.vcm.DeJitter(src, jmax={_vpyDeJitterJmax}, thresh={VpyDeJitterThText}, wsyn={_vpyDeJitterWsyn})";
            if (DeJitterSourceCss is not string css) return string.Join("\r\n",
                [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")", filter]);
            string upPlacement = SourceChromaSubsampling == ChromaSubsampling.Yuv422 && SourceChromaLocation != null
                ? $", cplace_in=\"{SourceChromaLocation}\""
                : string.Empty;
            return string.Join("\r\n",
                [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
                 $"core.std.LoadPlugin(r\"{FmtconvPluginPath}\")",
                 $"src = core.fmtc.resample(src, css=\"444\", kernel=\"spline36\", cplace=\"left\"{upPlacement})",
                 filter,
                 $"src = core.fmtc.resample(src, css=\"{css}\", kernel=\"spline36\", cplace=\"left\")"]);
        }
    }
    public string VpyDeJitterFilterDisplay => BuildPluginLoadDisplay(VpyDeJitterFilter);
    private void NotifyDeJitterProperties() => NotifyProperties(
        nameof(AvsDeJitterJmax), nameof(VpyDeJitterJmax), nameof(AvsDeJitterJmaxMaximum),
        nameof(VpyDeJitterJmaxMaximum), nameof(AvsDeJitterJmaxTickLabels),
        nameof(VpyDeJitterJmaxTickLabels), nameof(AvsDeJitterWsynMaximum),
        nameof(VpyDeJitterWsynMaximum), nameof(AvsDeJitterWsynTickLabels),
        nameof(VpyDeJitterWsynTickLabels), nameof(AvsDeJitterThTick), nameof(VpyDeJitterThTick),
        nameof(AvsDeJitterThText), nameof(VpyDeJitterThText), nameof(AvsDeJitterWsyn),
        nameof(VpyDeJitterWsyn), nameof(AvsDeJitterFilter), nameof(AvsDeJitterFilterDisplay),
        nameof(VpyDeJitterFilter), nameof(VpyDeJitterFilterDisplay));

    // StepFilter: boost tenths 5..50 (0.5..5.0); segments 16..W/2 / H/2
    // (0/full-frame omitted). AVS clip bool, VCM limit 0/1.
    private int _avsStepFilterBoostTick = 10, _vpyStepFilterBoostTick = 10;
    private int _avsStepFilterSegmentHor = 64, _avsStepFilterSegmentVert = 64;
    private int _vpyStepFilterSegmentHor = 60, _vpyStepFilterSegmentVert = 60;
    private bool _avsStepFilterAdd = true, _avsStepFilterClip = true, _vpyStepFilterAdd = true, _vpyStepFilterLimit;
    public int StepFilterSegmentHorMaximum => HasSource ? Math.Max(16, SourceWidth / 2) : 64;
    public int StepFilterSegmentVertMaximum => HasSource ? Math.Max(16, SourceHeight / 2) : 64;
    public List<string> StepFilterSegmentHorTickLabels => GenerateRangeTickLabels(16, StepFilterSegmentHorMaximum);
    public List<string> StepFilterSegmentVertTickLabels => GenerateRangeTickLabels(16, StepFilterSegmentVertMaximum);
    public int AvsStepFilterBoostTick { get => _avsStepFilterBoostTick; set { if (SetProperty(ref _avsStepFilterBoostTick, Math.Clamp(value, 5, 50))) NotifyStepFilterProperties(); } }
    public int VpyStepFilterBoostTick { get => _vpyStepFilterBoostTick; set { if (SetProperty(ref _vpyStepFilterBoostTick, Math.Clamp(value, 5, 50))) NotifyStepFilterProperties(); } }
    public string AvsStepFilterBoostText => FormatTrimmedDecimal(_avsStepFilterBoostTick * 0.1);
    public string VpyStepFilterBoostText => FormatTrimmedDecimal(_vpyStepFilterBoostTick * 0.1);
    public int AvsStepFilterSegmentHor { get => _avsStepFilterSegmentHor; set { if (SetProperty(ref _avsStepFilterSegmentHor, Math.Clamp(value, 16, StepFilterSegmentHorMaximum))) NotifyStepFilterProperties(); } }
    public int AvsStepFilterSegmentVert { get => _avsStepFilterSegmentVert; set { if (SetProperty(ref _avsStepFilterSegmentVert, Math.Clamp(value, 16, StepFilterSegmentVertMaximum))) NotifyStepFilterProperties(); } }
    public int VpyStepFilterSegmentHor { get => _vpyStepFilterSegmentHor; set { if (SetProperty(ref _vpyStepFilterSegmentHor, Math.Clamp(value, 16, StepFilterSegmentHorMaximum))) NotifyStepFilterProperties(); } }
    public int VpyStepFilterSegmentVert { get => _vpyStepFilterSegmentVert; set { if (SetProperty(ref _vpyStepFilterSegmentVert, Math.Clamp(value, 16, StepFilterSegmentVertMaximum))) NotifyStepFilterProperties(); } }
    public bool AvsStepFilterAdd { get => _avsStepFilterAdd; set { if (SetProperty(ref _avsStepFilterAdd, value)) NotifyStepFilterProperties(); } }
    public bool AvsStepFilterClip { get => _avsStepFilterClip; set { if (SetProperty(ref _avsStepFilterClip, value)) NotifyStepFilterProperties(); } }
    public bool VpyStepFilterAdd { get => _vpyStepFilterAdd; set { if (SetProperty(ref _vpyStepFilterAdd, value)) NotifyStepFilterProperties(); } }
    public bool VpyStepFilterLimit { get => _vpyStepFilterLimit; set { if (SetProperty(ref _vpyStepFilterLimit, value)) NotifyStepFilterProperties(); } }
    public string AvsStepFilterFilter => string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"StepFilter(add={_avsStepFilterAdd.ToString().ToLowerInvariant()}, boost={AvsStepFilterBoostText}, segmenthor={_avsStepFilterSegmentHor}, segmentvert={_avsStepFilterSegmentVert}, clip={_avsStepFilterClip.ToString().ToLowerInvariant()})"]);
    public string AvsStepFilterFilterDisplay => BuildPluginLoadDisplay(AvsStepFilterFilter);
    public string VpyStepFilterFilter => string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.StepFilter(src, add={(_vpyStepFilterAdd ? 1 : 0)}, boost={VpyStepFilterBoostText}, segmenthor={_vpyStepFilterSegmentHor}, segmentvert={_vpyStepFilterSegmentVert}, limit={(_vpyStepFilterLimit ? 1 : 0)})"]);
    public string VpyStepFilterFilterDisplay => BuildPluginLoadDisplay(VpyStepFilterFilter);
    private void NotifyStepFilterProperties() => NotifyProperties(
        nameof(AvsStepFilterBoostTick), nameof(VpyStepFilterBoostTick),
        nameof(AvsStepFilterBoostText), nameof(VpyStepFilterBoostText),
        nameof(AvsStepFilterSegmentHor), nameof(AvsStepFilterSegmentVert),
        nameof(VpyStepFilterSegmentHor), nameof(VpyStepFilterSegmentVert),
        nameof(StepFilterSegmentHorMaximum), nameof(StepFilterSegmentVertMaximum),
        nameof(StepFilterSegmentHorTickLabels), nameof(StepFilterSegmentVertTickLabels),
        nameof(AvsStepFilterAdd), nameof(AvsStepFilterClip), nameof(VpyStepFilterAdd),
        nameof(VpyStepFilterLimit), nameof(AvsStepFilterFilter), nameof(AvsStepFilterFilterDisplay),
        nameof(VpyStepFilterFilter), nameof(VpyStepFilterFilterDisplay));

    // Veed (AVS): shared P-limit by default (only the first slider shown,
    // the others hidden and emitted from it); turning individual on
    // snapshots the shared value into the hidden sliders and unbinds them.
    private int _avsVeedRad = 4, _avsVeedStr = 4;
    private bool _avsVeedRy, _avsVeedGu = true, _avsVeedBv = true;
    private int _avsVeedPry = 2, _avsVeedPgu = 2, _avsVeedPbv = 2;
    private bool _avsVeedIndividualPlimit;
    public int AvsVeedRad { get => _avsVeedRad; set { if (SetProperty(ref _avsVeedRad, Math.Clamp(value, 1, 8))) NotifyVeedProperties(); } }
    public int AvsVeedStr { get => _avsVeedStr; set { if (SetProperty(ref _avsVeedStr, Math.Clamp(value, 1, 10))) NotifyVeedProperties(); } }
    public bool AvsVeedRy { get => _avsVeedRy; set { if (SetProperty(ref _avsVeedRy, value)) NotifyVeedProperties(); } }
    public bool AvsVeedGu { get => _avsVeedGu; set { if (SetProperty(ref _avsVeedGu, value)) NotifyVeedProperties(); } }
    public bool AvsVeedBv { get => _avsVeedBv; set { if (SetProperty(ref _avsVeedBv, value)) NotifyVeedProperties(); } }
    public int AvsVeedPry { get => _avsVeedPry; set { if (SetProperty(ref _avsVeedPry, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int AvsVeedPgu { get => _avsVeedPgu; set { if (SetProperty(ref _avsVeedPgu, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int AvsVeedPbv { get => _avsVeedPbv; set { if (SetProperty(ref _avsVeedPbv, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public bool AvsVeedIndividualPlimit
    {
        get => _avsVeedIndividualPlimit;
        set
        {
            if (!SetProperty(ref _avsVeedIndividualPlimit, value)) return;
            if (value)
            {
                SetProperty(ref _avsVeedPgu, _avsVeedPry, nameof(AvsVeedPgu));
                SetProperty(ref _avsVeedPbv, _avsVeedPry, nameof(AvsVeedPbv));
            }
            NotifyVeedProperties();
        }
    }
    public bool AvsVeedHasPlane => _avsVeedRy || _avsVeedGu || _avsVeedBv;
    public string AvsVeedFilter => AvsVeedHasPlane ? string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"Veed(rad={_avsVeedRad}, str={_avsVeedStr}, ry={_avsVeedRy.ToString().ToLowerInvariant()}, gu={_avsVeedGu.ToString().ToLowerInvariant()}, bv={_avsVeedBv.ToString().ToLowerInvariant()}, pry={_avsVeedPry}, pgu={(_avsVeedIndividualPlimit ? _avsVeedPgu : _avsVeedPry)}, pbv={(_avsVeedIndividualPlimit ? _avsVeedPbv : _avsVeedPry)})"])
        : LangProviderBase.NAText;
    public string AvsVeedFilterDisplay => BuildPluginLoadDisplay(AvsVeedFilter);

    // Veed (VCM): same shared/individual scheme for plimit and mlimit.
    private int _vpyVeedStr = 4, _vpyVeedRad = 4;
    private bool _vpyVeedPlane0, _vpyVeedPlane1 = true, _vpyVeedPlane2 = true;
    private int _vpyVeedPlimit0 = 2, _vpyVeedPlimit1 = 2, _vpyVeedPlimit2 = 2;
    private int _vpyVeedMlimit0 = 2, _vpyVeedMlimit1 = 2, _vpyVeedMlimit2 = 2;
    private bool _vpyVeedIndividualPlimit, _vpyVeedIndividualMlimit;
    public int VpyVeedStr { get => _vpyVeedStr; set { if (SetProperty(ref _vpyVeedStr, Math.Clamp(value, 1, 8))) NotifyVeedProperties(); } }
    public int VpyVeedRad { get => _vpyVeedRad; set { if (SetProperty(ref _vpyVeedRad, Math.Clamp(value, 1, 8))) NotifyVeedProperties(); } }
    public bool VpyVeedPlane0 { get => _vpyVeedPlane0; set { if (SetProperty(ref _vpyVeedPlane0, value)) NotifyVeedProperties(); } }
    public bool VpyVeedPlane1 { get => _vpyVeedPlane1; set { if (SetProperty(ref _vpyVeedPlane1, value)) NotifyVeedProperties(); } }
    public bool VpyVeedPlane2 { get => _vpyVeedPlane2; set { if (SetProperty(ref _vpyVeedPlane2, value)) NotifyVeedProperties(); } }
    public int VpyVeedPlimit0 { get => _vpyVeedPlimit0; set { if (SetProperty(ref _vpyVeedPlimit0, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int VpyVeedPlimit1 { get => _vpyVeedPlimit1; set { if (SetProperty(ref _vpyVeedPlimit1, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int VpyVeedPlimit2 { get => _vpyVeedPlimit2; set { if (SetProperty(ref _vpyVeedPlimit2, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int VpyVeedMlimit0 { get => _vpyVeedMlimit0; set { if (SetProperty(ref _vpyVeedMlimit0, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int VpyVeedMlimit1 { get => _vpyVeedMlimit1; set { if (SetProperty(ref _vpyVeedMlimit1, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public int VpyVeedMlimit2 { get => _vpyVeedMlimit2; set { if (SetProperty(ref _vpyVeedMlimit2, Math.Clamp(value, 0, 10))) NotifyVeedProperties(); } }
    public bool VpyVeedIndividualPlimit
    {
        get => _vpyVeedIndividualPlimit;
        set
        {
            if (!SetProperty(ref _vpyVeedIndividualPlimit, value)) return;
            if (value)
            {
                SetProperty(ref _vpyVeedPlimit1, _vpyVeedPlimit0, nameof(VpyVeedPlimit1));
                SetProperty(ref _vpyVeedPlimit2, _vpyVeedPlimit0, nameof(VpyVeedPlimit2));
            }
            NotifyVeedProperties();
        }
    }
    public bool VpyVeedIndividualMlimit
    {
        get => _vpyVeedIndividualMlimit;
        set
        {
            if (!SetProperty(ref _vpyVeedIndividualMlimit, value)) return;
            if (value)
            {
                SetProperty(ref _vpyVeedMlimit1, _vpyVeedMlimit0, nameof(VpyVeedMlimit1));
                SetProperty(ref _vpyVeedMlimit2, _vpyVeedMlimit0, nameof(VpyVeedMlimit2));
            }
            NotifyVeedProperties();
        }
    }
    public bool VpyVeedHasPlane => _vpyVeedPlane0 || _vpyVeedPlane1 || _vpyVeedPlane2;
    public string VpyVeedFilter => VpyVeedHasPlane ? string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.Veed(src, str={_vpyVeedStr}, rad={_vpyVeedRad}, planes=[{(_vpyVeedPlane0 ? 1 : 0)}, {(_vpyVeedPlane1 ? 1 : 0)}, {(_vpyVeedPlane2 ? 1 : 0)}], plimit=[{_vpyVeedPlimit0}, {(_vpyVeedIndividualPlimit ? _vpyVeedPlimit1 : _vpyVeedPlimit0)}, {(_vpyVeedIndividualPlimit ? _vpyVeedPlimit2 : _vpyVeedPlimit0)}], mlimit=[{_vpyVeedMlimit0}, {(_vpyVeedIndividualMlimit ? _vpyVeedMlimit1 : _vpyVeedMlimit0)}, {(_vpyVeedIndividualMlimit ? _vpyVeedMlimit2 : _vpyVeedMlimit0)}])"])
        : LangProviderBase.NAText;
    public string VpyVeedFilterDisplay => BuildPluginLoadDisplay(VpyVeedFilter);
    private void NotifyVeedProperties() => NotifyProperties(
        nameof(AvsVeedRad), nameof(AvsVeedStr), nameof(AvsVeedRy), nameof(AvsVeedGu),
        nameof(AvsVeedBv), nameof(AvsVeedPry), nameof(AvsVeedPgu), nameof(AvsVeedPbv),
        nameof(AvsVeedIndividualPlimit), nameof(AvsVeedHasPlane),
        nameof(AvsVeedFilter), nameof(AvsVeedFilterDisplay), nameof(VpyVeedStr),
        nameof(VpyVeedRad), nameof(VpyVeedPlane0), nameof(VpyVeedPlane1),
        nameof(VpyVeedPlane2), nameof(VpyVeedPlimit0), nameof(VpyVeedPlimit1),
        nameof(VpyVeedPlimit2), nameof(VpyVeedMlimit0), nameof(VpyVeedMlimit1),
        nameof(VpyVeedMlimit2), nameof(VpyVeedIndividualPlimit),
        nameof(VpyVeedIndividualMlimit), nameof(VpyVeedHasPlane),
        nameof(VpyVeedFilter), nameof(VpyVeedFilterDisplay));

    // SaltPepper (AVS): opt single-select (salt/pepper/both); feedback
    // only emitted when avg and the optional-slider toggle are both on.
    private string _avsSaltPepperOpt = "both";
    private bool _avsSaltPepperUv = true, _avsSaltPepperAvg = true, _avsSaltPepperFeedbackEnabled;
    private int _avsSaltPepperFeedback = 3;
    public bool IsAvsSaltPepperSalt { get => _avsSaltPepperOpt == "salt"; set { if (value) SetAvsSaltPepperOpt("salt"); } }
    public bool IsAvsSaltPepperPepper { get => _avsSaltPepperOpt == "pepper"; set { if (value) SetAvsSaltPepperOpt("pepper"); } }
    public bool IsAvsSaltPepperBoth { get => _avsSaltPepperOpt == "both"; set { if (value) SetAvsSaltPepperOpt("both"); } }
    private void SetAvsSaltPepperOpt(string opt)
    {
        if (_avsSaltPepperOpt == opt) return;
        _avsSaltPepperOpt = opt;
        NotifySaltPepperProperties();
    }
    public bool AvsSaltPepperUv { get => _avsSaltPepperUv; set { if (SetProperty(ref _avsSaltPepperUv, value)) NotifySaltPepperProperties(); } }
    public bool AvsSaltPepperAvg { get => _avsSaltPepperAvg; set { if (SetProperty(ref _avsSaltPepperAvg, value)) NotifySaltPepperProperties(); } }
    public bool AvsSaltPepperFeedbackEnabled { get => _avsSaltPepperFeedbackEnabled; set { if (SetProperty(ref _avsSaltPepperFeedbackEnabled, value)) NotifySaltPepperProperties(); } }
    public int AvsSaltPepperFeedback { get => _avsSaltPepperFeedback; set { if (SetProperty(ref _avsSaltPepperFeedback, Math.Clamp(value, 0, 10))) NotifySaltPepperProperties(); } }
    public string AvsSaltPepperFilter => string.Join("\r\n",
        [$"LoadPlugin(\"{ManyPlusPluginPath}\")",
         $"SaltPepper(opt=\"{_avsSaltPepperOpt}\", uv={_avsSaltPepperUv.ToString().ToLowerInvariant()}, avg={_avsSaltPepperAvg.ToString().ToLowerInvariant()}{(_avsSaltPepperAvg && _avsSaltPepperFeedbackEnabled ? $", feedback={_avsSaltPepperFeedback}" : string.Empty)})"]);
    public string AvsSaltPepperFilterDisplay => BuildPluginLoadDisplay(AvsSaltPepperFilter);

    // SaltPepper (VCM): planes checked -> 3 (both), unchecked -> 0; tol 0..5.
    private bool _vpySaltPepperPlane0 = true, _vpySaltPepperPlane1 = true, _vpySaltPepperPlane2 = true;
    private int _vpySaltPepperTol = 3;
    private bool _vpySaltPepperAvg = true;
    public bool VpySaltPepperPlane0 { get => _vpySaltPepperPlane0; set { if (SetProperty(ref _vpySaltPepperPlane0, value)) NotifySaltPepperProperties(); } }
    public bool VpySaltPepperPlane1 { get => _vpySaltPepperPlane1; set { if (SetProperty(ref _vpySaltPepperPlane1, value)) NotifySaltPepperProperties(); } }
    public bool VpySaltPepperPlane2 { get => _vpySaltPepperPlane2; set { if (SetProperty(ref _vpySaltPepperPlane2, value)) NotifySaltPepperProperties(); } }
    public int VpySaltPepperTol { get => _vpySaltPepperTol; set { if (SetProperty(ref _vpySaltPepperTol, Math.Clamp(value, 0, 5))) NotifySaltPepperProperties(); } }
    public bool VpySaltPepperAvg { get => _vpySaltPepperAvg; set { if (SetProperty(ref _vpySaltPepperAvg, value)) NotifySaltPepperProperties(); } }
    public bool VpySaltPepperHasPlane => _vpySaltPepperPlane0 || _vpySaltPepperPlane1 || _vpySaltPepperPlane2;
    public string VpySaltPepperFilter => VpySaltPepperHasPlane ? string.Join("\r\n",
        [$"core.std.LoadPlugin(r\"{VcmPluginPath}\")",
         $"src = core.vcm.SaltPepper(src, planes=[{(_vpySaltPepperPlane0 ? 3 : 0)}, {(_vpySaltPepperPlane1 ? 3 : 0)}, {(_vpySaltPepperPlane2 ? 3 : 0)}], tol={_vpySaltPepperTol}, avg={(_vpySaltPepperAvg ? 1 : 0)})"])
        : LangProviderBase.NAText;
    public string VpySaltPepperFilterDisplay => BuildPluginLoadDisplay(VpySaltPepperFilter);
    private void NotifySaltPepperProperties() => NotifyProperties(
        nameof(IsAvsSaltPepperSalt), nameof(IsAvsSaltPepperPepper), nameof(IsAvsSaltPepperBoth),
        nameof(AvsSaltPepperUv), nameof(AvsSaltPepperAvg), nameof(AvsSaltPepperFeedbackEnabled),
        nameof(AvsSaltPepperFeedback), nameof(AvsSaltPepperFilter), nameof(AvsSaltPepperFilterDisplay),
        nameof(VpySaltPepperPlane0), nameof(VpySaltPepperPlane1), nameof(VpySaltPepperPlane2),
        nameof(VpySaltPepperTol), nameof(VpySaltPepperAvg), nameof(VpySaltPepperHasPlane),
        nameof(VpySaltPepperFilter), nameof(VpySaltPepperFilterDisplay));

    public bool CanInsertAvsRotateFilter => RotateMode > 0;
    public bool CanInsertVpyRotateFilter => RotateMode > 0;

    public static string Hqdn3dLumaSpatialLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dLumaSpatialLabel"];
    public static string Hqdn3dChromaSpatialEnabledLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dChromaSpatialEnabledLabel"];
    public static string Hqdn3dChromaSpatialLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dChromaSpatialLabel"];
    public static string Hqdn3dLumaTemporalEnabledLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dLumaTemporalEnabledLabel"];
    public static string Hqdn3dLumaTemporalLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dLumaTemporalLabel"];
    public static string Hqdn3dChromaTemporalEnabledLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dChromaTemporalEnabledLabel"];
    public static string Hqdn3dChromaTemporalLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.Hqdn3dChromaTemporalLabel"];

    public static int Hqdn3dSpatialMinimum => Hqdn3dSpatialMinimumValue;
    public static int Hqdn3dSpatialMaximum => Hqdn3dSpatialMaximumValue;
    public static int Hqdn3dTemporalMinimum => Hqdn3dTemporalMinimumValue;
    public static int Hqdn3dTemporalMaximum => Hqdn3dTemporalMaximumValue;
    public static int Hqdn3dChromaTemporalMinimum => Hqdn3dHalfTickMinimumValue;
    public static int Hqdn3dChromaTemporalMaximum => Hqdn3dHalfTickMaximumValue;

    private static readonly List<int> Hqdn3dSpatialTickValuesList =
        GenerateTickValues(Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue, 5);
    private static readonly List<int> Hqdn3dTemporalTickValuesList =
        GenerateTickValues(Hqdn3dTemporalMinimumValue, Hqdn3dTemporalMaximumValue, 5);
    // Even half-unit ticks map 1.0..30.0 onto 2..60 so labels stay on whole values.
    private static readonly List<int> Hqdn3dChromaTemporalTickValuesList =
        [.. GenerateTickValues(1, Hqdn3dTemporalMaximumValue, 5).Select(value => value * 2)];
    private static readonly List<string> Hqdn3dSpatialTickLabelsList =
        [.. Hqdn3dSpatialTickValuesList.Select(FormatHqdn3dValue)];
    private static readonly List<string> Hqdn3dTemporalTickLabelsList =
        [.. Hqdn3dTemporalTickValuesList.Select(FormatHqdn3dValue)];
    private static readonly List<string> Hqdn3dChromaTemporalTickLabelsList =
        [.. Hqdn3dChromaTemporalTickValuesList.Select(FormatHqdn3dHalfTick)];

    public static List<int> Hqdn3dSpatialTickValues => Hqdn3dSpatialTickValuesList;
    public static List<int> Hqdn3dTemporalTickValues => Hqdn3dTemporalTickValuesList;
    public static List<int> Hqdn3dChromaTemporalTickValues => Hqdn3dChromaTemporalTickValuesList;
    public static List<string> Hqdn3dSpatialTickLabels => Hqdn3dSpatialTickLabelsList;
    public static List<string> Hqdn3dTemporalTickLabels => Hqdn3dTemporalTickLabelsList;
    public static List<string> Hqdn3dChromaTemporalTickLabels => Hqdn3dChromaTemporalTickLabelsList;

    private static string FormatHqdn3dValue(int value) => FormatTrimmedDecimal(value);
    private static string FormatHqdn3dHalfTick(int tick) => FormatTrimmedDecimal(tick * Hqdn3dHalfTickScale);

    public int AvsHqdn3dLumaSpatial
    {
        get => _avsHqdn3dLumaSpatial;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue);
            if (!SetProperty(ref _avsHqdn3dLumaSpatial, clamped)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    // Only ls is written unconditionally: hqdn3d derives cs/lt/ct from it, so each stays a
    // manual override that the checkbox reveals, seeded with the derived value.
    public bool AvsHqdn3dChromaSpatialEnabled
    {
        get => _avsHqdn3dChromaSpatialEnabled;
        set
        {
            if (!SetProperty(ref _avsHqdn3dChromaSpatialEnabled, value)) return;
            if (value)
                SetProperty(ref _avsHqdn3dChromaSpatial, GetHqdn3dChromaSpatialDefault(AvsHqdn3dLumaSpatial),
                    nameof(AvsHqdn3dChromaSpatial));
            NotifyAvsHqdn3dProperties();
        }
    }

    public int AvsHqdn3dChromaSpatial
    {
        get => _avsHqdn3dChromaSpatial;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue);
            if (!SetProperty(ref _avsHqdn3dChromaSpatial, clamped)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public bool AvsHqdn3dLumaTemporalEnabled
    {
        get => _avsHqdn3dLumaTemporalEnabled;
        set
        {
            if (!SetProperty(ref _avsHqdn3dLumaTemporalEnabled, value)) return;
            if (value)
                SetProperty(ref _avsHqdn3dLumaTemporal, GetHqdn3dLumaTemporalDefault(AvsHqdn3dLumaSpatial),
                    nameof(AvsHqdn3dLumaTemporal));
            NotifyAvsHqdn3dProperties();
        }
    }

    public int AvsHqdn3dLumaTemporal
    {
        get => _avsHqdn3dLumaTemporal;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dTemporalMinimumValue, Hqdn3dTemporalMaximumValue);
            if (!SetProperty(ref _avsHqdn3dLumaTemporal, clamped)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public bool AvsHqdn3dChromaTemporalEnabled
    {
        get => _avsHqdn3dChromaTemporalEnabled;
        set
        {
            if (!SetProperty(ref _avsHqdn3dChromaTemporalEnabled, value)) return;
            if (value)
                SetProperty(ref _avsHqdn3dChromaTemporalTicks, GetAvsHqdn3dChromaTemporalDefaultTicks(),
                    nameof(AvsHqdn3dChromaTemporalTicks));
            NotifyAvsHqdn3dProperties();
        }
    }

    /// <summary>Half-unit slider ticks for ct: 2..60 maps to 1.0..30.0 in 0.5 steps.</summary>
    public int AvsHqdn3dChromaTemporalTicks
    {
        get => _avsHqdn3dChromaTemporalTicks;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dHalfTickMinimumValue, Hqdn3dHalfTickMaximumValue);
            if (!SetProperty(ref _avsHqdn3dChromaTemporalTicks, clamped)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public bool AvsHqdn3dApplyY
    {
        get => _avsHqdn3dApplyY;
        set
        {
            if (!SetProperty(ref _avsHqdn3dApplyY, value)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public bool AvsHqdn3dApplyU
    {
        get => _avsHqdn3dApplyU;
        set
        {
            if (!SetProperty(ref _avsHqdn3dApplyU, value)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public bool AvsHqdn3dApplyV
    {
        get => _avsHqdn3dApplyV;
        set
        {
            if (!SetProperty(ref _avsHqdn3dApplyV, value)) return;
            NotifyAvsHqdn3dProperties();
        }
    }

    public string AvsHqdn3dLumaSpatialText => FormatHqdn3dValue(AvsHqdn3dLumaSpatial);
    public string AvsHqdn3dChromaSpatialText => FormatHqdn3dValue(AvsHqdn3dChromaSpatial);
    public string AvsHqdn3dLumaTemporalText => FormatHqdn3dValue(AvsHqdn3dLumaTemporal);
    public string AvsHqdn3dChromaTemporalText => FormatHqdn3dHalfTick(AvsHqdn3dChromaTemporalTicks);

    private string AviSynthHqdn3dChain
    {
        get
        {
            string chain = $"hqdn3d(ls={AvsHqdn3dLumaSpatialText}";
            if (AvsHqdn3dChromaSpatialEnabled)
                chain += $", cs={AvsHqdn3dChromaSpatialText}";
            if (AvsHqdn3dLumaTemporalEnabled)
                chain += $", lt={AvsHqdn3dLumaTemporalText}";
            if (AvsHqdn3dChromaTemporalEnabled)
                chain += $", ct={AvsHqdn3dChromaTemporalText}";
            return chain +
                $", y={(AvsHqdn3dApplyY ? 3 : 2)}, u={(AvsHqdn3dApplyU ? 3 : 2)}, v={(AvsHqdn3dApplyV ? 3 : 2)})";
        }
    }

    private static int GetHqdn3dChromaSpatialDefault(int lumaSpatial) =>
        Math.Clamp((int)Math.Round(3.0 * lumaSpatial / 4.0, MidpointRounding.AwayFromZero),
            Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue);

    private static int GetHqdn3dLumaTemporalDefault(int lumaSpatial) =>
        Math.Clamp((int)Math.Round(6.0 * lumaSpatial / 4.0, MidpointRounding.AwayFromZero),
            Hqdn3dTemporalMinimumValue, Hqdn3dTemporalMaximumValue);

    private static int GetHqdn3dChromaTemporalDefaultTicks(int lumaSpatial, int chromaSpatial, int lumaTemporal) =>
        Math.Clamp((int)Math.Round(lumaTemporal * (double)chromaSpatial / lumaSpatial / Hqdn3dHalfTickScale,
                MidpointRounding.AwayFromZero),
            Hqdn3dHalfTickMinimumValue, Hqdn3dHalfTickMaximumValue);

    private int GetAvsHqdn3dChromaTemporalDefaultTicks()
    {
        int chromaSpatial = AvsHqdn3dChromaSpatialEnabled
            ? AvsHqdn3dChromaSpatial
            : GetHqdn3dChromaSpatialDefault(AvsHqdn3dLumaSpatial);
        int lumaTemporal = AvsHqdn3dLumaTemporalEnabled
            ? AvsHqdn3dLumaTemporal
            : GetHqdn3dLumaTemporalDefault(AvsHqdn3dLumaSpatial);
        return GetHqdn3dChromaTemporalDefaultTicks(AvsHqdn3dLumaSpatial, chromaSpatial, lumaTemporal);
    }

    public string AviSynthHqdn3dDsnoiseFilterDisplay => BuildPluginLoadDisplay(AviSynthHqdn3dDenoiseFilter);
    public string AviSynthHqdn3dDenoiseFilter
    {
        get
        {
            string pluginsDir = Environment.Is64BitProcess
                ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
                : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
            string hqdn3dPath = Path.Combine(pluginsDir, "hqdn3d.dll");
            return $"LoadPlugin(\"{hqdn3dPath}\")\r\n{AviSynthHqdn3dChain}";
        }
    }

    public int FFmpegHqdn3dLumaSpatial
    {
        get => _ffmpegHqdn3dLumaSpatial;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue);
            if (!SetProperty(ref _ffmpegHqdn3dLumaSpatial, clamped)) return;
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public bool FFmpegHqdn3dChromaSpatialEnabled
    {
        get => _ffmpegHqdn3dChromaSpatialEnabled;
        set
        {
            if (!SetProperty(ref _ffmpegHqdn3dChromaSpatialEnabled, value)) return;
            if (value)
                SetProperty(ref _ffmpegHqdn3dChromaSpatial, GetHqdn3dChromaSpatialDefault(FFmpegHqdn3dLumaSpatial),
                    nameof(FFmpegHqdn3dChromaSpatial));
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public int FFmpegHqdn3dChromaSpatial
    {
        get => _ffmpegHqdn3dChromaSpatial;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dSpatialMinimumValue, Hqdn3dSpatialMaximumValue);
            if (!SetProperty(ref _ffmpegHqdn3dChromaSpatial, clamped)) return;
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public bool FFmpegHqdn3dLumaTmpEnabled
    {
        get => _ffmpegHqdn3dLumaTmpEnabled;
        set
        {
            if (!SetProperty(ref _ffmpegHqdn3dLumaTmpEnabled, value)) return;
            if (value)
                SetProperty(ref _ffmpegHqdn3dLumaTmp, GetHqdn3dLumaTemporalDefault(FFmpegHqdn3dLumaSpatial),
                    nameof(FFmpegHqdn3dLumaTmp));
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public int FFmpegHqdn3dLumaTmp
    {
        get => _ffmpegHqdn3dLumaTmp;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dTemporalMinimumValue, Hqdn3dTemporalMaximumValue);
            if (!SetProperty(ref _ffmpegHqdn3dLumaTmp, clamped)) return;
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public bool FFmpegHqdn3dChromaTmpEnabled
    {
        get => _ffmpegHqdn3dChromaTmpEnabled;
        set
        {
            if (!SetProperty(ref _ffmpegHqdn3dChromaTmpEnabled, value)) return;
            if (value)
            {
                SetProperty(ref _ffmpegHqdn3dChromaTmpTicks, GetFFmpegHqdn3dChromaTmpDefaultTicks(),
                    nameof(FFmpegHqdn3dChromaTmpTicks));
            }
            NotifyFFmpegHqdn3dProperties();
        }
    }

    /// <summary>Half-unit slider ticks for chroma_tmp: 2..60 maps to 1.0..30.0 in 0.5 steps.</summary>
    public int FFmpegHqdn3dChromaTmpTicks
    {
        get => _ffmpegHqdn3dChromaTmpTicks;
        set
        {
            int clamped = Math.Clamp(value, Hqdn3dHalfTickMinimumValue, Hqdn3dHalfTickMaximumValue);
            if (!SetProperty(ref _ffmpegHqdn3dChromaTmpTicks, clamped)) return;
            NotifyFFmpegHqdn3dProperties();
        }
    }

    public string FFmpegHqdn3dLumaSpatialText => FormatHqdn3dValue(FFmpegHqdn3dLumaSpatial);
    public string FFmpegHqdn3dChromaSpatialText => FormatHqdn3dValue(FFmpegHqdn3dChromaSpatial);
    public string FFmpegHqdn3dLumaTmpText => FormatHqdn3dValue(FFmpegHqdn3dLumaTmp);
    public string FFmpegHqdn3dChromaTmpText => FormatHqdn3dHalfTick(FFmpegHqdn3dChromaTmpTicks);

    private int GetFFmpegHqdn3dChromaTmpDefaultTicks()
    {
        int chromaSpatial = FFmpegHqdn3dChromaSpatialEnabled
            ? FFmpegHqdn3dChromaSpatial
            : GetHqdn3dChromaSpatialDefault(FFmpegHqdn3dLumaSpatial);
        int lumaTmp = FFmpegHqdn3dLumaTmpEnabled
            ? FFmpegHqdn3dLumaTmp
            : GetHqdn3dLumaTemporalDefault(FFmpegHqdn3dLumaSpatial);
        return GetHqdn3dChromaTemporalDefaultTicks(FFmpegHqdn3dLumaSpatial, chromaSpatial, lumaTmp);
    }

    private string FFmpegHqdn3dFilterChain
    {
        get
        {
            string chain = $"hqdn3d=luma_spatial={FFmpegHqdn3dLumaSpatialText}";
            if (FFmpegHqdn3dChromaSpatialEnabled)
                chain += $":chroma_spatial={FFmpegHqdn3dChromaSpatialText}";
            if (FFmpegHqdn3dLumaTmpEnabled)
                chain += $":luma_tmp={FFmpegHqdn3dLumaTmpText}";
            if (FFmpegHqdn3dChromaTmpEnabled)
                chain += $":chroma_tmp={FFmpegHqdn3dChromaTmpText}";
            return chain;
        }
    }

    public string FFmpegHqdn3dDenoiseFilter => $"-filter:v \"{FFmpegHqdn3dFilterChain}\"";
    public string FFmpegHqdn3dDenoiseFilterDisplay => FFmpegHqdn3dFilterChain;

    private void NotifyAvsHqdn3dProperties()
    {
        NotifyProperties(
            nameof(AvsHqdn3dLumaSpatial),
            nameof(AvsHqdn3dChromaSpatialEnabled),
            nameof(AvsHqdn3dChromaSpatial),
            nameof(AvsHqdn3dLumaTemporalEnabled),
            nameof(AvsHqdn3dLumaTemporal),
            nameof(AvsHqdn3dChromaTemporalEnabled),
            nameof(AvsHqdn3dChromaTemporalTicks),
            nameof(AvsHqdn3dApplyY),
            nameof(AvsHqdn3dApplyU),
            nameof(AvsHqdn3dApplyV),
            nameof(AvsHqdn3dLumaSpatialText),
            nameof(AvsHqdn3dChromaSpatialText),
            nameof(AvsHqdn3dLumaTemporalText),
            nameof(AvsHqdn3dChromaTemporalText),
            nameof(AviSynthHqdn3dDenoiseFilter),
            nameof(AviSynthHqdn3dDsnoiseFilterDisplay),
            nameof(SelectedDenoiseFilter),
            nameof(SelectedDenoiseFilterDisplay));
    }

    private void NotifyFFmpegHqdn3dProperties()
    {
        NotifyProperties(
            nameof(FFmpegHqdn3dLumaSpatial),
            nameof(FFmpegHqdn3dChromaSpatialEnabled),
            nameof(FFmpegHqdn3dChromaSpatial),
            nameof(FFmpegHqdn3dLumaTmpEnabled),
            nameof(FFmpegHqdn3dLumaTmp),
            nameof(FFmpegHqdn3dChromaTmpEnabled),
            nameof(FFmpegHqdn3dChromaTmpTicks),
            nameof(FFmpegHqdn3dLumaSpatialText),
            nameof(FFmpegHqdn3dChromaSpatialText),
            nameof(FFmpegHqdn3dLumaTmpText),
            nameof(FFmpegHqdn3dChromaTmpText),
            nameof(FFmpegHqdn3dDenoiseFilter),
            nameof(FFmpegHqdn3dDenoiseFilterDisplay),
            nameof(FFmpegHqdn3dFullChainFilter),
            nameof(SelectedDenoiseFilter),
            nameof(SelectedDenoiseFilterDisplay));
    }
    public string AviSynthAssRenderFilter =>
        "SupTitle(\"x:\\path\\to\\DVD_BDMV.sup\", forcedOnly=false)\r\n" +
        "assrender(\"x:\\path\\to\\subtitle.ass\", scale=1.0, frame_width=" +
        FormatAviSynthAssRenderDimension(SourceWidth, "width") +
        ", frame_height=" +
        FormatAviSynthAssRenderDimension(SourceHeight, "height") +
        ", dar=" + SourceDar +
        ", sar=" + SourceSar +
        ")";
    public static string VapourSynthSubtitleFilter =>
        "src = core.sub.ImageFile(src, file=r\"X:\\path\\to\\DVD_BDMV.sup\", gray=False)\r\n" +
        "src = core.sub.TextFile(src, file=r\"X:\\path\\to\\subtitle.ass\", fontdir=r\"Y:\\dir\\of\\fonts\")";
    private string VSZipCLUnavailableFilter
    {
        get
        {
            if (!LibImportProviderM.IsOpenCLAvailable) return $"{LangProviderBase.NAText} (!OpenCL)";

            // isSrcYuvRGBOrGray
            if (!FFProbePixelFormatRules.IsYuvRgbOrGray(_sourceFormat))
                return $"{LangProviderBase.NAText} (!YUV/RGB/Gray Colorspace)";

            return string.Empty;
        }
    }

    // vszipcl only supports 8 (int), 16 (int, half), 32 (float).
    private static int GetVSZipCLTargetBitDepth(int sourceBitDepth) => sourceBitDepth switch
    {
        8 or 16 or 32 => 0,
        > 0 and < 8 => 8,
        > 8 and < 16 => 16,
        > 16 => 32,
        _ => 0
    };

    private int VSZipCLDeviceIdValue =>
        int.TryParse(_vszipclDeviceId, out int parsed) && parsed >= 0 ? parsed : 0;

    // fmtconv load with the hasattr guard, only when the source needs a bit depth wrapper.
    private string BuildVSZipCLFmtConvLoad()
    {
        if (GetVSZipCLTargetBitDepth(_sourceBitDepth) == 0)
            return string.Empty;

        string pluginsDir = BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");
        string fmtconvDllPath = Path.Combine(pluginsDir, "fmtconv.dll");
        return $"if not hasattr(core, 'fmtc'):\r\n    core.std.LoadPlugin(r\"{fmtconvDllPath}\")";
    }

    private string BuildVSZipCLLoadFilter()
    {
        string pluginsDir = BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");
        string loadVszipcl = $"core.std.LoadPlugin(r\"{Path.Combine(pluginsDir, "vszipcl.dll")}\")";
        string fmtconvLoad = BuildVSZipCLFmtConvLoad();
        return fmtconvLoad.Length == 0 ? loadVszipcl : $"{loadVszipcl}\r\n{fmtconvLoad}";
    }

    // Each VS-zipcl row carries its own plugin load lines and bit-depth wrapper when the
    // source format is not native to vszipcl, so any row stays self-contained regardless of
    // which functional section it is inserted from. AppendScriptFilter drops duplicate loads.
    private string BuildVSZipCLFilterWithLoad(string filter)
    {
        string unavailable = VSZipCLUnavailableFilter;
        if (unavailable.Length > 0) return unavailable;

        int targetBpp = GetVSZipCLTargetBitDepth(_sourceBitDepth);
        string wrappedFilter = targetBpp != 0 && _sourceBitDepth > 0 && _sourceBitDepth != targetBpp
            ? $"src = core.fmtc.bitdepth(src, bits={targetBpp})\r\n{filter}\r\n" +
              $"src = core.fmtc.bitdepth(src, bits={_sourceBitDepth})"
            : filter;
        return $"{BuildVSZipCLLoadFilter()}\r\n{wrappedFilter}";
    }

    private static readonly List<int> VSZipCLNumStreamsTickValuesList =
        GenerateTickValues(VSZipCLNumStreamsMinimum, VSZipCLNumStreamsMaximum, 5);
    private static readonly List<int> VSZipCLDebandIterationsTickValuesList =
        GenerateTickValues(VSZipCLDebandIterationsMinimum, VSZipCLDebandIterationsMaximum, 5);
    private static readonly List<int> VSZipCLDebandThresholdTickValuesList =
        GenerateTickValues(VSZipCLDebandThresholdMinimumTick, VSZipCLDebandThresholdMaximumTick, 5);
    private static readonly List<int> VSZipCLDebandRadiusTickValuesList =
        GenerateTickValues(VSZipCLDebandRadiusMinimumTick, VSZipCLDebandRadiusMaximumTick, 5);
    private static readonly List<int> VSZipCLDebandGrainTickValuesList =
        GenerateTickValues(VSZipCLDebandGrainMinimumTick, VSZipCLDebandGrainMaximumTick, 5);
    private static readonly List<int> VSZipCLDebandDitherAlgoTickValuesList =
        [VSZipCLDebandDitherAlgoMinimum, 1, 2, VSZipCLDebandDitherAlgoMaximum];
    private static readonly List<int> VSZipCLNLMeansTemporalRadiusTickValuesList =
        GenerateTickValues(VSZipCLNLMeansTemporalRadiusMinimum, VSZipCLNLMeansTemporalRadiusMaximum, 5);
    private static readonly List<int> VSZipCLNLMeansSpatialRadiusTickValuesList =
        GenerateTickValues(VSZipCLNLMeansSpatialRadiusMinimum, VSZipCLNLMeansSpatialRadiusMaximum, 5);
    private static readonly List<int> VSZipCLNLMeansPatchRadiusTickValuesList =
        GenerateTickValues(VSZipCLNLMeansPatchRadiusMinimum, VSZipCLNLMeansPatchRadiusMaximum, 5);
    private static readonly List<int> VSZipCLNLMeansStrengthTickValuesList =
        GenerateTickValues(VSZipCLNLMeansStrengthMinimumTick, VSZipCLNLMeansStrengthMaximumTick, 5);
    private static readonly List<int> VSZipCLNLMeansWModeTickValuesList =
        [VSZipCLNLMeansWModeMinimum, 1, 2, VSZipCLNLMeansWModeMaximum];
    private static readonly List<int> VSZipCLNLMeansWRefTickValuesList =
        GenerateTickValues(VSZipCLNLMeansWRefMinimumTick, VSZipCLNLMeansWRefMaximumTick, 5);
    private static readonly List<int> VSZipCLGaussBlurSigmaTickValuesList =
        GenerateTickValues(VSZipCLGaussBlurSigmaMinimumTick, VSZipCLGaussBlurSigmaMaximumTick, 5);
    private static readonly List<string> VSZipCLNumStreamsTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLNumStreamsTickValuesList);
    private static readonly List<string> VSZipCLDebandIterationsTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLDebandIterationsTickValuesList);
    private static readonly List<string> VSZipCLDebandThresholdTickLabelsList =
        GenerateScaledTickLabels(VSZipCLDebandThresholdTickValuesList, VSZipCLDebandFloatScale);
    private static readonly List<string> VSZipCLDebandRadiusTickLabelsList =
        GenerateScaledTickLabels(VSZipCLDebandRadiusTickValuesList, VSZipCLDebandFloatScale);
    private static readonly List<string> VSZipCLDebandGrainTickLabelsList =
        GenerateScaledTickLabels(VSZipCLDebandGrainTickValuesList, VSZipCLDebandFloatScale);
    private static readonly List<string> VSZipCLNLMeansTemporalRadiusTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLNLMeansTemporalRadiusTickValuesList);
    private static readonly List<string> VSZipCLNLMeansSpatialRadiusTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLNLMeansSpatialRadiusTickValuesList);
    private static readonly List<string> VSZipCLNLMeansPatchRadiusTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLNLMeansPatchRadiusTickValuesList);
    private static readonly List<string> VSZipCLNLMeansStrengthTickLabelsList =
        GenerateScaledTickLabels(VSZipCLNLMeansStrengthTickValuesList, VSZipCLNLMeansFloatScale);
    private static readonly List<string> VSZipCLNLMeansWModeTickLabelsList =
        GenerateIntegerTickLabels(VSZipCLNLMeansWModeTickValuesList);
    private static readonly List<string> VSZipCLNLMeansWRefTickLabelsList =
        GenerateScaledTickLabels(VSZipCLNLMeansWRefTickValuesList, VSZipCLNLMeansFloatScale);
    private static readonly List<string> VSZipCLGaussBlurSigmaTickLabelsList =
        GenerateScaledTickLabels(VSZipCLGaussBlurSigmaTickValuesList, VSZipCLGaussBlurSigmaScale);

    private static List<string> GenerateIntegerTickLabels(IEnumerable<int> values) =>
        [.. values.Select(value => value.ToString(CultureInfo.InvariantCulture))];

    public static List<int> VSZipCLNumStreamsTickValues => VSZipCLNumStreamsTickValuesList;
    public static List<string> VSZipCLNumStreamsTickLabels => VSZipCLNumStreamsTickLabelsList;
    public static List<int> VSZipCLDebandIterationsTickValues => VSZipCLDebandIterationsTickValuesList;
    public static List<string> VSZipCLDebandIterationsTickLabels => VSZipCLDebandIterationsTickLabelsList;
    public static List<int> VSZipCLDebandThresholdTickValues => VSZipCLDebandThresholdTickValuesList;
    public static List<string> VSZipCLDebandThresholdTickLabels => VSZipCLDebandThresholdTickLabelsList;
    public static List<int> VSZipCLDebandRadiusTickValues => VSZipCLDebandRadiusTickValuesList;
    public static List<string> VSZipCLDebandRadiusTickLabels => VSZipCLDebandRadiusTickLabelsList;
    public static List<int> VSZipCLDebandGrainTickValues => VSZipCLDebandGrainTickValuesList;
    public static List<string> VSZipCLDebandGrainTickLabels => VSZipCLDebandGrainTickLabelsList;
    public static List<int> VSZipCLDebandDitherAlgoTickValues => VSZipCLDebandDitherAlgoTickValuesList;

    // The dither algo slider shows dithering mode names (0..3) in the tick labels and hover
    // text instead of the raw integer; names are localized like TAAmbkMType's mask kernel names.
    public List<string> VSZipCLDebandDitherAlgoTickLabels =>
        [.. VSZipCLDebandDitherAlgoTickValuesList.Select(VSZipCLDebandDitherAlgoName)];

    public string VSZipCLDebandDitherAlgoText => VSZipCLDebandDitherAlgoName(VSZipCLDebandDitherAlgo);

    private string VSZipCLDebandDitherAlgoName(int algo) => algo switch
    {
        0 => VSZipCLDebandDitherAlgoBlueNoiseLabel,
        1 => VSZipCLDebandDitherAlgoOrderedBayerLabel,
        2 => VSZipCLDebandDitherAlgoOrderedFixedLabel,
        3 => VSZipCLDebandDitherAlgoWhiteNoiseLabel,
        _ => algo.ToString(CultureInfo.InvariantCulture)
    };
    public static List<int> VSZipCLNLMeansTemporalRadiusTickValues => VSZipCLNLMeansTemporalRadiusTickValuesList;
    public static List<string> VSZipCLNLMeansTemporalRadiusTickLabels => VSZipCLNLMeansTemporalRadiusTickLabelsList;
    public static List<int> VSZipCLNLMeansSpatialRadiusTickValues => VSZipCLNLMeansSpatialRadiusTickValuesList;
    public static List<string> VSZipCLNLMeansSpatialRadiusTickLabels => VSZipCLNLMeansSpatialRadiusTickLabelsList;
    public static List<int> VSZipCLNLMeansPatchRadiusTickValues => VSZipCLNLMeansPatchRadiusTickValuesList;
    public static List<string> VSZipCLNLMeansPatchRadiusTickLabels => VSZipCLNLMeansPatchRadiusTickLabelsList;
    public static List<int> VSZipCLNLMeansStrengthTickValues => VSZipCLNLMeansStrengthTickValuesList;
    public static List<string> VSZipCLNLMeansStrengthTickLabels => VSZipCLNLMeansStrengthTickLabelsList;
    public static List<int> VSZipCLNLMeansWModeTickValues => VSZipCLNLMeansWModeTickValuesList;
    public static List<string> VSZipCLNLMeansWModeTickLabels => VSZipCLNLMeansWModeTickLabelsList;
    public static List<int> VSZipCLNLMeansWRefTickValues => VSZipCLNLMeansWRefTickValuesList;
    public static List<string> VSZipCLNLMeansWRefTickLabels => VSZipCLNLMeansWRefTickLabelsList;
    public static List<int> VSZipCLGaussBlurSigmaTickValues => VSZipCLGaussBlurSigmaTickValuesList;
    public static List<string> VSZipCLGaussBlurSigmaTickLabels => VSZipCLGaussBlurSigmaTickLabelsList;

    public static string VSZipCLNumStreamsLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNumStreamsLabel"];
    public static string VSZipCLDebandIterationsLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandIterationsLabel"];
    public static string VSZipCLDebandThresholdLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandThresholdLabel"];
    public static string VSZipCLDebandRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandRadiusLabel"];
    public static string VSZipCLDebandGrainLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandGrainLabel"];
    public static string VSZipCLDebandDitherLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherLabel"];
    public static string VSZipCLDebandDitherAlgoLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherAlgoLabel"];
    public static string VSZipCLDebandDitherAlgoBlueNoiseLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherAlgoBlueNoise"];
    public static string VSZipCLDebandDitherAlgoOrderedBayerLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherAlgoOrderedBayer"];
    public static string VSZipCLDebandDitherAlgoOrderedFixedLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherAlgoOrderedFixed"];
    public static string VSZipCLDebandDitherAlgoWhiteNoiseLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandDitherAlgoWhiteNoise"];
    public static string VSZipCLDebandPlanesLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandPlanesLabel"];
    public static string VSZipCLNLMeansTemporalRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansTemporalRadiusLabel"];
    public static string VSZipCLNLMeansSpatialRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansSpatialRadiusLabel"];
    public static string VSZipCLNLMeansPatchRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansPatchRadiusLabel"];
    public static string VSZipCLNLMeansStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansStrengthLabel"];
    public static string VSZipCLNLMeansWModeLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansWModeLabel"];
    public static string VSZipCLNLMeansWRefLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansWRefLabel"];
    public static string VSZipCLNLMeansChannelsLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansChannelsLabel"];
    public static string VSZipCLGaussBlurSigmaLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclGaussBlurSigmaLabel"];

    public int VSZipCLNumStreams
    {
        get => _vszipclNumStreams;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLNumStreamsMinimum, VSZipCLNumStreamsMaximum);
            if (!SetProperty(ref _vszipclNumStreams, clamped)) return;
            NotifyVSZipCLFilterProperties();
        }
    }

    public int VSZipCLDebandIterations
    {
        get => _vszipclDebandIterations;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLDebandIterationsMinimum, VSZipCLDebandIterationsMaximum);
            if (!SetProperty(ref _vszipclDebandIterations, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    public int VSZipCLDebandThreshold
    {
        get => _vszipclDebandThreshold;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLDebandThresholdMinimumTick, VSZipCLDebandThresholdMaximumTick);
            if (!SetProperty(ref _vszipclDebandThreshold, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLDebandThresholdText));
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    public string VSZipCLDebandThresholdText =>
        FormatTrimmedDecimal(VSZipCLDebandThreshold * VSZipCLDebandFloatScale);

    public int VSZipCLDebandRadius
    {
        get => _vszipclDebandRadius;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLDebandRadiusMinimumTick, VSZipCLDebandRadiusMaximumTick);
            if (!SetProperty(ref _vszipclDebandRadius, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLDebandRadiusText));
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    public string VSZipCLDebandRadiusText =>
        FormatTrimmedDecimal(VSZipCLDebandRadius * VSZipCLDebandFloatScale);

    public int VSZipCLDebandGrain
    {
        get => _vszipclDebandGrain;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLDebandGrainMinimumTick, VSZipCLDebandGrainMaximumTick);
            if (!SetProperty(ref _vszipclDebandGrain, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLDebandGrainText));
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    public string VSZipCLDebandGrainText =>
        FormatTrimmedDecimal(VSZipCLDebandGrain * VSZipCLDebandFloatScale);

    public int VSZipCLDebandDitherAlgo
    {
        get => _vszipclDebandDitherAlgo;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLDebandDitherAlgoMinimum, VSZipCLDebandDitherAlgoMaximum);
            if (!SetProperty(ref _vszipclDebandDitherAlgo, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    public bool VSZipCLDebandDither
    {
        get => _vszipclDebandDither;
        set
        {
            if (!SetProperty(ref _vszipclDebandDither, value)) return;
            _vszipclDebandDitherExplicit = value != VSZipCLDebandDitherDefault;
            NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        }
    }

    private int VSZipCLWorkingBitDepth
    {
        get
        {
            int targetBitDepth = GetVSZipCLTargetBitDepth(_sourceBitDepth);
            return targetBitDepth > 0 ? targetBitDepth : _sourceBitDepth;
        }
    }

    private bool VSZipCLDebandDitherDefault =>
        VSZipCLWorkingBitDepth == 8 || VSZipCLWorkingBitDepth <= 0;

    public bool IsVSZipCLDebandPlane0
    {
        get => _vszipclDebandPlane0;
        set => SetVSZipCLDebandPlane(0, value);
    }

    public bool IsVSZipCLDebandPlane1
    {
        get => _vszipclDebandPlane1;
        set => SetVSZipCLDebandPlane(1, value);
    }

    public bool IsVSZipCLDebandPlane2
    {
        get => _vszipclDebandPlane2;
        set => SetVSZipCLDebandPlane(2, value);
    }

    public bool IsVSZipCLDebandPlane3
    {
        get => _vszipclDebandPlane3;
        set => SetVSZipCLDebandPlane(3, value);
    }

    public bool IsVSZipCLDebandPlane1Available => SourcePlaneCount >= 2;
    public bool IsVSZipCLDebandPlane2Available => SourcePlaneCount >= 3;
    public bool IsVSZipCLDebandPlane3Available => SourcePlaneCount >= 4;

    /// <summary>
    /// Plane count of the frame server output, shared by every plane picker (vs-zipcl Deband, CAS).
    /// </summary>
    private int SourcePlaneCount
    {
        get
        {
            if (string.IsNullOrEmpty(_sourceFormat.Raw)) return 3;
            // RGB sources converted to YUV444 at the source filter drop alpha.
            if (IsVpyRgbConvertedToYuv) return 3;
            if (_sourceFormat.IsPackedRgb) return 3;
            if (_sourceFormat.LooksLikeGray) return _sourceFormat.HasAlpha ? 2 : 1;
            return _sourceFormat.HasAlpha ? 4 : 3;
        }
    }

    private bool IsVSZipCLDebandPlaneAvailable(int index) => index switch
    {
        0 => true,
        1 => IsVSZipCLDebandPlane1Available,
        2 => IsVSZipCLDebandPlane2Available,
        3 => IsVSZipCLDebandPlane3Available,
        _ => false
    };

    private void SetVSZipCLDebandPlane(int index, bool value)
    {
        if (!IsVSZipCLDebandPlaneAvailable(index))
        {
            OnPropertyChanged(index switch
            {
                1 => nameof(IsVSZipCLDebandPlane1),
                2 => nameof(IsVSZipCLDebandPlane2),
                3 => nameof(IsVSZipCLDebandPlane3),
                _ => nameof(IsVSZipCLDebandPlane0)
            });
            return;
        }

        if (!value && GetVSZipCLSelectedDebandPlanes().Count <= 1)
        {
            // Keep at least one plane processed so Deband never emits an empty list.
            OnPropertyChanged(index switch
            {
                0 => nameof(IsVSZipCLDebandPlane0),
                1 => nameof(IsVSZipCLDebandPlane1),
                2 => nameof(IsVSZipCLDebandPlane2),
                3 => nameof(IsVSZipCLDebandPlane3),
                _ => nameof(IsVSZipCLDebandPlane0)
            });
            return;
        }

        switch (index)
        {
            case 0: SetProperty(ref _vszipclDebandPlane0, value, nameof(IsVSZipCLDebandPlane0)); break;
            case 1: SetProperty(ref _vszipclDebandPlane1, value, nameof(IsVSZipCLDebandPlane1)); break;
            case 2: SetProperty(ref _vszipclDebandPlane2, value, nameof(IsVSZipCLDebandPlane2)); break;
            case 3: SetProperty(ref _vszipclDebandPlane3, value, nameof(IsVSZipCLDebandPlane3)); break;
        }
        NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
    }

    private List<int> GetVSZipCLSelectedDebandPlanes()
    {
        List<int> planes = [];
        if (_vszipclDebandPlane0) planes.Add(0);
        if (IsVSZipCLDebandPlane1Available && _vszipclDebandPlane1) planes.Add(1);
        if (IsVSZipCLDebandPlane2Available && _vszipclDebandPlane2) planes.Add(2);
        if (IsVSZipCLDebandPlane3Available && _vszipclDebandPlane3) planes.Add(3);
        return planes;
    }

    public int VSZipCLNLMeansTemporalRadius
    {
        get => _vszipclNLMeansTemporalRadius;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLNLMeansTemporalRadiusMinimum, VSZipCLNLMeansTemporalRadiusMaximum);
            if (!SetProperty(ref _vszipclNLMeansTemporalRadius, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public int VSZipCLNLMeansSpatialRadius
    {
        get => _vszipclNLMeansSpatialRadius;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLNLMeansSpatialRadiusMinimum, VSZipCLNLMeansSpatialRadiusMaximum);
            if (!SetProperty(ref _vszipclNLMeansSpatialRadius, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public int VSZipCLNLMeansPatchRadius
    {
        get => _vszipclNLMeansPatchRadius;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLNLMeansPatchRadiusMinimum, VSZipCLNLMeansPatchRadiusMaximum);
            if (!SetProperty(ref _vszipclNLMeansPatchRadius, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public int VSZipCLNLMeansStrength
    {
        get => _vszipclNLMeansStrength;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLNLMeansStrengthMinimumTick, VSZipCLNLMeansStrengthMaximumTick);
            if (!SetProperty(ref _vszipclNLMeansStrength, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLNLMeansStrengthText));
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public string VSZipCLNLMeansStrengthText =>
        FormatTrimmedDecimal(VSZipCLNLMeansStrength * VSZipCLNLMeansFloatScale);

    public int VSZipCLNLMeansWMode
    {
        get => _vszipclNLMeansWMode;
        set
        {
            int clamped = Math.Clamp(value, VSZipCLNLMeansWModeMinimum, VSZipCLNLMeansWModeMaximum);
            if (!SetProperty(ref _vszipclNLMeansWMode, clamped)) return;
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public int VSZipCLNLMeansWRef
    {
        get => _vszipclNLMeansWRef;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLNLMeansWRefMinimumTick, VSZipCLNLMeansWRefMaximumTick);
            if (!SetProperty(ref _vszipclNLMeansWRef, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLNLMeansWRefText));
            NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        }
    }

    public string VSZipCLNLMeansWRefText =>
        FormatTrimmedDecimal(VSZipCLNLMeansWRef * VSZipCLNLMeansFloatScale);

    // Whether the VapourSynth source filter actually delivers RGB as YUV444.
    private bool IsVpyRgbConvertedToYuv =>
        FFProbePixelFormatRules.IsRgb(_sourceFormat) && VpySourceFormat != null;

    private bool VSZipCLUsesYuv => _sourceFormat.IsYuvName || IsVpyRgbConvertedToYuv;
    private bool VSZipCLUsesYuv444 => IsVpyRgbConvertedToYuv
        || (_sourceFormat.IsYuvName
            && (_sourceFormat.Subsampling == PixelFormatSubsampling.Yuv444 || _sourceFormat.Has("444")));
    private bool VSZipCLUsesPlanarRgb => _sourceFormat.LooksLikeRgb && !IsVpyRgbConvertedToYuv;
    private bool VSZipCLUsesGray => _sourceFormat.LooksLikeGray;

    public bool IsVSZipCLNLMeansChannelsYAvailable => VSZipCLUsesGray || VSZipCLUsesYuv;
    public bool IsVSZipCLNLMeansChannelsUVAvailable => VSZipCLUsesYuv;
    public bool IsVSZipCLNLMeansChannelsYUVAvailable => VSZipCLUsesYuv444;
    public bool IsVSZipCLNLMeansChannelsRGBAvailable => VSZipCLUsesPlanarRgb;

    private bool IsVSZipCLNLMeansChannelsValueAvailable(string value) => value switch
    {
        VSZipCLNLMeansChannelsAutoValue => true,
        VSZipCLNLMeansChannelsYValue => IsVSZipCLNLMeansChannelsYAvailable,
        VSZipCLNLMeansChannelsUVValue => IsVSZipCLNLMeansChannelsUVAvailable,
        VSZipCLNLMeansChannelsYUVValue => IsVSZipCLNLMeansChannelsYUVAvailable,
        VSZipCLNLMeansChannelsRgbValue => IsVSZipCLNLMeansChannelsRGBAvailable,
        _ => false
    };

    public bool IsVSZipCLNLMeansChannelsAuto
    {
        get => _vszipclNLMeansChannels == VSZipCLNLMeansChannelsAutoValue;
        set
        {
            if (value) SetVSZipCLNLMeansChannels(VSZipCLNLMeansChannelsAutoValue);
            else RefreshVSZipCLNLMeansChannelsSelection();
        }
    }

    public bool IsVSZipCLNLMeansChannelsY
    {
        get => _vszipclNLMeansChannels == VSZipCLNLMeansChannelsYValue;
        set
        {
            if (value && IsVSZipCLNLMeansChannelsYAvailable)
                SetVSZipCLNLMeansChannels(VSZipCLNLMeansChannelsYValue);
            else
                RefreshVSZipCLNLMeansChannelsSelection();
        }
    }

    public bool IsVSZipCLNLMeansChannelsUV
    {
        get => _vszipclNLMeansChannels == VSZipCLNLMeansChannelsUVValue;
        set
        {
            if (value && IsVSZipCLNLMeansChannelsUVAvailable)
                SetVSZipCLNLMeansChannels(VSZipCLNLMeansChannelsUVValue);
            else
                RefreshVSZipCLNLMeansChannelsSelection();
        }
    }

    public bool IsVSZipCLNLMeansChannelsYUV
    {
        get => _vszipclNLMeansChannels == VSZipCLNLMeansChannelsYUVValue;
        set
        {
            if (value && IsVSZipCLNLMeansChannelsYUVAvailable)
                SetVSZipCLNLMeansChannels(VSZipCLNLMeansChannelsYUVValue);
            else
                RefreshVSZipCLNLMeansChannelsSelection();
        }
    }

    public bool IsVSZipCLNLMeansChannelsRGB
    {
        get => _vszipclNLMeansChannels == VSZipCLNLMeansChannelsRgbValue;
        set
        {
            if (value && IsVSZipCLNLMeansChannelsRGBAvailable)
                SetVSZipCLNLMeansChannels(VSZipCLNLMeansChannelsRgbValue);
            else
                RefreshVSZipCLNLMeansChannelsSelection();
        }
    }

    private void SetVSZipCLNLMeansChannels(string value)
    {
        _vszipclNLMeansChannels = value;
        RefreshVSZipCLNLMeansChannelsSelection();
        NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
    }

    private void RefreshVSZipCLNLMeansChannelsSelection() =>
        NotifyProperties(
            nameof(IsVSZipCLNLMeansChannelsAuto),
            nameof(IsVSZipCLNLMeansChannelsY),
            nameof(IsVSZipCLNLMeansChannelsUV),
            nameof(IsVSZipCLNLMeansChannelsYUV),
            nameof(IsVSZipCLNLMeansChannelsRGB));

    private void NotifyVSZipCLNLMeansChannelsAvailability() =>
        NotifyProperties(
            nameof(IsVSZipCLNLMeansChannelsYAvailable),
            nameof(IsVSZipCLNLMeansChannelsUVAvailable),
            nameof(IsVSZipCLNLMeansChannelsYUVAvailable),
            nameof(IsVSZipCLNLMeansChannelsRGBAvailable));

    private void NotifyVSZipCLDebandPlanesAvailability() =>
        NotifyProperties(
            nameof(IsVSZipCLDebandPlane1Available),
            nameof(IsVSZipCLDebandPlane2Available),
            nameof(IsVSZipCLDebandPlane3Available));

    private void RefreshVSZipCLSourceDependentProperties()
    {
        if (!IsVSZipCLNLMeansChannelsValueAvailable(_vszipclNLMeansChannels))
            _vszipclNLMeansChannels = VSZipCLNLMeansChannelsAutoValue;
        if (!_vszipclDebandDitherExplicit && _vszipclDebandDither != VSZipCLDebandDitherDefault)
        {
            _vszipclDebandDither = VSZipCLDebandDitherDefault;
            OnPropertyChanged(nameof(VSZipCLDebandDither));
        }
        NotifyVSZipCLNLMeansChannelsAvailability();
        RefreshVSZipCLNLMeansChannelsSelection();
        NotifyVSZipCLDebandPlanesAvailability();
        NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLGaussBlurFilter));
    }

    public int VSZipCLGaussBlurSigma
    {
        get => _vszipclGaussBlurSigma;
        set
        {
            int clamped = Math.Clamp(value,
                VSZipCLGaussBlurSigmaMinimumTick, VSZipCLGaussBlurSigmaMaximumTick);
            if (!SetProperty(ref _vszipclGaussBlurSigma, clamped)) return;
            OnPropertyChanged(nameof(VSZipCLGaussBlurSigmaText));
            NotifyVSZipCLFilter(nameof(VSZipCLGaussBlurFilter));
        }
    }

    public string VSZipCLGaussBlurSigmaText =>
        FormatTrimmedDecimal(VSZipCLGaussBlurSigma * VSZipCLGaussBlurSigmaScale);

    public string VSZipCLDebandFilter
    {
        get
        {
            string dither = VSZipCLDebandDither == VSZipCLDebandDitherDefault
                ? string.Empty
                : $", dither={(VSZipCLDebandDither ? 1 : 0)}";
            List<int> planes = GetVSZipCLSelectedDebandPlanes();
            if (planes.Count == 0) planes.Add(0);
            string planeList = string.Join(", ", planes);
            return BuildVSZipCLFilterWithLoad(
                $"src = core.vszipcl.Deband(src, iterations={VSZipCLDebandIterations}, " +
                $"threshold={VSZipCLDebandThresholdText}, radius={VSZipCLDebandRadiusText}, " +
                $"grain={VSZipCLDebandGrainText}, planes=[{planeList}], " +
                $"dither_algo={VSZipCLDebandDitherAlgo}{dither}, " +
                $"device_id={VSZipCLDeviceIdValue}, num_streams={VSZipCLNumStreams})");
        }
    }

    public string VSZipCLDebandFilterDisplay => BuildPluginLoadDisplay(VSZipCLDebandFilter);

    public string VSZipCLNLMeansFilter
    {
        get
        {
            string channels = IsVSZipCLNLMeansChannelsAuto
                ? string.Empty
                : $", channels=\"{_vszipclNLMeansChannels}\"";
            return BuildVSZipCLFilterWithLoad(
                $"src = core.vszipcl.NLMeans(src, d={VSZipCLNLMeansTemporalRadius}, " +
                $"a={VSZipCLNLMeansSpatialRadius}, s={VSZipCLNLMeansPatchRadius}, " +
                $"h={VSZipCLNLMeansStrengthText}{channels}, wmode={VSZipCLNLMeansWMode}, " +
                $"wref={VSZipCLNLMeansWRefText}, device_id={VSZipCLDeviceIdValue}, " +
                $"num_streams={VSZipCLNumStreams})");
        }
    }

    public string VSZipCLNLMeansFilterDisplay => BuildPluginLoadDisplay(VSZipCLNLMeansFilter);

    public string VSZipCLGaussBlurFilter =>
        BuildVSZipCLFilterWithLoad(
            $"src = core.vszipcl.GaussBlur(src, device_id={VSZipCLDeviceIdValue}, " +
            $"num_streams={VSZipCLNumStreams}, sigma={VSZipCLGaussBlurSigmaText})");

    public string VSZipCLGaussBlurFilterDisplay => BuildPluginLoadDisplay(VSZipCLGaussBlurFilter);

    public ObservableCollection<AppConfItem> VSZipCLSettingsListing { get; } = [];

    public string VSZipCLDeviceId
    {
        get => _vszipclDeviceId;
        set
        {
            if (!SetProperty(ref _vszipclDeviceId, value)) return;
            NotifyVSZipCLFilterProperties();
        }
    }

    private void NotifyVSZipCLFilterProperties()
    {
        NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLGaussBlurFilter));
    }

    // Each vs-zipcl row shows a summary display computed from its filter, so the
    // filter and its display property always change together.
    private void NotifyVSZipCLFilter(string propertyName)
    {
        OnPropertyChanged(propertyName);
        OnPropertyChanged(propertyName + "Display");
    }

    public static string VSZipCLTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclTitle"];
    public static string VSZipCLDebandTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDebandTitle"];
    public static string VSZipCLNLMeansTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclNLMeansTitle"];
    public static string VSZipCLGaussBlurTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclGaussBlurTitle"];
    public static string VSZipCLDeviceHint =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclDeviceHint"];
    public bool VSZipCLHasFmtconv => GetVSZipCLTargetBitDepth(_sourceBitDepth) != 0;
    public bool VSZipCLHasRgbSource => IsVpyRgbConvertedToYuv;
    public string VSZipCLFmtconvHint =>
        string.Format(FilterScribeModalLangProvider.Current["SrcScribe.VszipclFmtconvHint"], _sourceBitDepth);
    public static string VSZipCLRgbHint =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipclRgbHint"];

    public static string NlmVulkanTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.NlmVulkanTitle"];
    public static string NlmVulkanHint =>
        FilterScribeModalLangProvider.Current["SrcScribe.NlmVulkanHint"];
    public static string NlmResearchRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.NlmResearchRadiusLabel"];
    public static string NlmVramLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.NlmVramLabel"];
    public static string NlmVkDeviceIdLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.NlmVkDeviceIdLabel"];

    public ObservableCollection<AppConfItem> NlmSettingsListing { get; } = [];

    public string NlmVramGb
    {
        get => _nlmVramGb;
        set
        {
            if (!SetProperty(ref _nlmVramGb, value)) return;
            NotifyNlmVulkanProperties();
        }
    }

    public string NlmVkDeviceId
    {
        get => _nlmVkDeviceId;
        set
        {
            if (!SetProperty(ref _nlmVkDeviceId, value)) return;
            NotifyNlmVulkanProperties();
        }
    }

    public int NlmResearchRadius
    {
        get => _nlmResearchRadius;
        set
        {
            int clamped = Math.Clamp(value, NlmResearchRadiusMinimum, NlmResearchRadiusMaximum);
            if (!SetProperty(ref _nlmResearchRadius, clamped)) return;
            NotifyNlmVulkanProperties();
        }
    }

    public bool CanInsertNlmVulkanFilter => HasSource;

    public string NlmVulkanFilter
    {
        get
        {
            if (!CanInsertNlmVulkanFilter) return LangProviderBase.NAText;

            // The Vulkan hw device options are global args the filter chain needs to run,
            // but they only clutter the preview, so keep them out of NlmVulkanFilterDisplay.
            int deviceId = ParseNonNegativeInt(_nlmVkDeviceId);
            return $"-init_hw_device vulkan=vk:{deviceId} -filter_hw_device vk {NlmVulkanFilterDisplay}";
        }
    }

    public string NlmVulkanFilterDisplay
    {
        get
        {
            if (!CanInsertNlmVulkanFilter) return LangProviderBase.NAText;

            int vramGb = ParseNonNegativeInt(_nlmVramGb);
            int r = Math.Clamp(_nlmResearchRadius, NlmResearchRadiusMinimum, NlmResearchRadiusMaximum);
            string pixFmt = _colorSpaceAnalysis.PixelFormat ?? "yuv420p";
            // t budgets VRAM for the format the chain actually carries, not the source format.
            int t = ComputeNlmVulkanParallelism(vramGb, SourceWidth, SourceHeight,
                NlmVulkanFormatProvider.Resolve16BitFormat(pixFmt), r);

            // Always run the chain in 16-bit: the selective 8/10-bit shortcuts cut quality,
            // so the envelope is only skipped when the source is already 16-bit.
            string fmt16 = NlmVulkanFormatProvider.Resolve16BitFormat(pixFmt);
            string restoreFmt = NlmVulkanFormatProvider.ResolveRestoreFormat(pixFmt);
            bool sourceIs16Bit = NlmVulkanFormatProvider.Is16BitFormat(pixFmt);

            string uploadChain = sourceIs16Bit
                ? "hwupload"
                : $"format={fmt16},hwupload";

            // Pin the hwdownload result to the 16-bit format first, then drop back to the
            // source's bit depth so the y4m pipe and encoder see what they expect.
            string downloadChain = sourceIs16Bit
                ? "hwdownload"
                : $"hwdownload,format={fmt16},format={restoreFmt}";

            return $"-filter:v \"{uploadChain},nlmeans_vulkan=s=1.0:p=7:r={r}:t={t},{downloadChain}\"";
        }
    }

    private static int ParseNonNegativeInt(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && parsed >= 0
            ? parsed
            : 0;

    private static int GetMemoryCoefficient(string pixFmt)
    {
        PixelFormatDescriptor format = PixelFormatDescriptor.Create(pixFmt);

        // Exact match for common formats
        switch (format.Normalized)
        {
            case "gray":
            case "gray8":
            case "gray10le":
            case "gray12le":
            case "gray16le":
                return 30;

            case "nv12":
            case "nv21":
            case "p010le":
            case "p012le":
            case "p016le":
                return 60; // semi-planar 4:2:0

            case "rgb24":
            case "bgr24":
            case "rgb48le":
            case "bgr48le":
                return 85;
        }

        if (!format.IsRecognizedName)
            return 60; // fallback (includes empty pix_fmt)

        string family = format.NameFamilyToken;
        string sub = format.NameSubsamplingToken;

        bool hasAlpha = family.StartsWith("yuva") || family.StartsWith("gbrap") ||
                        family.StartsWith("rgba") || family.StartsWith("bgra") ||
                        family == "argb" || family == "abgr";

        if (family.StartsWith("gray"))
            return 30;

        if (family.StartsWith("yuv") || family.StartsWith("yuva"))
        {
            return (hasAlpha, sub) switch
            {
                (false, "420") => 60,
                (false, "422") => 70,
                (false, "444") => 85,
                (true, "420") => 95,
                (true, "422") => 100,
                (true, "444") => 110,
                (false, _) => 60, // unspecified subsampling, default to 420
                (true, _) => 95   // unspecified subsampling, default to 420
            };
        }

        if (family.StartsWith("gbrp"))
            return hasAlpha ? 110 : 85;

        if (family.StartsWith("rgb") || family.StartsWith("bgr") ||
            family == "argb" || family == "abgr")
            return hasAlpha ? 110 : 85;

        return 60; // fallback
    }

    private static int ComputeNlmVulkanParallelism(int vramGb, int width, int height, string pixFmt, int r)
    {
        if (vramGb <= 1 || width <= 0 || height <= 0) return 1;

        int coefficient = GetMemoryCoefficient(pixFmt);
        double usableBytes = (vramGb - 1) * 0.3 * 1024.0 * 1024.0 * 1024.0;
        double bytesPerCopy = coefficient * width * height;
        int t = (int)Math.Floor(usableBytes / bytesPerCopy);

        // maxT based on research window: (r^2 - 1) / 4
        int maxT = r > 0 ? (r * r - 1) / 4 : 64;
        maxT = Math.Max(1, maxT); // ensure at least 1

        return Math.Clamp(t, 1, maxT);
    }

    private void NotifyNlmVulkanProperties()
    {
        OnPropertyChanged(nameof(NlmVulkanFilter));
        OnPropertyChanged(nameof(NlmVulkanFilterDisplay));
        OnPropertyChanged(nameof(CanInsertNlmVulkanFilter));
    }

    #region vsTAAmbk_lite (VapourSynth)

    private static readonly List<int> TAAmbkStrengthTickValuesList =
        GenerateTickValues(TAAmbkStrengthMinimumTick, TAAmbkStrengthMaximumTick, 6);
    private static readonly List<int> TAAmbkCycleTickValuesList =
        GenerateTickValues(TAAmbkCycleMinimum, TAAmbkCycleMaximum, 6);
    private static readonly List<int> TAAmbkMTypeTickValuesList =
        [TAAmbkMTypeMinimum, 1, 2, 3, 4, TAAmbkMTypeMaximum];
    private static readonly List<int> TAAmbkMThrTickValuesList =
        GenerateTickValues(TAAmbkMThrMinimum, TAAmbkMThrMaximum, 5);
    private static readonly List<int> TAAmbkTxtMaskTickValuesList =
        GenerateTickValues(TAAmbkTxtMaskMinimum, TAAmbkTxtMaskMaximum, 5);
    private static readonly List<int> TAAmbkTxtFadeTickValuesList =
        GenerateTickValues(TAAmbkTxtFadeMinimum, TAAmbkTxtFadeMaximum, 5);
    private static readonly List<int> TAAmbkThinTickValuesList =
        GenerateTickValues(TAAmbkThinMinimum, TAAmbkThinMaximum, 5);
    private static readonly List<int> TAAmbkSharpStrengthTickValuesList =
        GenerateTickValues(TAAmbkSharpMinimumTick, TAAmbkSharpMaximumTick, 5);
    private static readonly List<int> TAAmbkAaRepairTickValuesList =
        GenerateTickValues(TAAmbkAaRepairMinimum, TAAmbkAaRepairMaximum, 5);
    private static readonly List<int> TAAmbkStabilizeTickValuesList =
        [TAAmbkStabilizeMinimum, 1, 2, TAAmbkStabilizeMaximum];
    private static readonly List<string> TAAmbkStrengthTickLabelsList =
        GenerateScaledTickLabels(TAAmbkStrengthTickValuesList, TAAmbkStrengthScale);
    private static readonly List<string> TAAmbkCycleTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkCycleTickValuesList);
    private static readonly List<string> TAAmbkMThrTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkMThrTickValuesList);
    private static readonly List<string> TAAmbkTxtMaskTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkTxtMaskTickValuesList);
    private static readonly List<string> TAAmbkTxtFadeTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkTxtFadeTickValuesList);
    private static readonly List<string> TAAmbkThinTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkThinTickValuesList);
    private static readonly List<string> TAAmbkSharpStrengthTickLabelsList =
        GenerateScaledTickLabels(TAAmbkSharpStrengthTickValuesList, TAAmbkSharpScale);
    private static readonly List<string> TAAmbkAaRepairTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkAaRepairTickValuesList);
    private static readonly List<string> TAAmbkStabilizeTickLabelsList =
        GenerateIntegerTickLabels(TAAmbkStabilizeTickValuesList);

    public static List<int> TAAmbkStrengthTickValues => TAAmbkStrengthTickValuesList;
    public static List<string> TAAmbkStrengthTickLabels => TAAmbkStrengthTickLabelsList;
    public static List<int> TAAmbkCycleTickValues => TAAmbkCycleTickValuesList;
    public static List<string> TAAmbkCycleTickLabels => TAAmbkCycleTickLabelsList;
    public static List<int> TAAmbkMTypeTickValues => TAAmbkMTypeTickValuesList;
    public static List<int> TAAmbkMThrTickValues => TAAmbkMThrTickValuesList;
    public static List<string> TAAmbkMThrTickLabels => TAAmbkMThrTickLabelsList;
    public static List<int> TAAmbkTxtMaskTickValues => TAAmbkTxtMaskTickValuesList;
    public static List<string> TAAmbkTxtMaskTickLabels => TAAmbkTxtMaskTickLabelsList;
    public static List<int> TAAmbkTxtFadeTickValues => TAAmbkTxtFadeTickValuesList;
    public static List<string> TAAmbkTxtFadeTickLabels => TAAmbkTxtFadeTickLabelsList;
    public static List<int> TAAmbkThinTickValues => TAAmbkThinTickValuesList;
    public static List<string> TAAmbkThinTickLabels => TAAmbkThinTickLabelsList;
    public static List<int> TAAmbkSharpStrengthTickValues => TAAmbkSharpStrengthTickValuesList;
    public static List<string> TAAmbkSharpStrengthTickLabels => TAAmbkSharpStrengthTickLabelsList;
    public static List<int> TAAmbkAaRepairTickValues => TAAmbkAaRepairTickValuesList;
    public static List<string> TAAmbkAaRepairTickLabels => TAAmbkAaRepairTickLabelsList;
    public static List<int> TAAmbkStabilizeTickValues => TAAmbkStabilizeTickValuesList;
    public static List<string> TAAmbkStabilizeTickLabels => TAAmbkStabilizeTickLabelsList;

    public static string TAAmbkTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkTitle"];
    public static string TAAmbkAaPlanesLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkAaPlanesLabel"];
    public static string TAAmbkKernelLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkKernelLabel"];
    public static string TAAmbkKernelEedi3Label =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkKernelEedi3Label"];
    public static string TAAmbkKernelNnedi3Label =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkKernelNnedi3Label"];
    public static string TAAmbkStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkStrengthLabel"];
    public static string TAAmbkCycleLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkCycleLabel"];
    public static string TAAmbkMTypeLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkMTypeLabel"];
    public static string TAAmbkMTypeOffLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkMTypeOffLabel"];
    public static string TAAmbkMTypeCannyContinuousLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkMTypeCannyContinuousLabel"];
    public static string TAAmbkMThrLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkMThrLabel"];
    public static string TAAmbkTxtMaskLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkTxtMaskLabel"];
    public static string TAAmbkTxtFadeLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkTxtFadeLabel"];
    public static string TAAmbkThinLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkThinLabel"];
    public static string TAAmbkSharpLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkSharpLabel"];
    public static string TAAmbkSharpOffLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkSharpOffLabel"];
    public static string TAAmbkSharpConvolutionLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkSharpConvolutionLabel"];
    public static string TAAmbkSharpContraLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkSharpContraLabel"];
    public static string TAAmbkSharpStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkSharpStrengthLabel"];
    public static string TAAmbkAaRepairLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkAaRepairLabel"];
    public static string TAAmbkPostAaLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkPostAaLabel"];
    public static string TAAmbkPostAaAutoLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkPostAaAutoLabel"];
    public static string TAAmbkPostAaOnLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkPostAaOnLabel"];
    public static string TAAmbkPostAaOffLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkPostAaOffLabel"];
    public static string TAAmbkStabilizeLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkStabilizeLabel"];
    public static string TAAmbkDown8Label =>
        FilterScribeModalLangProvider.Current["SrcScribe.TAAmbkDown8Label"];

    public bool IsTAAmbkAvailable =>
        HasSource
        && _hasSourceAnalysis
        && Environment.Is64BitProcess
        && !FFProbePixelFormatRules.IsRgb(_sourceFormat)
        && (_sourceFormat.LooksLikeGray || _sourceFormat.IsYuvName);
    public bool IsTAAmbkUvAvailable => IsTAAmbkAvailable && _sourceFormat.IsYuvName;
    public bool IsTAAmbkTextMaskAvailable => IsTAAmbkUvAvailable;
    public bool CanInsertTAAmbkFilter => IsTAAmbkAvailable;

    public bool IsTAAmbkAaY
    {
        get => _taaMbkAaY;
        set
        {
            if (!SetProperty(ref _taaMbkAaY, value)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkAaU
    {
        get => _taaMbkAaU;
        set
        {
            if (!IsTAAmbkUvAvailable)
            {
                OnPropertyChanged(nameof(IsTAAmbkAaU));
                return;
            }
            if (!SetProperty(ref _taaMbkAaU, value)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkAaV
    {
        get => _taaMbkAaV;
        set
        {
            if (!IsTAAmbkUvAvailable)
            {
                OnPropertyChanged(nameof(IsTAAmbkAaV));
                return;
            }
            if (!SetProperty(ref _taaMbkAaV, value)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkKernelEedi3
    {
        get => _taaMbkAaType == TAAmbkAaTypeEedi3Value;
        set
        {
            if (value) SetTAAmbkAaType(TAAmbkAaTypeEedi3Value);
            else RefreshTAAmbkKernelSelection();
        }
    }

    public bool IsTAAmbkKernelNnedi3
    {
        get => _taaMbkAaType == TAAmbkAaTypeNnedi3Value;
        set
        {
            if (value) SetTAAmbkAaType(TAAmbkAaTypeNnedi3Value);
            else RefreshTAAmbkKernelSelection();
        }
    }

    private void SetTAAmbkAaType(int value)
    {
        if (_taaMbkAaType == value) return;
        _taaMbkAaType = value;
        RefreshTAAmbkKernelSelection();
        NotifyTAAmbkFilterProperties();
    }

    private void RefreshTAAmbkKernelSelection() =>
        NotifyProperties(
            nameof(IsTAAmbkKernelEedi3),
            nameof(IsTAAmbkKernelNnedi3));

    public int TAAmbkStrength
    {
        get => _taaMbkStrength;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkStrengthMinimumTick, TAAmbkStrengthMaximumTick);
            if (!SetProperty(ref _taaMbkStrength, clamped)) return;
            OnPropertyChanged(nameof(TAAmbkStrengthText));
            NotifyTAAmbkFilterProperties();
        }
    }

    public string TAAmbkStrengthText =>
        FormatTrimmedDecimal(TAAmbkStrength * TAAmbkStrengthScale);

    public int TAAmbkCycle
    {
        get => _taaMbkCycle;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkCycleMinimum, TAAmbkCycleMaximum);
            if (!SetProperty(ref _taaMbkCycle, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public int TAAmbkMType
    {
        get => _taaMbkMType;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkMTypeMinimum, TAAmbkMTypeMaximum);
            if (!SetProperty(ref _taaMbkMType, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    // The mtype slider shows mask kernel names in the hover popup and tick labels instead of the
    // raw integer, so the hint text no longer needs to enumerate the 0..5 mapping. Canny, Robert,
    // Prewitt and TEdge are algorithm names and stay English across locales.
    public string TAAmbkMTypeText => TAAmbkMTypeName(TAAmbkMType);

    public List<string> TAAmbkMTypeTickLabels =>
        [.. TAAmbkMTypeTickValuesList.Select(TAAmbkMTypeName)];

    private string TAAmbkMTypeName(int mtype) => mtype switch
    {
        0 => TAAmbkMTypeOffLabel,
        2 => "Robert",
        3 => "Prewitt",
        4 => "TEdge",
        5 => TAAmbkMTypeCannyContinuousLabel,
        _ => "Canny"
    };

    public int TAAmbkMThr
    {
        get => _taaMbkMThr;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkMThrMinimum, TAAmbkMThrMaximum);
            if (!SetProperty(ref _taaMbkMThr, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public int TAAmbkTxtMask
    {
        get => _taaMbkTxtMask;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkTxtMaskMinimum, TAAmbkTxtMaskMaximum);
            if (!SetProperty(ref _taaMbkTxtMask, clamped)) return;
            OnPropertyChanged(nameof(IsTAAmbkTxtFadeEnabled));
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkTxtFadeEnabled => TAAmbkTxtMask > 0;

    public int TAAmbkTxtFade
    {
        get => _taaMbkTxtFade;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkTxtFadeMinimum, TAAmbkTxtFadeMaximum);
            if (!SetProperty(ref _taaMbkTxtFade, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public int TAAmbkThin
    {
        get => _taaMbkThin;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkThinMinimum, TAAmbkThinMaximum);
            if (!SetProperty(ref _taaMbkThin, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkSharpOff
    {
        get => _taaMbkSharp == TAAmbkSharpOffValue;
        set
        {
            if (value) SetTAAmbkSharp(TAAmbkSharpOffValue);
            else RefreshTAAmbkSharpSelection();
        }
    }

    public bool IsTAAmbkSharpConvolution
    {
        get => _taaMbkSharp == TAAmbkSharpConvolutionValue;
        set
        {
            if (value) SetTAAmbkSharp(TAAmbkSharpConvolutionValue);
            else RefreshTAAmbkSharpSelection();
        }
    }

    public bool IsTAAmbkSharpContra
    {
        get => _taaMbkSharp == TAAmbkSharpContraValue;
        set
        {
            if (value) SetTAAmbkSharp(TAAmbkSharpContraValue);
            else RefreshTAAmbkSharpSelection();
        }
    }

    public bool IsTAAmbkSharpStrengthEnabled =>
        _taaMbkSharp == TAAmbkSharpConvolutionValue;

    private void SetTAAmbkSharp(string value)
    {
        _taaMbkSharp = value;
        RefreshTAAmbkSharpSelection();
        NotifyTAAmbkFilterProperties();
    }

    private void RefreshTAAmbkSharpSelection() =>
        NotifyProperties(
            nameof(IsTAAmbkSharpOff),
            nameof(IsTAAmbkSharpConvolution),
            nameof(IsTAAmbkSharpContra),
            nameof(IsTAAmbkSharpStrengthEnabled));

    public int TAAmbkSharpStrength
    {
        get => _taaMbkSharpStrength;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkSharpMinimumTick, TAAmbkSharpMaximumTick);
            if (!SetProperty(ref _taaMbkSharpStrength, clamped)) return;
            OnPropertyChanged(nameof(TAAmbkSharpStrengthText));
            NotifyTAAmbkFilterProperties();
        }
    }

    public string TAAmbkSharpStrengthText =>
        FormatTrimmedDecimal(TAAmbkSharpStrength * TAAmbkSharpScale);

    public int TAAmbkAaRepair
    {
        get => _taaMbkAaRepair;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkAaRepairMinimum, TAAmbkAaRepairMaximum);
            if (!SetProperty(ref _taaMbkAaRepair, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkPostAaAuto
    {
        get => _taaMbkPostAa == TAAmbkPostAaAutoValue;
        set
        {
            if (value) SetTAAmbkPostAa(TAAmbkPostAaAutoValue);
            else RefreshTAAmbkPostAaSelection();
        }
    }

    public bool IsTAAmbkPostAaOn
    {
        get => _taaMbkPostAa == TAAmbkPostAaOnValue;
        set
        {
            if (value) SetTAAmbkPostAa(TAAmbkPostAaOnValue);
            else RefreshTAAmbkPostAaSelection();
        }
    }

    public bool IsTAAmbkPostAaOff
    {
        get => _taaMbkPostAa == TAAmbkPostAaOffValue;
        set
        {
            if (value) SetTAAmbkPostAa(TAAmbkPostAaOffValue);
            else RefreshTAAmbkPostAaSelection();
        }
    }

    private void SetTAAmbkPostAa(string value)
    {
        _taaMbkPostAa = value;
        RefreshTAAmbkPostAaSelection();
        NotifyTAAmbkFilterProperties();
    }

    private void RefreshTAAmbkPostAaSelection() =>
        NotifyProperties(
            nameof(IsTAAmbkPostAaAuto),
            nameof(IsTAAmbkPostAaOn),
            nameof(IsTAAmbkPostAaOff));

    public int TAAmbkStabilize
    {
        get => _taaMbkStabilize;
        set
        {
            int clamped = Math.Clamp(value, TAAmbkStabilizeMinimum, TAAmbkStabilizeMaximum);
            if (!SetProperty(ref _taaMbkStabilize, clamped)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    public bool IsTAAmbkDown8
    {
        get => _taaMbkDown8;
        set
        {
            if (!SetProperty(ref _taaMbkDown8, value)) return;
            NotifyTAAmbkFilterProperties();
        }
    }

    private int TAAmbkEffectiveAaTypeY =>
        _taaMbkAaY ? _taaMbkAaType : TAAmbkAaTypeDisabledValue;
    private int TAAmbkEffectiveAaTypeU => IsTAAmbkUvAvailable
        ? (_taaMbkAaU ? _taaMbkAaType : TAAmbkAaTypeDisabledValue)
        : TAAmbkEffectiveAaTypeY;
    private int TAAmbkEffectiveAaTypeV => IsTAAmbkUvAvailable
        ? (_taaMbkAaV ? _taaMbkAaType : TAAmbkAaTypeDisabledValue)
        : TAAmbkEffectiveAaTypeY;
    private bool TAAmbkAnyAaEnabled =>
        TAAmbkEffectiveAaTypeY != 0
        || (IsTAAmbkUvAvailable && (TAAmbkEffectiveAaTypeU != 0 || TAAmbkEffectiveAaTypeV != 0));

    private int TAAmbkDefaultMType => TAAmbkAnyAaEnabled ? 1 : 0;
    private bool TAAmbkNeedsTCanny => _taaMbkMType is 1 or 5;
    // Prewitt/TEdge/Canny-continuous masks, Contra-Sharpen and AA repair run on zsmooth's
    // RemoveGrain/Repair, which replaced the deprecated rgvs (RemoveGrainVS) plugin.
    private bool TAAmbkNeedsZsmooth =>
        _taaMbkMType is 3 or 4 or 5
        || _taaMbkSharp == TAAmbkSharpContraValue
        || _taaMbkAaRepair != 0;
    private bool TAAmbkTxtMaskApplied => IsTAAmbkUvAvailable && _taaMbkTxtMask > 0;
    private bool TAAmbkNeedsFmtconv =>
        TAAmbkTxtMaskApplied
        || (_sourceBitDepth > 0 && _sourceBitDepth != 8
            && ((TAAmbkAnyAaEnabled && (_taaMbkDown8 || _taaMbkStrength > 0))
                || _taaMbkMType != 0));

    private string BuildTAAmbkPluginLoads()
    {
        string pluginsDir = BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");
        List<string> lines = [];
        if (TAAmbkAnyAaEnabled)
        {
            // vsTAAmbk_lite uses vszip's EEDI3/NNEDI3 (core.vszip.EEDI3 / core.vszip.NNEDI3),
            // which replaced the original eedi3m plugin.
            lines.Add(BuildVszipPluginLoad(pluginsDir));
        }
        if (TAAmbkNeedsTCanny)
            lines.Add($"core.std.LoadPlugin(r\"{Path.Combine(pluginsDir, "TCanny.dll")}\")");
        if (TAAmbkNeedsZsmooth)
        {
            // zsmooth replaces the deprecated rgvs (RemoveGrainVS); its releases ship a
            // baseline build plus a znver4 AVX-512 build inside the plugin's own folder.
            string zsmoothDir = Path.Combine(pluginsDir, "zsmooth");
            lines.Add($"core.std.LoadPlugin(r\"{Path.Combine(zsmoothDir, ResolveIsaBuildDll(zsmoothDir, "zsmooth", "zsmooth_znver4"))}\")");
        }
        if (_taaMbkThin != 0)
            lines.Add($"core.std.LoadPlugin(r\"{Path.Combine(pluginsDir, "awarp.dll")}\")");
        if (_taaMbkStabilize != 0)
        {
            string mvutensilsDir = Path.Combine(pluginsDir, "mvutensils");
            lines.Add($"core.std.LoadPlugin(r\"{Path.Combine(mvutensilsDir, ResolveIsaBuildDll(mvutensilsDir, "mvutensils", "mvutensils.zn4"))}\")");
        }
        if (TAAmbkNeedsFmtconv)
        {
            lines.Add($"if not hasattr(core, 'fmtc'):\r\n" +
                $"    core.std.LoadPlugin(r\"{Path.Combine(pluginsDir, "fmtconv.dll")}\")");
        }
        return string.Join("\r\n", lines);
    }

    // mvutensils, vszip and zsmooth each ship per-ISA builds sharing one plugin id, so exactly
    // one build must be loaded explicitly: the best build this CPU can run (CpuIsa probes,
    // aligned with the plugins' own build-target checks). A build file missing from disk falls
    // through to the next tier. mvutensils/vszip name their tiers {stem}.dll (SSE2),
    // {stem}.avx2.dll and {stem}.zn4.dll; zsmooth ships only zsmooth.dll (baseline) and
    // zsmooth_znver4.dll (AVX-512, Zen4-class), hence the explicit znver4 file name.
    private static string ResolveIsaBuildDll(string pluginDir, string stem, string znver4Name)
    {
        if (CpuIsa.SupportsZen4ClassAvx512 &&
            File.Exists(Path.Combine(pluginDir, $"{znver4Name}.dll")))
            return $"{znver4Name}.dll";
        if (CpuIsa.SupportsAvx2 &&
            File.Exists(Path.Combine(pluginDir, $"{stem}.avx2.dll")))
            return $"{stem}.avx2.dll";
        return $"{stem}.dll";
    }

    // vszip ships per-ISA builds in its own subfolder (x64 only); every filter that calls
    // core.vszip.* (TAAmbk AA, blur BoxBlur) shares this load line.
    private static string BuildVszipPluginLoad(string pluginsDir)
    {
        string vszipDir = Path.Combine(pluginsDir, "vszip");
        return $"core.std.LoadPlugin(r\"{Path.Combine(vszipDir, ResolveIsaBuildDll(vszipDir, "vszip", "vszip.zn4"))}\")";
    }

    private string BuildTAAmbkCall()
    {
        List<string> args = [];
        int aatype = TAAmbkEffectiveAaTypeY;
        int aatypeu = TAAmbkEffectiveAaTypeU;
        int aatypev = TAAmbkEffectiveAaTypeV;
        if (aatype != TAAmbkAaTypeDefaultValue)
            args.Add($"aatype={aatype}");
        if (IsTAAmbkUvAvailable && aatypeu != aatype)
            args.Add($"aatypeu={aatypeu}");
        if (IsTAAmbkUvAvailable && aatypev != aatype)
            args.Add($"aatypev={aatypev}");
        if (_taaMbkStrength != TAAmbkStrengthDefaultTick)
            args.Add($"strength={TAAmbkStrengthText}");
        if (_taaMbkCycle != TAAmbkCycleDefault)
            args.Add($"cycle={_taaMbkCycle}");
        if (_taaMbkMType != TAAmbkDefaultMType)
            args.Add($"mtype={_taaMbkMType}");
        if (_taaMbkMThr != TAAmbkMThrDefault)
            args.Add($"mthr={_taaMbkMThr}");
        if (TAAmbkTxtMaskApplied)
        {
            args.Add($"txtmask={_taaMbkTxtMask}");
            if (_taaMbkTxtFade > 0)
                args.Add($"txtfade={_taaMbkTxtFade}");
        }
        if (_taaMbkThin != TAAmbkThinDefault)
            args.Add($"thin={_taaMbkThin}");
        if (_taaMbkSharp == TAAmbkSharpContraValue)
            args.Add("sharp=-1");
        else if (_taaMbkSharp == TAAmbkSharpConvolutionValue)
            args.Add($"sharp={TAAmbkSharpStrengthText}");
        if (_taaMbkAaRepair != TAAmbkAaRepairDefault)
            args.Add($"aarepair={_taaMbkAaRepair}");
        if (_taaMbkPostAa == TAAmbkPostAaOnValue)
            args.Add("postaa=True");
        else if (_taaMbkPostAa == TAAmbkPostAaOffValue)
            args.Add("postaa=False");
        if (_taaMbkStabilize != TAAmbkStabilizeDefault)
            args.Add($"stabilize={_taaMbkStabilize}");
        if (!_taaMbkDown8)
            args.Add("down8=False");
        string argList = args.Count == 0 ? string.Empty : ", " + string.Join(", ", args);
        return $"src = taa.TAAmbk(src{argList})";
    }

    private string BuildTAAmbkFilterBody()
    {
        string loads = BuildTAAmbkPluginLoads();
        string call = BuildTAAmbkCall();
        return loads.Length == 0 ? call : $"{loads}\r\n{call}";
    }

    public string TAAmbkFilter
    {
        get
        {
            if (!IsTAAmbkAvailable) return LangProviderBase.NAText;
            string scriptsDir = BundledToolPathResolver.ResolveFolder("AVS-VS-scripts");
            string preamble =
                "import sys\r\n" +
                $"sys.path.insert(0, r\"{scriptsDir}\")\r\n" +
                $"import {TAAmbkModuleName} as taa";
            return $"{preamble}\r\n{BuildTAAmbkFilterBody()}";
        }
    }

    public string TAAmbkFilterDisplay
    {
        get
        {
            if (!IsTAAmbkAvailable) return LangProviderBase.NAText;
            string importLine = $"{ScriptImportDisplayPrefix}{TAAmbkModuleName}";
            return $"{importLine}\r\n{BuildPluginLoadDisplay(BuildTAAmbkFilterBody())}";
        }
    }

    private void NotifyTAAmbkFilterProperties()
    {
        OnPropertyChanged(nameof(TAAmbkFilter));
        OnPropertyChanged(nameof(TAAmbkFilterDisplay));
        OnPropertyChanged(nameof(CanInsertTAAmbkFilter));
    }

    private void RefreshTAAmbkSourceDependentProperties() =>
        NotifyProperties(
            nameof(IsTAAmbkAvailable),
            nameof(IsTAAmbkUvAvailable),
            nameof(IsTAAmbkTextMaskAvailable),
            nameof(CanInsertTAAmbkFilter),
            nameof(TAAmbkFilter),
            nameof(TAAmbkFilterDisplay));

    #endregion

    public static string BlurSharpenTitle => FilterScribeModalLangProvider.Current["SrcScribe.BlurSharpenTitle"];

    public static string BlurSharpenFrequencyDomainTitle => FilterScribeModalLangProvider.Current["SrcScribe.BlurSharpenFrequencyDomainTitle"];

    public static string BlurTitle => FilterScribeModalLangProvider.Current["SrcScribe.BlurTitle"];

    public static string AsharpTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.ASharpTitle"];
    public static string AsharpMaxStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.ASharpMaxStrengthLabel"];
    public static string AsharpSensitivityLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.ASharpSensitivityLabel"];
    public static string AsharpBlockEdgeLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.ASharpBlockEdgeLabel"];
    public static string AsharpBlockySourceLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.ASharpBlockySourceLabel"];
    public static string BlurRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.BlurRadiusLabel"];
    public static string BlurAsSharpenLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.BlurAsSharpenLabel"];
    public static string VSZipBlurRadiusLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipBlurRadiusLabel"];
    public static string VSZipBlurCyclesLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.VszipBlurCyclesLabel"];

    private static readonly List<int> VSZipBlurRadiusTickValuesList =
        GenerateTickValues(VSZipBlurRadiusMinimum, VSZipBlurRadiusMaximum, 5);
    private static readonly List<string> VSZipBlurRadiusTickLabelsList =
        GenerateIntegerTickLabels(VSZipBlurRadiusTickValuesList);
    private static readonly List<int> VSZipBlurCyclesTickValuesList =
        GenerateTickValues(VSZipBlurCyclesMinimum, VSZipBlurCyclesMaximum, 5);
    private static readonly List<string> VSZipBlurCyclesTickLabelsList =
        GenerateIntegerTickLabels(VSZipBlurCyclesTickValuesList);

    public static List<int> VSZipBlurRadiusTickValues => VSZipBlurRadiusTickValuesList;
    public static List<string> VSZipBlurRadiusTickLabels => VSZipBlurRadiusTickLabelsList;
    public static List<int> VSZipBlurCyclesTickValues => VSZipBlurCyclesTickValuesList;
    public static List<string> VSZipBlurCyclesTickLabels => VSZipBlurCyclesTickLabelsList;

    // vszip's BoxBlur runs on the CPU and is faster than the std built-in, so it replaces
    // core.std.BoxBlur; one radius slider drives hradius/vradius and one cycles slider drives
    // hpasses/vpasses, both as real integers.
    public string VSZipBlurFilter
    {
        get
        {
            string pluginsDir = BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");
            return BuildVszipPluginLoad(pluginsDir) + "\r\n" +
                   $"src = core.vszip.BoxBlur(src, hradius={VSZipBlurRadius}, hpasses={VSZipBlurCycles}, " +
                   $"vradius={VSZipBlurRadius}, vpasses={VSZipBlurCycles})";
        }
    }

    public string VapourSynthBlurFilterDisplay => BuildPluginLoadDisplay(VSZipBlurFilter);

    public int VSZipBlurRadius
    {
        get => _vszipBlurRadius;
        set
        {
            int clamped = Math.Clamp(value, VSZipBlurRadiusMinimum, VSZipBlurRadiusMaximum);
            if (!SetProperty(ref _vszipBlurRadius, clamped)) return;
            NotifyVSZipBlurFilterProperties();
        }
    }

    public int VSZipBlurCycles
    {
        get => _vszipBlurCycles;
        set
        {
            int clamped = Math.Clamp(value, VSZipBlurCyclesMinimum, VSZipBlurCyclesMaximum);
            if (!SetProperty(ref _vszipBlurCycles, clamped)) return;
            NotifyVSZipBlurFilterProperties();
        }
    }

    private void NotifyVSZipBlurFilterProperties()
    {
        NotifyProperties(
            nameof(VSZipBlurFilter),
            nameof(VapourSynthBlurFilterDisplay),
            nameof(SelectedBlurFilterDisplay),
            nameof(SelectedBlurFilter));
    }

    // AviSynth Blur() takes a float radius stepped by 0.316, so the integer slider carries the step
    // count and the text is formatted from it (5 * 0.316 = 1.58, 3 * -0.316 = -0.948).
    public int BlurRadiusMinimum => BlurUseAsSharpen ? BlurSharpenRadiusMinimum : BlurNormalRadiusMinimum;
    public int BlurRadiusMaximum => BlurUseAsSharpen ? BlurSharpenRadiusMaximum : BlurNormalRadiusMaximum;
    public int BlurRadiusTickCount => BlurUseAsSharpen ? BlurSharpenRadiusMaximum - BlurSharpenRadiusMinimum + 1
                                                       : BlurNormalRadiusMaximum - BlurNormalRadiusMinimum + 1;

    public bool BlurUseAsSharpen
    {
        get => _blurUseAsSharpen;
        set
        {
            if (!SetProperty(ref _blurUseAsSharpen, value)) return;
            SetProperty(ref _blurRadius, value ? BlurSharpenRadiusDefault : BlurNormalRadiusDefault, nameof(BlurRadius));
            NotifyBlurFilterProperties();
        }
    }

    /// <summary>
    /// Step count behind the Blur radius slider: 1..5 for plain blur, -1..-4 when
    /// <see cref="BlurUseAsSharpen"/> is checked. The -4 step emits the clamped -1.0 directly.
    /// </summary>
    public int BlurRadius
    {
        get => _blurRadius;
        set
        {
            int clamped = Math.Clamp(value, BlurRadiusMinimum, BlurRadiusMaximum);
            if (!SetProperty(ref _blurRadius, clamped)) return;
            NotifyBlurFilterProperties();
        }
    }

    public string BlurRadiusText => FormatBlurRadius(BlurRadius);

    public List<string> BlurRadiusTickLabels =>
        GetCachedTickLabels(ref _blurRadiusTickLabelCache, BlurRadiusMinimum, BlurRadiusMaximum,
            static (min, max) => GenerateBlurRadiusTickLabels(min, max));

    // Same pattern as the FFmpeg cas sliders: labels show the real radius while TickLabelValues
    // keeps every one of them positioned on the slider's own integer step scale.
    public List<int> BlurRadiusTickValues =>
        GetCachedTickValues(ref _blurRadiusTickValueCache, BlurRadiusMinimum, BlurRadiusMaximum,
            static (min, max) => [.. Enumerable.Range(min, max - min + 1)]);

    private static string FormatBlurRadius(int steps)
    {
        if (steps == BlurSharpenRadiusMinimum)
            return BlurSharpenClampedRadiusText;

        return FormatTrimmedDecimal(steps * BlurRadiusStep);
    }

    private static string FormatTrimmedDecimal(double value)
    {
        string text = value.ToString("F3", CultureInfo.InvariantCulture).TrimEnd('0');
        return text.EndsWith('.') ? text + '0' : text;
    }

    // Tick labels carry the real 0.316-based radius, paired with the step counts through
    // TickLabelValues so each label still sits on the slider's own integer scale.
    private static List<string> GenerateBlurRadiusTickLabels(int min, int max)
    {
        List<string> labels = [];
        for (int step = min; step <= max; step++)
            labels.Add(FormatBlurRadius(step));
        return labels;
    }

    public string AviSynthBlurFilter => $"Blur({BlurRadiusText}, {BlurRadiusText})";

    // ASharp only accepts float parameters, but the sliders are integer sliders, so every value is
    // emitted with a fixed ".0" fraction and the control itself needs no decimal support.
    public static int AsharpMaxStrengthMinimum => AsharpMaxStrengthMinimumValue;
    public static int AsharpMaxStrengthMaximum => AsharpMaxStrengthMaximumValue;
    public static int AsharpSensitivityMinimum => AsharpSensitivityMinimumValue;
    public static int AsharpSensitivityMaximum => AsharpSensitivityMaximumValue;
    public static int AsharpBlockEdgeMinimum => AsharpBlockEdgeMinimumValue;
    public static int AsharpBlockEdgeMaximum => AsharpBlockEdgeMaximumValue;

    public int AsharpMaxStrength
    {
        get => _asharpMaxStrength;
        set
        {
            int clamped = Math.Clamp(value, AsharpMaxStrengthMinimum, AsharpMaxStrengthMaximum);
            if (!SetProperty(ref _asharpMaxStrength, clamped)) return;
            NotifyAsharpFilterProperties();
        }
    }

    public int AsharpSensitivity
    {
        get => _asharpSensitivity;
        set
        {
            int clamped = Math.Clamp(value, AsharpSensitivityMinimum, AsharpSensitivityMaximum);
            if (!SetProperty(ref _asharpSensitivity, clamped)) return;
            NotifyAsharpFilterProperties();
        }
    }

    /// <summary>
    /// Block edge suppression slider value. Only used while
    /// <see cref="IsAsharpBlockySourceMitigation"/> is checked; otherwise B becomes
    /// <see cref="AsharpBlockEdgeDisabledText"/>.
    /// </summary>
    public int AsharpBlockEdge
    {
        get => _asharpBlockEdge;
        set
        {
            int clamped = Math.Clamp(value, AsharpBlockEdgeMinimum, AsharpBlockEdgeMaximum);
            if (!SetProperty(ref _asharpBlockEdge, clamped)) return;
            NotifyAsharpFilterProperties();
        }
    }

    private bool _isAsharpBlockySourceMitigation;
    public bool IsAsharpBlockySourceMitigation
    {
        get => _isAsharpBlockySourceMitigation;
        set
        {
            if (!SetProperty(ref _isAsharpBlockySourceMitigation, value)) return;
            NotifyAsharpFilterProperties();
        }
    }

    public string AsharpMaxStrengthText => FormatAsharpParameter(AsharpMaxStrength);
    public string AsharpSensitivityText => FormatAsharpParameter(AsharpSensitivity);
    public string AsharpBlockEdgeText => IsAsharpBlockySourceMitigation
        ? FormatAsharpParameter(AsharpBlockEdge)
        : AsharpBlockEdgeDisabledText;

    public List<string> AsharpMaxStrengthTickLabels =>
        GetCachedTickLabels(ref _asharpMaxStrengthTickLabelCache, AsharpMaxStrengthMinimum, AsharpMaxStrengthMaximum,
            static (min, max) => GenerateAsharpTickLabels(min, max, 5));
    public List<string> AsharpSensitivityTickLabels =>
        GetCachedTickLabels(ref _asharpSensitivityTickLabelCache, AsharpSensitivityMinimum, AsharpSensitivityMaximum,
            static (min, max) => GenerateAsharpTickLabels(min, max, 5));
    public List<string> AsharpBlockEdgeTickLabels =>
        GetCachedTickLabels(ref _asharpBlockEdgeTickLabelCache, AsharpBlockEdgeMinimum, AsharpBlockEdgeMaximum,
            static (min, max) => GenerateAsharpTickLabels(min, max, AsharpBlockEdgeTickLabelCount));

    private static string FormatAsharpParameter(int value) =>
        value.ToString("F1", CultureInfo.InvariantCulture);

    private static List<string> GenerateAsharpTickLabels(int min, int max, int count)
    {
        List<string> labels = [];
        if (count <= 1 || max <= min)
        {
            labels.Add(FormatAsharpParameter(min));
            return labels;
        }

        for (int i = 0; i < count; i++)
            labels.Add(FormatAsharpParameter(min + (max - min) * i / (count - 1)));

        return labels;
    }

    public string AviSynthAsharpFilter
    {
        get
        {
            string pluginsDir = Environment.Is64BitProcess
                ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
                : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
            string asharpPath = Path.Combine(pluginsDir, "ASharp.dll");
            return $"LoadPlugin(\"{asharpPath}\")\r\n" +
                   $"ASharp(T={AsharpMaxStrengthText}, D={AsharpSensitivityText}, B={AsharpBlockEdgeText}, hqbf=true)";
        }
    }

    public string AviSynthAsharpFilterDisplay => BuildPluginLoadDisplay(AviSynthAsharpFilter);
    public string VapourSynthASharpFilterDisplay => BuildPluginLoadDisplay(VapourSynthASharpFilter);

    public string VapourSynthASharpFilter
    {
        get
        {
            string pluginsDir = Environment.Is64BitProcess
                ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
                : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
            string asharpPath = Path.Combine(pluginsDir, "libasharp.dll");

            // VapourSynth parameter names are lowercase. Capitalize boolean
            return $"core.std.LoadPlugin(r\"{asharpPath}\")\r\n" +
                   $"src = core.asharp.ASharp(src, t={AsharpMaxStrengthText}, d={AsharpSensitivityText}, b={AsharpBlockEdgeText}, hqbf=True)";
        }
    }
    private void NotifyBlurFilterProperties()
    {
        NotifyProperties(
            nameof(BlurUseAsSharpen),
            nameof(BlurRadius),
            nameof(BlurRadiusMinimum),
            nameof(BlurRadiusMaximum),
            nameof(BlurRadiusTickCount),
            nameof(BlurRadiusText),
            nameof(BlurRadiusTickLabels),
            nameof(BlurRadiusTickValues),
            nameof(AviSynthBlurFilter),
            nameof(SelectedBlurFilterDisplay));
    }

    private void NotifyAsharpFilterProperties()
    {
        NotifyProperties(
            nameof(AsharpMaxStrength),
            nameof(AsharpSensitivity),
            nameof(AsharpBlockEdge),
            nameof(IsAsharpBlockySourceMitigation),
            nameof(AsharpMaxStrengthText),
            nameof(AsharpSensitivityText),
            nameof(AsharpBlockEdgeText),
            nameof(AviSynthAsharpFilter),
            nameof(AviSynthAsharpFilterDisplay),
            nameof(VapourSynthASharpFilter),
            nameof(VapourSynthASharpFilterDisplay),
            nameof(SelectedAsharpFilterDisplay),
            nameof(SelectedAsharpFilter));
    }

    public static string HisteqTitle => FilterScribeModalLangProvider.Current["SrcScribe.HisteqTitle"];
    public static string HisteqStrengthLabel => FilterScribeModalLangProvider.Current["SrcScribe.HisteqStrengthLabel"];
    public static string HisteqIntensityLabel => FilterScribeModalLangProvider.Current["SrcScribe.HisteqIntensityLabel"];
    public static string HisteqAntibandingLabel => FilterScribeModalLangProvider.Current["SrcScribe.HisteqAntibandingLabel"];
    public static string HisteqHint => FilterScribeModalLangProvider.Current["SrcScribe.HisteqHint"];
    public static string CasTitle => FilterScribeModalLangProvider.Current["SrcScribe.CasTitle"];
    public static string CasStrengthLabel => FilterScribeModalLangProvider.Current["SrcScribe.CasStrengthLabel"];
    public static string CasPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.CasPlanesLabel"];

    // Five evenly spaced ticks, mirroring the ASharp sliders: the slider itself stays integer,
    // while the label and the emitted filter value carry the scaled decimal.
    private static readonly List<int> HisteqStrengthTickValues = GenerateTickValues(
        HisteqStrengthMinimumValue, HisteqStrengthMaximumValue, 5);
    private static readonly List<int> HisteqIntensityTickValues = GenerateTickValues(
        HisteqIntensityMinimumValue, HisteqIntensityMaximumValue, 5);
    private static readonly List<int> CasStrengthTickValues = GenerateTickValues(
        CasStrengthMinimumValue, CasStrengthMaximumValue, 5);
    private static readonly List<int> CasPlanesTickValues =
        [.. Enumerable.Range(CasPlanesMinimumValue, CasPlanesMaximumValue - CasPlanesMinimumValue + 1)];

    private static readonly List<string> HisteqStrengthTickLabelsList =
        GenerateScaledTickLabels(HisteqStrengthTickValues, HisteqStrengthScale);
    private static readonly List<string> HisteqIntensityTickLabelsList =
        GenerateScaledTickLabels(HisteqIntensityTickValues, HisteqIntensityScale);
    private static readonly List<string> CasStrengthTickLabelsList =
        GenerateScaledTickLabels(CasStrengthTickValues, CasStrengthScale);

    private static readonly string[] CasPlaneMappings =
        ["Y/G", "U/B", "YU/GB", "V/R", "YV/GR", "UV/BR", "YUV/GBR", "A/A", "YA/GA",
         "UA/BA", "YUA/GBA", "VA/RA", "YVA/GRA", "UVA/BRA", "YUVA/GBRA"];

    // Ticks stay plain integers: the full plane names would crowd the axis, and the value popup
    // above the thumb already spells out the plane mapping for the current value.
    private static readonly List<string> CasPlanesTickLabelsList =
        [.. CasPlanesTickValues.Select(value => value.ToString())];

    public static int HisteqStrengthMinimum => HisteqStrengthMinimumValue;
    public static int HisteqStrengthMaximum => HisteqStrengthMaximumValue;
    public static int HisteqIntensityMinimum => HisteqIntensityMinimumValue;
    public static int HisteqIntensityMaximum => HisteqIntensityMaximumValue;
    public static int CasStrengthMinimum => CasStrengthMinimumValue;
    public static int CasStrengthMaximum => CasStrengthMaximumValue;
    public static int CasPlanesMinimum => CasPlanesMinimumValue;
    public static int CasPlanesMaximum => CasPlanesMaximumValue;

    public static List<int> HisteqStrengthTickValuesList => HisteqStrengthTickValues;
    public static List<int> HisteqIntensityTickValuesList => HisteqIntensityTickValues;
    public static List<int> CasStrengthTickValuesList => CasStrengthTickValues;
    public static List<int> CasPlanesTickValuesList => CasPlanesTickValues;
    public static List<string> HisteqStrengthTickLabels => HisteqStrengthTickLabelsList;
    public static List<string> HisteqIntensityTickLabels => HisteqIntensityTickLabelsList;
    public static List<string> CasStrengthTickLabels => CasStrengthTickLabelsList;
    public static List<string> CasPlanesTickLabels => CasPlanesTickLabelsList;

    public int HisteqStrength
    {
        get => _histeqStrength;
        set
        {
            int clamped = Math.Clamp(value, HisteqStrengthMinimum, HisteqStrengthMaximum);
            if (!SetProperty(ref _histeqStrength, clamped)) return;
            NotifyHisteqFilterProperties();
        }
    }

    public int HisteqIntensity
    {
        get => _histeqIntensity;
        set
        {
            int clamped = Math.Clamp(value, HisteqIntensityMinimum, HisteqIntensityMaximum);
            if (!SetProperty(ref _histeqIntensity, clamped)) return;
            NotifyHisteqFilterProperties();
        }
    }

    public bool IsHisteqAntibandingNone
    {
        get => _histeqAntibanding == HisteqAntibandingNoneValue;
        set
        {
            if (value) SetHisteqAntibanding(HisteqAntibandingNoneValue);
            else RefreshHisteqAntibandingSelection();
        }
    }

    public bool IsHisteqAntibandingWeak
    {
        get => _histeqAntibanding == HisteqAntibandingWeakValue;
        set
        {
            if (value) SetHisteqAntibanding(HisteqAntibandingWeakValue);
            else RefreshHisteqAntibandingSelection();
        }
    }

    public bool IsHisteqAntibandingStrong
    {
        get => _histeqAntibanding == HisteqAntibandingStrongValue;
        set
        {
            if (value) SetHisteqAntibanding(HisteqAntibandingStrongValue);
            else RefreshHisteqAntibandingSelection();
        }
    }

    private void SetHisteqAntibanding(string value)
    {
        _histeqAntibanding = value;
        // Always refresh the group so clicking the already-selected checkbox snaps back on.
        NotifyHisteqFilterProperties();
    }

    private void RefreshHisteqAntibandingSelection()
    {
        NotifyProperties(
            nameof(IsHisteqAntibandingNone),
            nameof(IsHisteqAntibandingWeak),
            nameof(IsHisteqAntibandingStrong));
    }

    public int CasStrength
    {
        get => _casStrength;
        set
        {
            int clamped = Math.Clamp(value, CasStrengthMinimum, CasStrengthMaximum);
            if (!SetProperty(ref _casStrength, clamped)) return;
            NotifyCasFilterProperties();
        }
    }

    public int CasPlanes
    {
        get => _casPlanes;
        set
        {
            int clamped = Math.Clamp(value, CasPlanesMinimum, CasPlanesMaximum);
            if (!SetProperty(ref _casPlanes, clamped)) return;
            NotifyCasFilterProperties();
        }
    }

    public string HisteqStrengthText => FormatTrimmedDecimal(HisteqStrength * HisteqStrengthScale);
    public string HisteqIntensityText => FormatTrimmedDecimal(HisteqIntensity * HisteqIntensityScale);
    public string CasStrengthText => FormatTrimmedDecimal(CasStrength * CasStrengthScale);
    public string CasPlanesText => CasPlaneMappings[CasPlanes - 1];

    private string HisteqFilterChain =>
        $"histeq=strength={HisteqStrengthText}:intensity={HisteqIntensityText}:antibanding={_histeqAntibanding}";
    private string CasFilterChain =>
        $"cas=strength={CasStrengthText}:planes={CasPlanes}";

    public string HisteqFilter => $"-filter:v \"{HisteqFilterChain}\"";
    public string HisteqFilterDisplay => HisteqFilterChain;
    public string CasFilter => $"-filter:v \"{CasFilterChain}\"";
    public string CasFilterDisplay => CasFilterChain;

    public static string ClaheTitle => FilterScribeModalLangProvider.Current["SrcScribe.ClaheTitle"];
    public static string ClaheLimitLabel => FilterScribeModalLangProvider.Current["SrcScribe.ClaheLimitLabel"];
    public static string ClaheLimitMapLabel => FilterScribeModalLangProvider.Current["SrcScribe.ClaheLimitMapLabel"];
    public static string ClaheTilesHorizontalLabel => FilterScribeModalLangProvider.Current["SrcScribe.ClaheTilesHorizontalLabel"];
    public static string ClaheTilesVerticalLabel => FilterScribeModalLangProvider.Current["SrcScribe.ClaheTilesVerticalLabel"];

    // The limit knobs stay at raw 0..256 slider positions; when the bit-depth map checkbox
    // is on, the label text follows the same limit * 2^(bd-8) scaling ClaheEffectiveLimit
    // applies, so the ticks agree with the popup text (mirrors the Levels range tick switch).
    private static readonly List<int> ClaheLimitTickKnobValues =
        GenerateTickValues(ClaheLimitMinimumValue, ClaheLimitMaximumValue, 5);
    private static readonly List<int> ClaheTilesTickValuesList =
        GenerateTickValues(ClaheTilesMinimumValue, ClaheTilesMaximumValue, 5);
    private static readonly List<string> ClaheTilesTickLabelsList =
        GenerateIntegerTickLabels(ClaheTilesTickValuesList);

    public static int ClaheLimitMinimum => ClaheLimitMinimumValue;
    public static int ClaheLimitMaximum => ClaheLimitMaximumValue;
    public static int ClaheTilesMinimum => ClaheTilesMinimumValue;
    public static int ClaheTilesMaximum => ClaheTilesMaximumValue;
    public List<int> ClaheLimitTickValues => ClaheLimitTickKnobValues;
    public List<string> ClaheLimitTickLabels =>
        GenerateIntegerTickLabels([.. ClaheLimitTickKnobValues.Select(value =>
            _claheLimitMapToBitDepth ? value * (1 << (ClaheLimitBitDepth - 8)) : value)]);
    public static List<int> ClaheTilesTickValues => ClaheTilesTickValuesList;
    public static List<string> ClaheTilesTickLabels => ClaheTilesTickLabelsList;

    // Shared source-range probe: full/PC and RGB count as full range, limited/TV as limited.
    private bool SourceIsFullRange
    {
        get
        {
            string? range = _sourceColorRange;
            if (range is "pc" or "full" or "jpeg") return true;
            if (range is "tv" or "limited" or "mpeg") return false;
            return _sourceFormat.LooksLikeRgb;
        }
    }

    public string ClaheHint
    {
        get
        {
            FilterScribeModalLangProvider provider = FilterScribeModalLangProvider.Current;
            bool fullRange = SourceIsFullRange;
            string range = provider[fullRange ? "SrcScribe.ClaheRangeFull" : "SrcScribe.ClaheRangeLimited"];
            string ratio = provider[fullRange ? "SrcScribe.ClaheRatioFull" : "SrcScribe.ClaheRatioLimited"];
            return string.Format(provider["SrcScribe.ClaheHint"], range, ratio);
        }
    }

    // 32-bit float sources count as 16-bit: vszip quantizes them to 16-bit histogram bins.
    private int ClaheLimitBitDepth => _sourceBitDepth switch
    {
        >= 8 and <= 16 => _sourceBitDepth,
        32 => 16,
        _ => 8
    };

    private int ClaheEffectiveLimit
    {
        get
        {
            if (!_claheLimitMapToBitDepth) return _claheLimit;
            long mapped = (long)_claheLimit * (1L << ClaheLimitBitDepth) / 256L;
            return (int)Math.Clamp(mapped, 0L, int.MaxValue);
        }
    }

    public int ClaheLimit
    {
        get => _claheLimit;
        set
        {
            int clamped = Math.Clamp(value, ClaheLimitMinimum, ClaheLimitMaximum);
            if (!SetProperty(ref _claheLimit, clamped)) return;
            NotifyClaheFilterProperties();
        }
    }

    public bool ClaheLimitMapToBitDepth
    {
        get => _claheLimitMapToBitDepth;
        set
        {
            if (!SetProperty(ref _claheLimitMapToBitDepth, value)) return;
            NotifyClaheFilterProperties();
        }
    }

    // 8-bit sources already use the slider value directly, so the bit-depth mapping is inert.
    public bool IsClaheLimitMapToBitDepthEnabled => _sourceBitDepth != 8;

    public string ClaheLimitText => ClaheEffectiveLimit.ToString(CultureInfo.InvariantCulture);

    public int ClaheTilesHorizontal
    {
        get => _claheTilesHorizontal;
        set
        {
            int clamped = Math.Clamp(value, ClaheTilesMinimum, ClaheTilesMaximum);
            if (!SetProperty(ref _claheTilesHorizontal, clamped)) return;
            NotifyClaheFilterProperties();
        }
    }

    public int ClaheTilesVertical
    {
        get => _claheTilesVertical;
        set
        {
            int clamped = Math.Clamp(value, ClaheTilesMinimum, ClaheTilesMaximum);
            if (!SetProperty(ref _claheTilesVertical, clamped)) return;
            NotifyClaheFilterProperties();
        }
    }

    public string ClaheFilter
    {
        get
        {
            int horizontalTiles = _claheTilesHorizontal;
            int verticalTiles = _claheTilesVertical;
            if (_claheLimit == 0 || (horizontalTiles == 0 && verticalTiles == 0))
                return LangProviderBase.NAText;

            string pluginsDir = BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");
            return BuildVszipPluginLoad(pluginsDir) + "\r\n" +
                $"src = core.vszip.CLAHE(src, limit={ClaheEffectiveLimit}, tiles=[{horizontalTiles},{verticalTiles}])";
        }
    }

    public string ClaheFilterDisplay => BuildPluginLoadDisplay(ClaheFilter);

    private void NotifyClaheFilterProperties()
    {
        NotifyProperties(
            nameof(ClaheLimit),
            nameof(ClaheLimitMapToBitDepth),
            nameof(ClaheLimitText),
            nameof(ClaheLimitTickLabels),
            nameof(ClaheTilesHorizontal),
            nameof(ClaheTilesVertical),
            nameof(ClaheFilter),
            nameof(ClaheFilterDisplay),
            nameof(ClaheHint));
    }

    /// <summary>
    /// AviSynth CAS (CAS_avs.dll). sharpness is shared with the ffmpeg cas slider, and the
    /// y/u/v flags use the same 3 = process / 2 = skip values as the AviSynth hqdn3d checkboxes.
    /// </summary>
    public string AviSynthCasFilter
    {
        get
        {
            string casPath = Path.Combine(CasPluginDirectory, "CAS_avs.dll");
            return $"LoadPlugin(\"{casPath}\")\r\n" +
                $"CAS(sharpness={CasStrengthText}, y={(AvsCasApplyY ? 3 : 2)}, u={(AvsCasApplyU ? 3 : 2)}, v={(AvsCasApplyV ? 3 : 2)})";
        }
    }

    public string AviSynthCasFilterDisplay => BuildPluginLoadDisplay(AviSynthCasFilter);

    /// <summary>
    /// VapourSynth CAS (cas_vs.dll). planes is the plane index list behind the shared
    /// <see cref="CasPlanes"/> value, written the same way as the vs-zipcl Deband planes.
    /// </summary>
    public string VapourSynthCasFilter
    {
        get
        {
            string casPath = Path.Combine(CasPluginDirectory, "cas_vs.dll");
            string planes = string.Join(", ", GetSelectedCasPlanes());
            return $"core.std.LoadPlugin(r\"{casPath}\")\r\n" +
                   $"src = core.cas.CAS(src, {CasStrengthText}, planes=[{planes}])";
        }
    }

    public string VapourSynthCasFilterDisplay => BuildPluginLoadDisplay(VapourSynthCasFilter);

    public string SelectedCasFilterDisplay =>
        GetSelectedTabFilter(AviSynthCasFilterDisplay, VapourSynthCasFilterDisplay, CasFilterDisplay);
    public string SelectedCasFilter =>
        GetSelectedTabFilter(AviSynthCasFilter, VapourSynthCasFilter, CasFilter);

    public bool AvsCasApplyY
    {
        get => _avsCasApplyY;
        set
        {
            if (!SetProperty(ref _avsCasApplyY, value)) return;
            NotifyCasFilterProperties();
        }
    }

    public bool AvsCasApplyU
    {
        get => _avsCasApplyU;
        set
        {
            if (!SetProperty(ref _avsCasApplyU, value)) return;
            NotifyCasFilterProperties();
        }
    }

    public bool AvsCasApplyV
    {
        get => _avsCasApplyV;
        set
        {
            if (!SetProperty(ref _avsCasApplyV, value)) return;
            NotifyCasFilterProperties();
        }
    }

    /// <summary>
    /// VapourSynth plane checkboxes over the ffmpeg <see cref="CasPlanes"/> bit field:
    /// bit 0 is plane 0, bit 1 plane 1, and so on, so the three tabs keep one plane selection.
    /// </summary>
    public bool IsCasPlane0
    {
        get => (CasPlanes & CasPlaneBit(0)) != 0;
        set => SetCasPlane(0, value);
    }

    public bool IsCasPlane1
    {
        get => (CasPlanes & CasPlaneBit(1)) != 0;
        set => SetCasPlane(1, value);
    }

    public bool IsCasPlane2
    {
        get => (CasPlanes & CasPlaneBit(2)) != 0;
        set => SetCasPlane(2, value);
    }

    public bool IsCasPlane3
    {
        get => (CasPlanes & CasPlaneBit(3)) != 0;
        set => SetCasPlane(3, value);
    }

    public bool IsCasPlane1Available => SourcePlaneCount >= 2;
    public bool IsCasPlane2Available => SourcePlaneCount >= 3;
    public bool IsCasPlane3Available => SourcePlaneCount >= 4;

    private static int CasPlaneBit(int index) => 1 << index;

    private bool IsCasPlaneAvailable(int index) => index switch
    {
        0 => true,
        1 => IsCasPlane1Available,
        2 => IsCasPlane2Available,
        3 => IsCasPlane3Available,
        _ => false,
    };

    private void SetCasPlane(int index, bool value)
    {
        if (!IsCasPlaneAvailable(index))
        {
            NotifyCasPlaneProperties();
            return;
        }

        int next = value ? CasPlanes | CasPlaneBit(index) : CasPlanes & ~CasPlaneBit(index);
        // Keep at least one plane selected so CAS never emits an empty planes list.
        if (next < CasPlanesMinimumValue)
        {
            NotifyCasPlaneProperties();
            return;
        }

        CasPlanes = next;
    }

    private List<int> GetSelectedCasPlanes()
    {
        List<int> planes = [];
        for (int index = 0; index <= 3; index++)
        {
            if (IsCasPlaneAvailable(index) && (CasPlanes & CasPlaneBit(index)) != 0)
                planes.Add(index);
        }

        // The ffmpeg planes slider can offer planes this source does not carry.
        if (planes.Count == 0) planes.Add(0);
        return planes;
    }

    private static string CasPluginDirectory => Environment.Is64BitProcess
        ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
        : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");

    private static List<int> GenerateTickValues(int min, int max, int count)
    {
        List<int> values = [];
        if (count <= 1 || max <= min)
        {
            values.Add(min);
            return values;
        }

        for (int i = 0; i < count; i++)
            values.Add(min + (max - min) * i / (count - 1));

        return values;
    }

    private static List<string> GenerateScaledTickLabels(IEnumerable<int> values, double scale) =>
        [.. values.Select(value => FormatTrimmedDecimal(value * scale))];

    private void NotifyHisteqFilterProperties()
    {
        NotifyProperties(
            nameof(HisteqStrength),
            nameof(HisteqIntensity),
            nameof(IsHisteqAntibandingNone),
            nameof(IsHisteqAntibandingWeak),
            nameof(IsHisteqAntibandingStrong),
            nameof(HisteqStrengthText),
            nameof(HisteqIntensityText),
            nameof(HisteqFilter),
            nameof(HisteqFilterDisplay));
    }

    private void NotifyCasFilterProperties()
    {
        NotifyProperties(
            nameof(CasStrength),
            nameof(CasPlanes),
            nameof(CasStrengthText),
            nameof(CasPlanesText),
            nameof(CasFilter),
            nameof(CasFilterDisplay),
            nameof(AvsCasApplyY),
            nameof(AvsCasApplyU),
            nameof(AvsCasApplyV),
            nameof(AviSynthCasFilter),
            nameof(AviSynthCasFilterDisplay),
            nameof(VapourSynthCasFilter),
            nameof(VapourSynthCasFilterDisplay),
            nameof(SelectedCasFilter),
            nameof(SelectedCasFilterDisplay));
        NotifyCasPlaneProperties();
    }

    private void NotifyCasPlaneProperties()
    {
        NotifyProperties(
            nameof(IsCasPlane0),
            nameof(IsCasPlane1),
            nameof(IsCasPlane2),
            nameof(IsCasPlane3));
    }

    private void NotifyCasPlanesAvailability()
    {
        NotifyProperties(
            nameof(IsCasPlane1Available),
            nameof(IsCasPlane2Available),
            nameof(IsCasPlane3Available));
        NotifyCasPlaneProperties();
        OnPropertyChanged(nameof(VapourSynthCasFilter));
        OnPropertyChanged(nameof(VapourSynthCasFilterDisplay));
        OnPropertyChanged(nameof(SelectedCasFilter));
        OnPropertyChanged(nameof(SelectedCasFilterDisplay));
    }

    #region Levels (FFmpeg lutyuv, AVS/VS Levels, Photoshop-style tonal range)

    public static string LevelsRangeTitle => FilterScribeModalLangProvider.Current["Levels"];
    public static string LevelsRangePointsLabel => FilterScribeModalLangProvider.Current["SrcScribe.LevelsRangePointsLabel"];
    public static string LevelsRangeUChromaPointsLabel => FilterScribeModalLangProvider.Current["SrcScribe.LevelsRangeUChromaPointsLabel"];
    public static string LevelsRangeVChromaPointsLabel => FilterScribeModalLangProvider.Current["SrcScribe.LevelsRangeVChromaPointsLabel"];
    public static string LevelsRangeCompressLabel => FilterScribeModalLangProvider.Current["SrcScribe.LevelsRangeCompressLabel"];
    public static string LevelsRangeStretchLabel => FilterScribeModalLangProvider.Current["SrcScribe.LevelsRangeStretchLabel"];

    public static int LevelsRangeMinimum => LevelsRangeMinimumValue;
    public static int LevelsRangeMaximum => LevelsRangeMaximumValue;
    public static int LevelsRangeMinimumGap => LevelsRangeMinimumGapValue;

    // Tick knobs sit at fixed positions in the 0..255 slider domain; the label text shows
    // the output code value each knob maps to in the active mode: stretch maps the knob
    // range onto the full code range (0..2^bd-1, the 0..255 set at 8 bit), compress maps
    // it onto the limited output range (16..235 luma / 16..240 chroma). Each label is the
    // mapped value at its knob position so the ticks agree with the popup texts.
    private static readonly List<int> LevelsRangeTickKnobValues =
        GenerateTickValues(LevelsRangeMinimumValue, LevelsRangeMaximumValue, 5);

    private double LevelsRangeMapKnob(int knob, int domainMin, int domainMax) =>
        domainMin + knob * (double)(domainMax - domainMin) / LevelsRangeMaximumValue;

    private List<string> LevelsMappedTickLabels(int domainMin, int domainMax) =>
        GenerateIntegerTickLabels([.. LevelsRangeTickKnobValues.Select(value =>
            (int)Math.Round(LevelsRangeMapKnob(value, domainMin, domainMax)))]);

    public List<int> LevelsRangeTickValues => LevelsRangeTickKnobValues;
    public List<string> LevelsRangeTickLabels =>
        LevelsMappedTickLabels(LevelsRangeLumaOutMin, LevelsRangeLumaOutMax);

    // U and V windows map through the same chroma output domain, so both chroma sliders share
    // one tick label list.
    public List<string> LevelsRangeChromaTickLabels =>
        LevelsMappedTickLabels(LevelsRangeChromaOutMin, LevelsRangeChromaOutMax);

    // Same bit-depth view the vszip CLAHE limit uses: 32-bit float sources count as 16-bit.
    private int LevelsRangeBitDepth => _sourceBitDepth switch
    {
        >= 8 and <= 16 => _sourceBitDepth,
        32 => 16,
        _ => 8
    };

    private int LevelsRangeCodeMax => (1 << LevelsRangeBitDepth) - 1;

    // Fixed input bounds follow the source's native range: full range 0..2^bd-1, limited
    // range 16..235 scaled up to the bit depth. The slider never moves these.
    private int LevelsRangeYMin => SourceIsFullRange ? 0 : 16 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeYMax => SourceIsFullRange ? LevelsRangeCodeMax : 235 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeYSourceRange => LevelsRangeYMax - LevelsRangeYMin;

    // Chroma shares the limited-range floor (16) but reaches 240 instead of 235.
    private int LevelsRangeChromaSourceMin => SourceIsFullRange ? 0 : 16 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeChromaSourceMax => SourceIsFullRange ? LevelsRangeCodeMax : 240 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeChromaSourceRange => LevelsRangeChromaSourceMax - LevelsRangeChromaSourceMin;

    // The slider always controls the output window. Stretch maps the 0..255 knob domain
    // onto the full code range (limited input expands to full output); compress maps it
    // onto the limited output range (full input folds into limited output).
    private int LevelsRangeLumaOutMin => _levelsRangeStretch ? 0 : 16 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeLumaOutMax => _levelsRangeStretch ? LevelsRangeCodeMax : 235 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeChromaOutMin => _levelsRangeStretch ? 0 : 16 << (LevelsRangeBitDepth - 8);
    private int LevelsRangeChromaOutMax => _levelsRangeStretch ? LevelsRangeCodeMax : 240 << (LevelsRangeBitDepth - 8);

    private double LevelsRangeLo => LevelsRangeMapKnob(_levelsRangeMin, LevelsRangeLumaOutMin, LevelsRangeLumaOutMax);
    private double LevelsRangeHi => LevelsRangeMapKnob(_levelsRangeMax, LevelsRangeLumaOutMin, LevelsRangeLumaOutMax);

    // U and V each get their own slider window; both map through the same chroma output domain.
    private (double lo, double hi) LevelsRangeChromaWindow(int min, int max) =>
        (LevelsRangeMapKnob(min, LevelsRangeChromaOutMin, LevelsRangeChromaOutMax),
         LevelsRangeMapKnob(max, LevelsRangeChromaOutMin, LevelsRangeChromaOutMax));

    private (double lo, double hi) LevelsRangeUChromaWindow =>
        LevelsRangeChromaWindow(_levelsRangeUChromaMin, _levelsRangeUChromaMax);
    private (double lo, double hi) LevelsRangeVChromaWindow =>
        LevelsRangeChromaWindow(_levelsRangeVChromaMin, _levelsRangeVChromaMax);

    public int LevelsRangeMin
    {
        get => _levelsRangeMin;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeMin, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    public int LevelsRangeMax
    {
        get => _levelsRangeMax;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeMax, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    public int LevelsRangeUChromaMin
    {
        get => _levelsRangeUChromaMin;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeUChromaMin, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    public int LevelsRangeUChromaMax
    {
        get => _levelsRangeUChromaMax;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeUChromaMax, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    public int LevelsRangeVChromaMin
    {
        get => _levelsRangeVChromaMin;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeVChromaMin, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    public int LevelsRangeVChromaMax
    {
        get => _levelsRangeVChromaMax;
        set
        {
            int clamped = Math.Clamp(value, LevelsRangeMinimumValue, LevelsRangeMaximumValue);
            if (!SetProperty(ref _levelsRangeVChromaMax, clamped)) return;
            NotifyLevelsRangeFilterProperties();
        }
    }

    // Compress/Stretch as a single-select pair like F2QSharp's Linear/Focus: exactly
    // one stays checked, so unchecking the active one flips back to the other.
    private void SetLevelsRangeStretch(bool stretch)
    {
        if (_levelsRangeStretch == stretch) return;
        if (!SetProperty(ref _levelsRangeStretch, stretch)) return;
        NotifyLevelsRangeFilterProperties();
    }

    public bool IsLevelsRangeStretch
    {
        get => _levelsRangeStretch;
        set => SetLevelsRangeStretch(value);
    }

    public bool IsLevelsRangeCompress
    {
        get => !_levelsRangeStretch;
        set
        {
            if (value) SetLevelsRangeStretch(false);
            else if (!_levelsRangeStretch) SetLevelsRangeStretch(true);
        }
    }

    /// <summary>
    /// FFmpeg Levels plane checkboxes follow lutyuv's y/u/v inputs. Availability follows the
    /// source plane count and at least one plane stays selected, matching the VapourSynth pickers.
    /// </summary>
    public bool IsLevelsRangePlaneY
    {
        get => (_levelsRangePlanes & LevelsRangePlaneBit(0)) != 0;
        set => SetLevelsRangePlane(0, value);
    }

    public bool IsLevelsRangePlaneU
    {
        get => (_levelsRangePlanes & LevelsRangePlaneBit(1)) != 0;
        set => SetLevelsRangePlane(1, value);
    }

    public bool IsLevelsRangePlaneV
    {
        get => (_levelsRangePlanes & LevelsRangePlaneBit(2)) != 0;
        set => SetLevelsRangePlane(2, value);
    }

    public bool IsLevelsRangePlaneUAvailable => SourcePlaneCount >= 2;
    public bool IsLevelsRangePlaneVAvailable => SourcePlaneCount >= 3;

    // AviSynth Levels has no per-plane argument, so the AVS tab always shows the luma window
    // and hides the U/V ranges along with the FFmpeg/VapourSynth plane pickers.
    public bool IsLevelsRangeLumaVisible => IsLevelsRangePlaneY || IsAvsTabSelected;
    public bool IsLevelsRangeUVisible => IsLevelsRangePlaneU && !IsAvsTabSelected;
    public bool IsLevelsRangeVVisible => IsLevelsRangePlaneV && !IsAvsTabSelected;

    private static int LevelsRangePlaneBit(int index) => 1 << index;

    private bool IsLevelsRangePlaneAvailable(int index) => index switch
    {
        0 => true,
        1 => IsLevelsRangePlaneUAvailable,
        2 => IsLevelsRangePlaneVAvailable,
        _ => false,
    };

    private bool IsLevelsRangePlaneSelected(int index) =>
        IsLevelsRangePlaneAvailable(index) && (_levelsRangePlanes & LevelsRangePlaneBit(index)) != 0;

    private void SetLevelsRangePlane(int index, bool value)
    {
        if (!IsLevelsRangePlaneAvailable(index))
        {
            NotifyLevelsRangePlaneProperties();
            return;
        }

        int next = value
            ? _levelsRangePlanes | LevelsRangePlaneBit(index)
            : _levelsRangePlanes & ~LevelsRangePlaneBit(index);
        // Keep at least one plane selected so lutyuv never ends up with an empty plane set.
        if (next < 1)
        {
            NotifyLevelsRangePlaneProperties();
            return;
        }

        if (!SetProperty(ref _levelsRangePlanes, next)) return;
        NotifyLevelsRangeFilterProperties();
    }

    private bool LevelsRangeYIsIdentity =>
        LevelsRangeLo == LevelsRangeYMin && LevelsRangeHi == LevelsRangeYMax;

    private bool LevelsRangeUChromaIsIdentity =>
        LevelsRangeUChromaWindow.lo == LevelsRangeChromaSourceMin && LevelsRangeUChromaWindow.hi == LevelsRangeChromaSourceMax;

    private bool LevelsRangeVChromaIsIdentity =>
        LevelsRangeVChromaWindow.lo == LevelsRangeChromaSourceMin && LevelsRangeVChromaWindow.hi == LevelsRangeChromaSourceMax;

    // Selected planes whose mapping actually changes pixels; identity planes pass through.
    public bool IsLevelsRangeInsertEnabled =>
        (IsLevelsRangePlaneSelected(0) && !LevelsRangeYIsIdentity)
        || (IsLevelsRangePlaneSelected(1) && !LevelsRangeUChromaIsIdentity)
        || (IsLevelsRangePlaneSelected(2) && !LevelsRangeVChromaIsIdentity);

    // Exact mapped output values (code domain), mirroring the CLAHE slider's effective-limit text.
    public string LevelsRangeMinText => FormatLevelsValue(LevelsRangeLo);
    public string LevelsRangeMaxText => FormatLevelsValue(LevelsRangeHi);
    public string LevelsRangeUChromaMinText => FormatLevelsValue(LevelsRangeUChromaWindow.lo);
    public string LevelsRangeUChromaMaxText => FormatLevelsValue(LevelsRangeUChromaWindow.hi);
    public string LevelsRangeVChromaMinText => FormatLevelsValue(LevelsRangeVChromaWindow.lo);
    public string LevelsRangeVChromaMaxText => FormatLevelsValue(LevelsRangeVChromaWindow.hi);

    private static string FormatLevelsValue(double value)
    {
        string text = FormatTrimmedDecimal(value);
        return text.EndsWith(".0", StringComparison.Ordinal) ? text[..^2] : text;
    }

    // [sourceMin, sourceMax] is the fixed input window (the source's native range); [lo, hi]
    // is the output window the slider controls. An end that stays at the input bound keeps
    // its clip bound open to 0 / the format maximum so super-black/super-white survive.
    // "val" is ffmpeg's internal per-pixel input variable.
    private string BuildLevelsRangeExpression(
        double lo,
        double hi,
        int sourceMin,
        int sourceMax,
        int sourceRange,
        double newRange)
    {
        string sourceMinText = sourceMin.ToString(CultureInfo.InvariantCulture);
        string codeMax = LevelsRangeCodeMax.ToString(CultureInfo.InvariantCulture);
        string loText = FormatTrimmedDecimal(lo);
        string hiText = FormatTrimmedDecimal(hi);
        string sourceRangeText = FormatTrimmedDecimal(sourceRange);
        string newRangeText = FormatTrimmedDecimal(newRange);
        bool movedLo = lo != sourceMin;
        bool movedHi = hi != sourceMax;

        string expr = $"{loText}+(val-{sourceMinText})*{newRangeText}/{sourceRangeText}";
        string floor = movedLo ? loText : "0";
        string ceil = movedHi ? hiText : codeMax;
        return $"clip({expr},{floor},{ceil})+0.5";
    }

    private string LevelsRangeFilterChain
    {
        get
        {
            if (!IsLevelsRangeInsertEnabled) return string.Empty;

            bool yEffective = IsLevelsRangePlaneSelected(0) && !LevelsRangeYIsIdentity;
            (double uLo, double uHi) = LevelsRangeUChromaWindow;
            (double vLo, double vHi) = LevelsRangeVChromaWindow;

            string y = yEffective
                ? $"'{BuildLevelsRangeExpression(LevelsRangeLo, LevelsRangeHi, LevelsRangeYMin, LevelsRangeYMax, LevelsRangeYSourceRange, LevelsRangeHi - LevelsRangeLo)}'"
                : "val";
            string u = IsLevelsRangePlaneSelected(1) && !LevelsRangeUChromaIsIdentity
                ? $"'{BuildLevelsRangeExpression(uLo, uHi, LevelsRangeChromaSourceMin, LevelsRangeChromaSourceMax, LevelsRangeChromaSourceRange, uHi - uLo)}'"
                : "val";
            string v = IsLevelsRangePlaneSelected(2) && !LevelsRangeVChromaIsIdentity
                ? $"'{BuildLevelsRangeExpression(vLo, vHi, LevelsRangeChromaSourceMin, LevelsRangeChromaSourceMax, LevelsRangeChromaSourceRange, vHi - vLo)}'"
                : "val";
            return $"lutyuv=y={y}:u={u}:v={v}";
        }
    }

    public string LevelsRangeFilter => IsLevelsRangeInsertEnabled
        ? $"-filter:v \"{LevelsRangeFilterChain}\""
        : LangProviderBase.NAText;
    public string LevelsRangeFilterDisplay => IsLevelsRangeInsertEnabled
        ? LevelsRangeFilterChain
        : LangProviderBase.NAText;

    // VapourSynth std.Levels: min_in/max_in stay at the source's native input window and the
    // slider controls min_out/max_out. Identity happens when the output window equals the
    // input window for that plane.
    private bool LevelsRangeVsYEffective =>
        IsLevelsRangePlaneSelected(0) && !LevelsRangeYIsIdentity;

    private bool LevelsRangeVsUEffective =>
        IsLevelsRangePlaneSelected(1) && !LevelsRangeUChromaIsIdentity;

    private bool LevelsRangeVsVEffective =>
        IsLevelsRangePlaneSelected(2) && !LevelsRangeVChromaIsIdentity;

    public bool IsVapourSynthLevelsRangeInsertEnabled =>
        LevelsRangeVsYEffective || LevelsRangeVsUEffective || LevelsRangeVsVEffective;

    public string VapourSynthLevelsRangeFilter
    {
        get
        {
            if (!IsVapourSynthLevelsRangeInsertEnabled) return LangProviderBase.NAText;

            string lumaInLo = LevelsRangeYMin.ToString(CultureInfo.InvariantCulture);
            string lumaInHi = LevelsRangeYMax.ToString(CultureInfo.InvariantCulture);
            string chromaInLo = LevelsRangeChromaSourceMin.ToString(CultureInfo.InvariantCulture);
            string chromaInHi = LevelsRangeChromaSourceMax.ToString(CultureInfo.InvariantCulture);
            List<(string inLo, string inHi, string lo, string hi, List<int> planes)> groups = [];
            if (LevelsRangeVsYEffective)
                groups.Add((lumaInLo, lumaInHi, FormatTrimmedDecimal(LevelsRangeLo), FormatTrimmedDecimal(LevelsRangeHi), [0]));
            if (LevelsRangeVsUEffective)
            {
                (double lo, double hi) = LevelsRangeUChromaWindow;
                groups.Add((chromaInLo, chromaInHi, FormatTrimmedDecimal(lo), FormatTrimmedDecimal(hi), [1]));
            }
            if (LevelsRangeVsVEffective)
            {
                (double lo, double hi) = LevelsRangeVChromaWindow;
                groups.Add((chromaInLo, chromaInHi, FormatTrimmedDecimal(lo), FormatTrimmedDecimal(hi), [2]));
            }

            // Planes sharing the same input and output windows merge into one call.
            List<(string inLo, string inHi, string lo, string hi, List<int> planes)> merged = [];
            foreach ((string inLo, string inHi, string lo, string hi, List<int> planes) in groups)
            {
                int match = merged.FindIndex(m => m.inLo == inLo && m.inHi == inHi && m.lo == lo && m.hi == hi);
                if (match >= 0) merged[match].planes.AddRange(planes);
                else merged.Add((inLo, inHi, lo, hi, planes));
            }

            return string.Join("\r\n", merged.Select(m =>
                $"src = core.std.Levels(src, min_in={m.inLo}, max_in={m.inHi}, min_out={m.lo}, max_out={m.hi}, planes=[{string.Join(", ", m.planes)}])"));
        }
    }

    // AviSynth's native Levels() combines the range window and gamma in a single call.
    // Input bounds stay at the source's native luma window (Levels has no planes argument)
    // and the slider drives output_low/output_high.
    public bool IsAviSynthLevelsRangeInsertEnabled => !LevelsRangeYIsIdentity;

    public string AviSynthLevelsRangeFilter
    {
        get
        {
            if (!IsAviSynthLevelsRangeInsertEnabled) return LangProviderBase.NAText;

            // Levels takes positional arguments only (no named parameters):
            // Levels(input_low, gamma, input_high, output_low, output_high).
            string inLo = LevelsRangeYMin.ToString(CultureInfo.InvariantCulture);
            string inHi = LevelsRangeYMax.ToString(CultureInfo.InvariantCulture);
            string lo = FormatTrimmedDecimal(LevelsRangeLo);
            string hi = FormatTrimmedDecimal(LevelsRangeHi);
            string gamma = FormatTrimmedDecimal(1);
            return $"Levels({inLo}, {gamma}, {inHi}, {lo}, {hi})";
        }
    }

    public string SelectedLevelsRangeFilter =>
        GetSelectedTabFilter(AviSynthLevelsRangeFilter, VapourSynthLevelsRangeFilter, LevelsRangeFilter);
    public string SelectedLevelsRangeFilterDisplay =>
        GetSelectedTabFilter(AviSynthLevelsRangeFilter, VapourSynthLevelsRangeFilter, LevelsRangeFilterDisplay);

    // The plane pickers serve the FFmpeg and VapourSynth tabs (AviSynth Levels has no planes argument).
    public bool IsFFmpegOrVpyTabSelected => IsFFmpegTabSelected || IsVpyTabSelected;

    private void NotifyLevelsRangeFilterProperties()
    {
        NotifyProperties(
            nameof(LevelsRangeMin),
            nameof(LevelsRangeMax),
            nameof(LevelsRangeUChromaMin),
            nameof(LevelsRangeUChromaMax),
            nameof(LevelsRangeVChromaMin),
            nameof(LevelsRangeVChromaMax),
            nameof(IsLevelsRangeStretch),
            nameof(IsLevelsRangeCompress),
            nameof(LevelsRangeMinText),
            nameof(LevelsRangeMaxText),
            nameof(LevelsRangeUChromaMinText),
            nameof(LevelsRangeUChromaMaxText),
            nameof(LevelsRangeVChromaMinText),
            nameof(LevelsRangeVChromaMaxText),
            nameof(LevelsRangeTickLabels),
            nameof(LevelsRangeChromaTickLabels),
            nameof(IsLevelsRangeInsertEnabled),
            nameof(LevelsRangeFilter),
            nameof(LevelsRangeFilterDisplay),
            nameof(IsVapourSynthLevelsRangeInsertEnabled),
            nameof(VapourSynthLevelsRangeFilter),
            nameof(IsAviSynthLevelsRangeInsertEnabled),
            nameof(AviSynthLevelsRangeFilter),
            nameof(SelectedLevelsRangeFilter),
            nameof(SelectedLevelsRangeFilterDisplay),
            nameof(IsLevelsRangePlaneY),
            nameof(IsLevelsRangePlaneU),
            nameof(IsLevelsRangePlaneV),
            nameof(IsLevelsRangeLumaVisible),
            nameof(IsLevelsRangeUVisible),
            nameof(IsLevelsRangeVVisible));
    }

    private void NotifyLevelsRangePlaneProperties()
    {
        NotifyProperties(
            nameof(IsLevelsRangePlaneY),
            nameof(IsLevelsRangePlaneU),
            nameof(IsLevelsRangePlaneV),
            nameof(IsLevelsRangeLumaVisible),
            nameof(IsLevelsRangeUVisible),
            nameof(IsLevelsRangeVVisible));
    }

    private void NotifyLevelsRangePlanesAvailability()
    {
        int availableMask = 0;
        for (int index = 0; index <= 2; index++)
        {
            if (IsLevelsRangePlaneAvailable(index))
                availableMask |= LevelsRangePlaneBit(index);
        }

        // Drop selections the new source cannot carry and keep Y fallback when none remain.
        int sanitized = _levelsRangePlanes & availableMask;
        if (sanitized < 1) sanitized = LevelsRangePlanesDefault;
        if (sanitized != _levelsRangePlanes) _levelsRangePlanes = sanitized;

        NotifyProperties(
            nameof(IsLevelsRangePlaneUAvailable),
            nameof(IsLevelsRangePlaneVAvailable));
        NotifyLevelsRangeFilterProperties();
    }

    #endregion

    #region FFmpeg eq filter

    public static string EqTitle => FilterScribeModalLangProvider.Current["SrcScribe.EqTitle"];
    public static string EqBrightnessLabel => FilterScribeModalLangProvider.Current.Brightness;
    public static string EqContrastLabel => FilterScribeModalLangProvider.Current.Contrast;
    public static string EqContrastExtremePositiveLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqContrastExtremePositiveLabel"];
    public static string EqContrastExtremeNegativeLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqContrastExtremeNegativeLabel"];
    public static string EqSaturationLabel => FilterScribeModalLangProvider.Current.Saturation;
    public static string EqGammaLabel => FilterScribeModalLangProvider.Current.GammaMapping;
    public static string EqGammaWeightLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqGammaWeightLabel"];
    public static string EqBlackenLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqBlackenLabel"];
    public static string EqRgbLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqRgbLabel"];
    public static string EqHint => FilterScribeModalLangProvider.Current["SrcScribe.EqHint"];

    private static readonly List<int> EqBrightnessTickValues =
        GenerateTickValues(EqBrightnessTickMinimum, EqBrightnessTickMaximum, 5);
    private static readonly List<int> EqSaturationTickValues =
        GenerateTickValues(EqSaturationTickMinimum, EqSaturationTickMaximum, 5);
    private static readonly List<int> EqGammaWeightTickValues =
        GenerateTickValues(EqGammaWeightTickMinimum, EqGammaWeightTickMaximum, 5);

    public static List<int> EqBrightnessTickValuesList => EqBrightnessTickValues;
    public static List<int> EqSaturationTickValuesList => EqSaturationTickValues;
    public static List<int> EqGammaWeightTickValuesList => EqGammaWeightTickValues;

    public static List<string> EqBrightnessTickLabels =>
        GenerateScaledTickLabels(EqBrightnessTickValues, EqBrightnessScale);
    public static List<string> EqSaturationTickLabels =>
        GenerateScaledTickLabels(EqSaturationTickValues, EqSaturationScale);
    public static List<string> EqGammaWeightTickLabels =>
        [.. EqGammaWeightTickValues.Select(value => $"{value * 10}%")];

    // Gamma tick range follows the blacken checkbox, shared by the unified gamma and each RGB channel.
    public List<int> EqGammaTickValuesList => GenerateTickValues(EqGammaMinimum, EqGammaMaximum, 5);
    public List<string> EqGammaTickLabels => GenerateScaledTickLabels(EqGammaTickValuesList, EqGammaScale);
    public List<int> EqGammaRTickValuesList => GenerateTickValues(EqGammaRMinimum, EqGammaRMaximum, 5);
    public List<string> EqGammaRTickLabels => GenerateScaledTickLabels(EqGammaRTickValuesList, EqGammaScale);
    public List<int> EqGammaGTickValuesList => GenerateTickValues(EqGammaGMinimum, EqGammaGMaximum, 5);
    public List<string> EqGammaGTickLabels => GenerateScaledTickLabels(EqGammaGTickValuesList, EqGammaScale);
    public List<int> EqGammaBTickValuesList => GenerateTickValues(EqGammaBMinimum, EqGammaBMaximum, 5);
    public List<string> EqGammaBTickLabels => GenerateScaledTickLabels(EqGammaBTickValuesList, EqGammaScale);

    public int EqBrightnessTick
    {
        get => _eqBrightnessTick;
        set
        {
            int clamped = Math.Clamp(value, EqBrightnessTickMinimum, EqBrightnessTickMaximum);
            if (!SetProperty(ref _eqBrightnessTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public static int EqBrightnessMinimum => EqBrightnessTickMinimum;
    public static int EqBrightnessMaximum => EqBrightnessTickMaximum;
    public string EqBrightnessText =>
        FormatTrimmedDecimal(EqBrightnessTick * EqBrightnessScale);

    // The two extreme checkboxes are mutually exclusive; clicking the active one returns to normal.
    public bool EqContrastExtremePositive
    {
        get => _eqContrastExtremePositive;
        set
        {
            if (!SetProperty(ref _eqContrastExtremePositive, value)) return;
            if (value) SetProperty(ref _eqContrastExtremeNegative, false);
            _eqContrastTick = Math.Clamp(_eqContrastTick, EqContrastMinimum, EqContrastMaximum);
            NotifyEqProperties();
        }
    }

    public bool EqContrastExtremeNegative
    {
        get => _eqContrastExtremeNegative;
        set
        {
            if (!SetProperty(ref _eqContrastExtremeNegative, value)) return;
            if (value) SetProperty(ref _eqContrastExtremePositive, false);
            _eqContrastTick = Math.Clamp(_eqContrastTick, EqContrastMinimum, EqContrastMaximum);
            NotifyEqProperties();
        }
    }

    public int EqContrastTick
    {
        get => _eqContrastTick;
        set
        {
            int clamped = Math.Clamp(value, EqContrastMinimum, EqContrastMaximum);
            if (!SetProperty(ref _eqContrastTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public int EqContrastMinimum => _eqContrastExtremePositive ? EqContrastExtremePositiveTickMinimum
        : _eqContrastExtremeNegative ? EqContrastExtremeNegativeTickMinimum
        : EqContrastNormalTickMinimum;
    public int EqContrastMaximum => _eqContrastExtremePositive ? EqContrastExtremePositiveTickMaximum
        : _eqContrastExtremeNegative ? EqContrastExtremeNegativeTickMaximum
        : EqContrastNormalTickMaximum;
    public int EqContrastStep => _eqContrastExtremePositive || _eqContrastExtremeNegative ? EqContrastExtremeStep : EqContrastNormalStep;
    public List<int> EqContrastTickValuesList => GenerateTickValues(EqContrastMinimum, EqContrastMaximum, 5);
    public List<string> EqContrastTickLabels => GenerateScaledTickLabels(EqContrastTickValuesList, EqContrastScale);
    public string EqContrastText => FormatTrimmedDecimal(EqContrastTick * EqContrastScale);
    private double EqContrastScale => _eqContrastExtremePositive || _eqContrastExtremeNegative ? 1.0 : 0.1;

    public int EqSaturationTick
    {
        get => _eqSaturationTick;
        set
        {
            int clamped = Math.Clamp(value, EqSaturationTickMinimum, EqSaturationTickMaximum);
            if (!SetProperty(ref _eqSaturationTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public static int EqSaturationMinimum => EqSaturationTickMinimum;
    public static int EqSaturationMaximum => EqSaturationTickMaximum;
    public string EqSaturationText => FormatTrimmedDecimal(EqSaturationTick * EqSaturationScale);

    public bool EqGammaUseRgb
    {
        get => _eqGammaUseRgb;
        set
        {
            if (!SetProperty(ref _eqGammaUseRgb, value)) return;
            NotifyProperties(
                nameof(IsEqUnifiedGammaVisible),
                nameof(IsEqRgbGammaVisible),
                nameof(EqFilter),
                nameof(EqFilterDisplay));
        }
    }

    public bool IsEqUnifiedGammaVisible => !_eqGammaUseRgb;
    public bool IsEqRgbGammaVisible => _eqGammaUseRgb;

    public bool EqGammaBlacken
    {
        get => _eqGammaBlacken;
        set
        {
            if (_eqGammaBlacken == value) return;
            _eqGammaBlacken = value;
            _eqGammaTick = value ? EqGammaBlackenTickDefault : EqGammaWhitenTickDefault;
            NotifyEqProperties();
        }
    }

    public int EqGammaTick
    {
        get => _eqGammaTick;
        set
        {
            int clamped = Math.Clamp(value, EqGammaMinimum, EqGammaMaximum);
            if (!SetProperty(ref _eqGammaTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public int EqGammaMinimum => _eqGammaBlacken ? EqGammaBlackenTickMinimum : EqGammaWhitenTickMinimum;
    public int EqGammaMaximum => _eqGammaBlacken ? EqGammaBlackenTickMaximum : EqGammaWhitenTickMaximum;
    public string EqGammaText => FormatTrimmedDecimal(EqGammaTick * EqGammaScale);

    public bool EqGammaRBlacken
    {
        get => _eqGammaRBlacken;
        set
        {
            if (_eqGammaRBlacken == value) return;
            _eqGammaRBlacken = value;
            _eqGammaRTick = value ? EqGammaBlackenTickDefault : EqGammaWhitenTickDefault;
            NotifyEqProperties();
        }
    }

    public int EqGammaRTick
    {
        get => _eqGammaRTick;
        set
        {
            int clamped = Math.Clamp(value, EqGammaRMinimum, EqGammaRMaximum);
            if (!SetProperty(ref _eqGammaRTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public int EqGammaRMinimum => _eqGammaRBlacken ? EqGammaBlackenTickMinimum : EqGammaWhitenTickMinimum;
    public int EqGammaRMaximum => _eqGammaRBlacken ? EqGammaBlackenTickMaximum : EqGammaWhitenTickMaximum;
    public string EqGammaRText => FormatTrimmedDecimal(EqGammaRTick * EqGammaScale);

    public bool EqGammaGBlacken
    {
        get => _eqGammaGBlacken;
        set
        {
            if (_eqGammaGBlacken == value) return;
            _eqGammaGBlacken = value;
            _eqGammaGTick = value ? EqGammaBlackenTickDefault : EqGammaWhitenTickDefault;
            NotifyEqProperties();
        }
    }

    public int EqGammaGTick
    {
        get => _eqGammaGTick;
        set
        {
            int clamped = Math.Clamp(value, EqGammaGMinimum, EqGammaGMaximum);
            if (!SetProperty(ref _eqGammaGTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public int EqGammaGMinimum => _eqGammaGBlacken ? EqGammaBlackenTickMinimum : EqGammaWhitenTickMinimum;
    public int EqGammaGMaximum => _eqGammaGBlacken ? EqGammaBlackenTickMaximum : EqGammaWhitenTickMaximum;
    public string EqGammaGText => FormatTrimmedDecimal(EqGammaGTick * EqGammaScale);

    public bool EqGammaBBlacken
    {
        get => _eqGammaBBlacken;
        set
        {
            if (_eqGammaBBlacken == value) return;
            _eqGammaBBlacken = value;
            _eqGammaBTick = value ? EqGammaBlackenTickDefault : EqGammaWhitenTickDefault;
            NotifyEqProperties();
        }
    }

    public int EqGammaBTick
    {
        get => _eqGammaBTick;
        set
        {
            int clamped = Math.Clamp(value, EqGammaBMinimum, EqGammaBMaximum);
            if (!SetProperty(ref _eqGammaBTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public int EqGammaBMinimum => _eqGammaBBlacken ? EqGammaBlackenTickMinimum : EqGammaWhitenTickMinimum;
    public int EqGammaBMaximum => _eqGammaBBlacken ? EqGammaBlackenTickMaximum : EqGammaWhitenTickMaximum;
    public string EqGammaBText => FormatTrimmedDecimal(EqGammaBTick * EqGammaScale);

    public int EqGammaWeightTick
    {
        get => _eqGammaWeightTick;
        set
        {
            int clamped = Math.Clamp(value, EqGammaWeightTickMinimum, EqGammaWeightTickMaximum);
            if (!SetProperty(ref _eqGammaWeightTick, clamped)) return;
            NotifyEqProperties();
        }
    }

    public static int EqGammaWeightMinimum => EqGammaWeightTickMinimum;
    public static int EqGammaWeightMaximum => EqGammaWeightTickMaximum;
    public string EqGammaWeightText => $"{EqGammaWeightTick * 10}%";
    private string EqGammaWeightValue => FormatTrimmedDecimal(EqGammaWeightTick * EqGammaWeightScale);

    private string EqFilterChain
    {
        get
        {
            List<string> parts = [];
            // Zero ticks mean "no change" and are left unwritten; gamma can't reach zero, so it is always emitted.
            if (_eqBrightnessTick != 0) parts.Add($"brightness={EqBrightnessText}");
            if (_eqContrastTick != 0) parts.Add($"contrast={EqContrastText}");
            if (_eqSaturationTick != 0) parts.Add($"saturation={EqSaturationText}");
            if (_eqGammaUseRgb)
            {
                parts.Add($"gamma_r={EqGammaRText}");
                parts.Add($"gamma_g={EqGammaGText}");
                parts.Add($"gamma_b={EqGammaBText}");
            }
            else
            {
                parts.Add($"gamma={EqGammaText}");
            }
            if (_eqGammaWeightTick != 0) parts.Add($"gamma_weight={EqGammaWeightValue}");
            return parts.Count == 0 ? "eq" : "eq=" + string.Join(":", parts);
        }
    }

    public string EqFilter => $"-filter:v \"{EqFilterChain}\"";
    public string EqFilterDisplay => EqFilterChain;

    private void NotifyEqProperties()
    {
        NotifyProperties(
            nameof(EqBrightnessTick),
            nameof(EqBrightnessText),
            nameof(EqBrightnessTickLabels),
            nameof(EqContrastExtremePositive),
            nameof(EqContrastExtremeNegative),
            nameof(EqContrastTick),
            nameof(EqContrastMinimum),
            nameof(EqContrastMaximum),
            nameof(EqContrastStep),
            nameof(EqContrastText),
            nameof(EqContrastTickValuesList),
            nameof(EqContrastTickLabels),
            nameof(EqSaturationTick),
            nameof(EqSaturationText),
            nameof(EqSaturationTickLabels),
            nameof(EqGammaBlacken),
            nameof(EqGammaTick),
            nameof(EqGammaMinimum),
            nameof(EqGammaMaximum),
            nameof(EqGammaText),
            nameof(EqGammaTickValuesList),
            nameof(EqGammaTickLabels),
            nameof(EqGammaRBlacken),
            nameof(EqGammaRTick),
            nameof(EqGammaRMinimum),
            nameof(EqGammaRMaximum),
            nameof(EqGammaRText),
            nameof(EqGammaRTickValuesList),
            nameof(EqGammaRTickLabels),
            nameof(EqGammaGBlacken),
            nameof(EqGammaGTick),
            nameof(EqGammaGMinimum),
            nameof(EqGammaGMaximum),
            nameof(EqGammaGText),
            nameof(EqGammaGTickValuesList),
            nameof(EqGammaGTickLabels),
            nameof(EqGammaBBlacken),
            nameof(EqGammaBTick),
            nameof(EqGammaBMinimum),
            nameof(EqGammaBMaximum),
            nameof(EqGammaBText),
            nameof(EqGammaBTickValuesList),
            nameof(EqGammaBTickLabels),
            nameof(EqGammaWeightTick),
            nameof(EqGammaWeightText),
            nameof(EqGammaWeightTickLabels),
            nameof(EqFilter),
            nameof(EqFilterDisplay));
    }

    #endregion

    #region FFmpeg colorbalance filter

    public static string ColorBalanceTitle => FilterScribeModalLangProvider.Current["SrcScribe.ColorBalanceTitle"];
    public static string ColorBalanceHint => FilterScribeModalLangProvider.Current["SrcScribe.ColorBalanceHint"];
    public static string ColorBalanceAdvancedLabel => Lang.Advanced;
    public static string ColorBalanceRLabel => FilterScribeModalLangProvider.Current["SrcScribe.ColorBalanceCyanRedLabel"];
    public static string ColorBalanceGLabel => FilterScribeModalLangProvider.Current["SrcScribe.ColorBalanceMagentaGreenLabel"];
    public static string ColorBalanceBLabel => FilterScribeModalLangProvider.Current["SrcScribe.ColorBalanceYellowBlueLabel"];
    public static string ColorBalanceRmLabel => $"{Lang.Midtones} R";
    public static string ColorBalanceGmLabel => $"{Lang.Midtones} G";
    public static string ColorBalanceBmLabel => $"{Lang.Midtones} B";
    public static string ColorBalanceRsLabel => $"{Lang.Shadows} R";
    public static string ColorBalanceGsLabel => $"{Lang.Shadows} G";
    public static string ColorBalanceBsLabel => $"{Lang.Shadows} B";
    public static string ColorBalanceRhLabel => $"{Lang.Highlights} R";
    public static string ColorBalanceGhLabel => $"{Lang.Highlights} G";
    public static string ColorBalanceBhLabel => $"{Lang.Highlights} B";

    private static readonly List<int> ColorBalanceTickValuesList =
        GenerateTickValues(ColorBalanceTickMinimum, ColorBalanceTickMaximum, 5);
    private static readonly List<string> ColorBalanceTickLabelsList =
        GenerateScaledTickLabels(ColorBalanceTickValuesList, ColorBalanceScale);

    public static int ColorBalanceMinimum => ColorBalanceTickMinimum;
    public static int ColorBalanceMaximum => ColorBalanceTickMaximum;
    public static List<int> ColorBalanceTickValues => ColorBalanceTickValuesList;
    public static List<string> ColorBalanceTickLabels => ColorBalanceTickLabelsList;

    /// <summary>
    /// Format tick values into -1.0 to 1.0 range
    /// </summary>
    /// <param name="tick">Signed tick value; one tick is 0.01</param>
    /// <returns>Formatted tick values with trailing zeros trimmed</returns>
    private static string FormatColorBalanceValue(int tick) =>
        FormatTrimmedDecimal(tick * ColorBalanceScale);

    /// <summary>
    /// Customize the tick value to a min-max range, maybe should become a generic helper in future.
    /// </summary>
    /// <param name="field">Where to set the clamped value</param>
    /// <param name="value">Value to clamp for</param>
    /// <returns>Clamped value set to field provieded</returns>
    private static bool SetColorBalanceTick(ref int field, int value)
    {
        int clamped = Math.Clamp(value, ColorBalanceTickMinimum, ColorBalanceTickMaximum);
        if (field == clamped) return false;
        field = clamped;
        return true;
    }

    public bool ColorBalanceAdvanced
    {
        get => _colorBalanceAdvanced;
        set
        {
            if (!SetProperty(ref _colorBalanceAdvanced, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public bool IsColorBalanceBasicVisible => !_colorBalanceAdvanced;
    public bool IsColorBalanceAdvancedVisible => _colorBalanceAdvanced;

    public int ColorBalanceRTick
    {
        get => _colorBalanceRTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceRTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceRText => FormatColorBalanceValue(_colorBalanceRTick);

    public int ColorBalanceGTick
    {
        get => _colorBalanceGTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceGTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceGText => FormatColorBalanceValue(_colorBalanceGTick);

    public int ColorBalanceBTick
    {
        get => _colorBalanceBTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceBTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceBText => FormatColorBalanceValue(_colorBalanceBTick);

    public int ColorBalanceRmTick
    {
        get => _colorBalanceRmTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceRmTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceRmText => FormatColorBalanceValue(_colorBalanceRmTick);

    public int ColorBalanceGmTick
    {
        get => _colorBalanceGmTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceGmTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceGmText => FormatColorBalanceValue(_colorBalanceGmTick);

    public int ColorBalanceBmTick
    {
        get => _colorBalanceBmTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceBmTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceBmText => FormatColorBalanceValue(_colorBalanceBmTick);

    public int ColorBalanceRsTick
    {
        get => _colorBalanceRsTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceRsTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceRsText => FormatColorBalanceValue(_colorBalanceRsTick);

    public int ColorBalanceGsTick
    {
        get => _colorBalanceGsTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceGsTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceGsText => FormatColorBalanceValue(_colorBalanceGsTick);

    public int ColorBalanceBsTick
    {
        get => _colorBalanceBsTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceBsTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceBsText => FormatColorBalanceValue(_colorBalanceBsTick);

    public int ColorBalanceRhTick
    {
        get => _colorBalanceRhTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceRhTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceRhText => FormatColorBalanceValue(_colorBalanceRhTick);

    public int ColorBalanceGhTick
    {
        get => _colorBalanceGhTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceGhTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceGhText => FormatColorBalanceValue(_colorBalanceGhTick);

    public int ColorBalanceBhTick
    {
        get => _colorBalanceBhTick;
        set
        {
            if (!SetColorBalanceTick(ref _colorBalanceBhTick, value)) return;
            NotifyColorBalanceFilterProperties();
        }
    }

    public string ColorBalanceBhText => FormatColorBalanceValue(_colorBalanceBhTick);

    // Zero is neutral: parameters at 0 are omitted so the filter keeps its defaults.
    private static void AddColorBalancePart(List<string> parts, string name, int tick, Func<int, string> format)
    {
        if (tick != 0)
            parts.Add($"{name}={format(tick)}");
    }

    // Every slider of the panel controlled by the Advanced checkbox sits at 0: no parts are
    // emitted, so the filter is N/A instead of a bare no-op "colorbalance".
    private string? ColorBalanceFilterChain
    {
        get
        {
            List<string> parts = [];
            if (_colorBalanceAdvanced)
            {
                AddColorBalancePart(parts, "rs", _colorBalanceRsTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gs", _colorBalanceGsTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bs", _colorBalanceBsTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "rm", _colorBalanceRmTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gm", _colorBalanceGmTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bm", _colorBalanceBmTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "rh", _colorBalanceRhTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gh", _colorBalanceGhTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bh", _colorBalanceBhTick, FormatColorBalanceValue);
            }
            else
            {
                AddColorBalancePart(parts, "rs", _colorBalanceRTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gs", _colorBalanceGTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bs", _colorBalanceBTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "rm", _colorBalanceRTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gm", _colorBalanceGTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bm", _colorBalanceBTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "rh", _colorBalanceRTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "gh", _colorBalanceGTick, FormatColorBalanceValue);
                AddColorBalancePart(parts, "bh", _colorBalanceBTick, FormatColorBalanceValue);
            }
            return parts.Count == 0 ? null : "colorbalance=" + string.Join(":", parts);
        }
    }

    public string ColorBalanceFilter =>
        ColorBalanceFilterChain is string chain
            ? $"-filter:v \"{chain}\""
            : LangProviderBase.NAText;
    public string ColorBalanceFilterDisplay => ColorBalanceFilterChain ?? LangProviderBase.NAText;

    private void NotifyColorBalanceFilterProperties()
    {
        NotifyProperties(
            nameof(ColorBalanceAdvanced),
            nameof(IsColorBalanceBasicVisible),
            nameof(IsColorBalanceAdvancedVisible),
            nameof(ColorBalanceRTick),
            nameof(ColorBalanceRText),
            nameof(ColorBalanceGTick),
            nameof(ColorBalanceGText),
            nameof(ColorBalanceBTick),
            nameof(ColorBalanceBText),
            nameof(ColorBalanceRmTick),
            nameof(ColorBalanceRmText),
            nameof(ColorBalanceGmTick),
            nameof(ColorBalanceGmText),
            nameof(ColorBalanceBmTick),
            nameof(ColorBalanceBmText),
            nameof(ColorBalanceRsTick),
            nameof(ColorBalanceRsText),
            nameof(ColorBalanceGsTick),
            nameof(ColorBalanceGsText),
            nameof(ColorBalanceBsTick),
            nameof(ColorBalanceBsText),
            nameof(ColorBalanceRhTick),
            nameof(ColorBalanceRhText),
            nameof(ColorBalanceGhTick),
            nameof(ColorBalanceGhText),
            nameof(ColorBalanceBhTick),
            nameof(ColorBalanceBhText),
            nameof(ColorBalanceFilter),
            nameof(ColorBalanceFilterDisplay));
    }

    #endregion

    #region Curves filter (FFmpeg curves, AviSynth GradationCurve, VapourSynth curve_vs)

    public static string CurvesTitle => FilterScribeModalLangProvider.Current["SrcScribe.CurvesTitle"];
    public static string CurvesHint => FilterScribeModalLangProvider.Current["SrcScribe.CurvesHint"];
    public static string CurvesAddLabel => Lang["Add"];
    public static string CurvesDeleteLabel => Lang.DeleteText;

    public CurveModel CurvesModel => _curvesModel;

    /// <summary>One slot per interior point; the fixed endpoints are graph-only,
    /// the tail rows stay empty placeholders.</summary>
    public CurvePointRow[] CurvesPointRows => _curvesRows;
    public string CurvesPointCountText => string.Format(
        FilterScribeModalLangProvider.Current["SrcScribe.CurvesPointsCount"],
        _curvesModel.Points.Count,
        _curvesModel.MaxPoints);
    public bool IsCurvesAddEnabled => !_curvesModel.IsFull;

    public CurvePoint? CurvesSelectedPoint
    {
        get => _curvesSelectedPoint;
        set
        {
            if (ReferenceEquals(_curvesSelectedPoint, value)) return;
            _curvesSelectedPoint = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurvesSelectedRow));
        }
    }

    /// <summary>ListBox selection proxy: maps the selected slot back to its curve point,
    /// so graph interaction and list clicks stay in sync.</summary>
    public CurvePointRow? CurvesSelectedRow
    {
        get => _curvesSelectedPoint is null
            ? null
            : _curvesRows.FirstOrDefault(row => ReferenceEquals(row.Point, _curvesSelectedPoint));
        set
        {
            CurvePoint? point = value?.Point;
            if (!ReferenceEquals(_curvesSelectedPoint, point))
                CurvesSelectedPoint = point;
        }
    }

    public string CurvesAddInputText
    {
        get => _curvesAddInputText;
        set
        {
            value ??= string.Empty;
            if (_curvesAddInputText == value) return;
            _curvesAddInputText = value;
            OnPropertyChanged();
        }
    }

    public string CurvesAddOutputText
    {
        get => _curvesAddOutputText;
        set
        {
            value ??= string.Empty;
            if (_curvesAddOutputText == value) return;
            _curvesAddOutputText = value;
            OnPropertyChanged();
        }
    }

    public string CurvesNotice => FormatCurvesNotice(_curvesNotice);

    private string? CurvesFilterChain =>
        _curvesModel.IsIdentity
            ? null
            : $"curves=master='{FfmpegCurve.FormatPoints(_curvesModel.Snapshot())}'";

    public string CurvesFilter =>
        CurvesFilterChain is string chain
            ? $"-filter:v \"{chain}\""
            : LangProviderBase.NAText;
    public string CurvesFilterDisplay => CurvesFilterChain ?? LangProviderBase.NAText;

    // GradationCurve plugin: lumaPoints flattens the control points into alternating input/output
    // levels ("0,0,107,127,255,255"); chroma planes are not exposed, so the curve applies to luma
    // only, matching the ffmpeg master= channel. The bundled ApplyGradationCurves.avsi wraps the
    // plugin function, so its Import line accompanies the plugin load, like the vsTAAmbk_lite
    // script import on the VapourSynth side.
    private string? AviSynthCurvesFilterCall =>
        _curvesModel.IsIdentity
            ? null
            : "ApplyGradationCurves(lumaPoints=\"" + string.Join(",",
                _curvesModel.Snapshot().SelectMany(point => new[]
                {
                    point.Input.ToString(CultureInfo.InvariantCulture),
                    point.Output.ToString(CultureInfo.InvariantCulture)
                })) + "\")";

    private const string AviSynthCurvesScriptName = "ApplyGradationCurves.avsi";

    private string AviSynthCurvesFilterLoadLine
    {
        get
        {
            bool is64Bit = Environment.Is64BitProcess;
            string pluginsDir = BundledToolPathResolver.ResolveFolder(
                is64Bit ? "x64-AVS-VS-plugins" : "x86-AVS-VS-plugins");
            return $"LoadPlugin(\"{Path.Combine(pluginsDir, is64Bit ? "GradationCurve_x64.dll" : "GradationCurve_x86.dll")}\")";
        }
    }

    public string AviSynthCurvesFilter
    {
        get
        {
            if (AviSynthCurvesFilterCall is not string call)
                return LangProviderBase.NAText;
            string scriptsDir = BundledToolPathResolver.ResolveFolder("AVS-VS-scripts");
            string importLine = $"Import(\"{Path.Combine(scriptsDir, AviSynthCurvesScriptName)}\")";
            return $"{AviSynthCurvesFilterLoadLine}\r\n{importLine}\r\n{call}";
        }
    }

    public string AviSynthCurvesFilterDisplay
    {
        get
        {
            if (AviSynthCurvesFilterCall is not string call)
                return LangProviderBase.NAText;
            string body = $"{AviSynthCurvesFilterLoadLine}\r\n{call}";
            return $"{ScriptImportDisplayPrefix}{AviSynthCurvesScriptName}\r\n{BuildPluginLoadDisplay(body)}";
        }
    }

    // curve_vs.dll Curve(): y carries the same comma-separated alternating input/output
    // flattening as the AviSynth lumaPoints string, with the levels normalized to the
    // plugin's 0..1 key point range using the shared FFmpeg rounding, so the Y curve
    // matches the ffmpeg master= channel ("y=[0,0,0.419608,0.49804,1,1]"); only the Y
    // plane is exposed.
    private string? VapourSynthCurvesFilterCall =>
        _curvesModel.IsIdentity
            ? null
            : "src = core.curve.Curve(src, y=[" + string.Join(",",
                _curvesModel.Snapshot().SelectMany(point => new[]
                {
                    FfmpegCurve.ToUnit(point.Input).ToString("0.######", CultureInfo.InvariantCulture),
                    FfmpegCurve.ToUnit(point.Output).ToString("0.######", CultureInfo.InvariantCulture)
                })) + "])";

    public string VapourSynthCurvesFilter
    {
        get
        {
            if (VapourSynthCurvesFilterCall is not string call)
                return LangProviderBase.NAText;
            string curvePath = Path.Combine(CurvePluginDirectory, "curve_vs.dll");
            return $"core.std.LoadPlugin(path=r\"{curvePath}\")\r\n{call}";
        }
    }

    public string VapourSynthCurvesFilterDisplay
    {
        get
        {
            if (VapourSynthCurvesFilterCall is not string call)
                return LangProviderBase.NAText;
            return BuildPluginLoadDisplay(VapourSynthCurvesFilter);
        }
    }

    // curve_vs.dll is an x64-only plugin in the bundled folder.
    private static string CurvePluginDirectory =>
        BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");

    public string SelectedCurvesFilterDisplay =>
        GetSelectedTabFilter(AviSynthCurvesFilterDisplay, VapourSynthCurvesFilterDisplay, CurvesFilterDisplay);
    public string SelectedCurvesFilter =>
        GetSelectedTabFilter(AviSynthCurvesFilter, VapourSynthCurvesFilter, CurvesFilter);

    public void AddCurvePoint()
    {
        if (!TryParseCurveLevel(_curvesAddInputText, out int input)
            || !TryParseCurveLevel(_curvesAddOutputText, out int output))
        {
            SetCurvesNotice(new CurveNotice(CurveNoticeKind.InvalidNumber));
            return;
        }

        CurveAddResult result = _curvesModel.TryAdd(input, output, out CurvePoint? added);
        if (added is null)
        {
            SetCurvesNotice(result switch
            {
                CurveAddResult.Full => new CurveNotice(CurveNoticeKind.Full),
                CurveAddResult.DuplicateInput => new CurveNotice(CurveNoticeKind.DuplicateInput, input),
                CurveAddResult.EndpointLocked => new CurveNotice(CurveNoticeKind.EndpointLocked),
                _ => new CurveNotice(CurveNoticeKind.OutOfRange),
            });
            return;
        }

        CurvesSelectedPoint = added;
        _curvesAddInputText = string.Empty;
        _curvesAddOutputText = string.Empty;
        OnPropertyChanged(nameof(CurvesAddInputText));
        OnPropertyChanged(nameof(CurvesAddOutputText));
        SetCurvesNotice(default);
    }

    public void DeleteCurvePoint(CurvePoint? point)
    {
        if (point is null) return;
        if (!_curvesModel.Remove(point))
        {
            SetCurvesNotice(new CurveNotice(CurveNoticeKind.EndpointLocked));
            return;
        }
        if (ReferenceEquals(_curvesSelectedPoint, point))
            CurvesSelectedPoint = null;
        SetCurvesNotice(default);
    }

    public void ResetCurve()
    {
        _curvesModel.Reset();
        _curvesAddInputText = string.Empty;
        _curvesAddOutputText = string.Empty;
        OnPropertyChanged(nameof(CurvesAddInputText));
        OnPropertyChanged(nameof(CurvesAddOutputText));
        if (_curvesSelectedPoint is not null && !_curvesModel.Contains(_curvesSelectedPoint))
            CurvesSelectedPoint = null;
        SetCurvesNotice(default);
    }

    public void SetCurvePointInput(CurvePoint point, string? text)
    {
        if (!TryParseCurveLevel(text, out int input))
        {
            SetCurvesNotice(new CurveNotice(CurveNoticeKind.InvalidNumber));
            return;
        }

        CurveEditResult result = _curvesModel.TrySetInput(point, input, out int min, out int max);
        switch (result)
        {
            case CurveEditResult.Changed:
            case CurveEditResult.Unchanged:
                SetCurvesNotice(default);
                break;
            case CurveEditResult.InputOutOfRange:
                SetCurvesNotice(new CurveNotice(CurveNoticeKind.InputRange, input, min, max));
                break;
            case CurveEditResult.EndpointLocked:
                SetCurvesNotice(new CurveNotice(CurveNoticeKind.EndpointLocked));
                break;
            default:
                SetCurvesNotice(new CurveNotice(CurveNoticeKind.OutOfRange));
                break;
        }
    }

    public void SetCurvePointOutput(CurvePoint point, string? text)
    {
        if (!TryParseCurveLevel(text, out int output))
        {
            SetCurvesNotice(new CurveNotice(CurveNoticeKind.InvalidNumber));
            return;
        }

        CurveEditResult result = _curvesModel.TrySetOutput(point, output);
        switch (result)
        {
            case CurveEditResult.Changed:
            case CurveEditResult.Unchanged:
                SetCurvesNotice(default);
                break;
            case CurveEditResult.EndpointLocked:
                SetCurvesNotice(new CurveNotice(CurveNoticeKind.EndpointLocked));
                break;
            default:
                SetCurvesNotice(new CurveNotice(CurveNoticeKind.OutOfRange));
                break;
        }
    }

    public void ReportCurveNotice(CurveNotice notice) => SetCurvesNotice(notice);

    private void SetCurvesNotice(CurveNotice notice)
    {
        if (_curvesNotice == notice) return;
        _curvesNotice = notice;
        OnPropertyChanged(nameof(CurvesNotice));
    }

    private string FormatCurvesNotice(CurveNotice notice)
    {
        FilterScribeModalLangProvider lang = FilterScribeModalLangProvider.Current;
        return notice.Kind switch
        {
            CurveNoticeKind.Full => string.Format(lang["SrcScribe.CurvesNoticeFull"], _curvesModel.MaxPoints),
            CurveNoticeKind.DuplicateInput => string.Format(lang["SrcScribe.CurvesNoticeDuplicateInput"], notice.Value),
            CurveNoticeKind.OutOfRange => lang["SrcScribe.CurvesNoticeOutOfRange"],
            CurveNoticeKind.EndpointLocked => lang["SrcScribe.CurvesNoticeEndpointLocked"],
            CurveNoticeKind.InputRange => string.Format(lang["SrcScribe.CurvesNoticeInputRange"], notice.Min, notice.Max),
            CurveNoticeKind.InvalidNumber => lang["SrcScribe.CurvesNoticeInvalidNumber"],
            _ => string.Empty,
        };
    }

    private static bool TryParseCurveLevel(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value is >= 0 and <= FfmpegCurve.MaxLevel;
    }

    private void OnCurvesModelChanged()
    {
        SyncCurvesRows();
        if (_curvesSelectedPoint is not null && !_curvesModel.Contains(_curvesSelectedPoint))
            CurvesSelectedPoint = null;
        // Rows shift when points are added or removed; re-query so the highlight follows the point
        OnPropertyChanged(nameof(CurvesSelectedRow));
        NotifyCurvesProperties();
    }

    /// <summary>Re-wraps the fixed slots: interior points fill the rows from the top,
    /// the fixed endpoints stay graph-only and the tail stays empty.</summary>
    private void SyncCurvesRows()
    {
        int interior = _curvesModel.Points.Count - 2;
        for (int i = 0; i < _curvesRows.Length; i++)
            _curvesRows[i].SetPoint(i < interior ? _curvesModel.Points[i + 1] : null);
    }

    private void NotifyCurvesProperties()
    {
        NotifyProperties(
            nameof(CurvesPointCountText),
            nameof(IsCurvesAddEnabled),
            nameof(CurvesFilter),
            nameof(CurvesFilterDisplay),
            nameof(AviSynthCurvesFilter),
            nameof(AviSynthCurvesFilterDisplay),
            nameof(VapourSynthCurvesFilter),
            nameof(VapourSynthCurvesFilterDisplay),
            nameof(SelectedCurvesFilter),
            nameof(SelectedCurvesFilterDisplay));
    }

    #endregion

    #region Tweak filter (AviSynth built-in, VapourSynth tweak_vs.dll)

    public static string TweakTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.TweakTitle"];
    public static string TweakHueLabel => FilterScribeModalLangProvider.Current.Hue;
    public static string TweakSatLabel => FilterScribeModalLangProvider.Current.Saturation;
    public static string TweakBrightLabel => FilterScribeModalLangProvider.Current.Brightness;
    public static string TweakContLabel => FilterScribeModalLangProvider.Current.Contrast;
    public static string TweakDitherLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TweakDitherLabel"];
    public static string TweakDitherStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.TweakDitherStrengthLabel"];

    public static int TweakHueMinimum => TweakHueMinimumValue;
    public static int TweakHueMaximum => TweakHueMaximumValue;
    public static int TweakSatMinimum => TweakSatTickMinimum;
    public static int TweakSatMaximum => TweakSatTickMaximum;
    public static int TweakBrightMinimum => TweakBrightMinimumValue;
    public static int TweakBrightMaximum => TweakBrightMaximumValue;
    public static int TweakContMinimum => TweakContTickMinimum;
    public static int TweakContMaximum => TweakContTickMaximum;
    public static int TweakDitherStrengthMinimum => TweakDitherStrengthMinimumValue;
    public static int TweakDitherStrengthMaximum => TweakDitherStrengthMaximumValue;

    private static readonly List<int> TweakHueTickValuesList =
        GenerateTickValues(TweakHueMinimumValue, TweakHueMaximumValue, 5);
    private static readonly List<int> TweakSatTickValuesList =
        GenerateTickValues(TweakSatTickMinimum, TweakSatTickMaximum, 5);
    private static readonly List<int> TweakBrightTickValuesList =
        GenerateTickValues(TweakBrightMinimumValue, TweakBrightMaximumValue, 5);
    private static readonly List<int> TweakContTickValuesList =
        GenerateTickValues(TweakContTickMinimum, TweakContTickMaximum, 5);
    private static readonly List<int> TweakDitherStrengthTickValuesList =
        GenerateTickValues(TweakDitherStrengthMinimumValue, TweakDitherStrengthMaximumValue, 5);
    private static readonly List<string> TweakHueTickLabelsList =
        GenerateScaledTickLabels(TweakHueTickValuesList, 1.0);
    private static readonly List<string> TweakSatTickLabelsList =
        GenerateScaledTickLabels(TweakSatTickValuesList, TweakSatScale);
    private static readonly List<string> TweakBrightTickLabelsList =
        GenerateScaledTickLabels(TweakBrightTickValuesList, 1.0);
    private static readonly List<string> TweakContTickLabelsList =
        GenerateScaledTickLabels(TweakContTickValuesList, TweakContScale);
    private static readonly List<string> TweakDitherStrengthTickLabelsList =
        GenerateScaledTickLabels(TweakDitherStrengthTickValuesList, 1.0);

    public static List<int> TweakHueTickValues => TweakHueTickValuesList;
    public static List<int> TweakSatTickValues => TweakSatTickValuesList;
    public static List<int> TweakBrightTickValues => TweakBrightTickValuesList;
    public static List<int> TweakContTickValues => TweakContTickValuesList;
    public static List<int> TweakDitherStrengthTickValues => TweakDitherStrengthTickValuesList;
    public static List<string> TweakHueTickLabels => TweakHueTickLabelsList;
    public static List<string> TweakSatTickLabels => TweakSatTickLabelsList;
    public static List<string> TweakBrightTickLabels => TweakBrightTickLabelsList;
    public static List<string> TweakContTickLabels => TweakContTickLabelsList;
    public static List<string> TweakDitherStrengthTickLabels => TweakDitherStrengthTickLabelsList;

    public int TweakHue
    {
        get => _tweakHue;
        set
        {
            int clamped = Math.Clamp(value, TweakHueMinimumValue, TweakHueMaximumValue);
            if (!SetProperty(ref _tweakHue, clamped)) return;
            ClearTweakDitherIfUnused();
            NotifyTweakFilterProperties();
        }
    }

    public string TweakHueText => FormatTrimmedDecimal(_tweakHue);

    public int TweakSat
    {
        get => _tweakSat;
        set
        {
            int clamped = Math.Clamp(value, TweakSatTickMinimum, TweakSatTickMaximum);
            if (!SetProperty(ref _tweakSat, clamped)) return;
            ClearTweakDitherIfUnused();
            NotifyTweakFilterProperties();
        }
    }

    public string TweakSatText => FormatTrimmedDecimal(_tweakSat * TweakSatScale);

    public int TweakBright
    {
        get => _tweakBright;
        set
        {
            int clamped = Math.Clamp(value, TweakBrightMinimumValue, TweakBrightMaximumValue);
            if (!SetProperty(ref _tweakBright, clamped)) return;
            ClearTweakDitherIfUnused();
            NotifyTweakFilterProperties();
        }
    }

    public string TweakBrightText => FormatTrimmedDecimal(_tweakBright);

    public int TweakCont
    {
        get => _tweakCont;
        set
        {
            int clamped = Math.Clamp(value, TweakContTickMinimum, TweakContTickMaximum);
            if (!SetProperty(ref _tweakCont, clamped)) return;
            ClearTweakDitherIfUnused();
            NotifyTweakFilterProperties();
        }
    }

    public string TweakContText => FormatTrimmedDecimal(_tweakCont * TweakContScale);

    public bool TweakDither
    {
        get => _tweakDither;
        set
        {
            if (!SetProperty(ref _tweakDither, value)) return;
            NotifyTweakFilterProperties();
        }
    }

    /// <summary>Only meaningful while TweakDither is on; the slider is disabled otherwise.</summary>
    public int TweakDitherStrength
    {
        get => _tweakDitherStrength;
        set
        {
            int clamped = Math.Clamp(value, TweakDitherStrengthMinimumValue, TweakDitherStrengthMaximumValue);
            if (!SetProperty(ref _tweakDitherStrength, clamped)) return;
            NotifyTweakFilterProperties();
        }
    }

    public string TweakDitherStrengthText => FormatTrimmedDecimal(_tweakDitherStrength);

    /// <summary>True while at least one of hue/sat/bright/cont differs from its filter default.</summary>
    private bool TweakSlidersModified =>
        _tweakHue != TweakHueDefault
        || _tweakSat != TweakSatTickDefault
        || _tweakBright != TweakBrightDefault
        || _tweakCont != TweakContTickDefault;

    /// <summary>
    /// Dither is only toggleable while a slider has been moved off its default;
    /// a bare Tweak(dither=true) line is never emitted.
    /// </summary>
    public bool TweakDitherEnabled => TweakSlidersModified;

    /// <summary>
    /// Set by the view while a mouse button is held (window-level PreviewMouseDown/Up).
    /// Dragging a Tweak slider across a default passes through transient all-default
    /// states; the dither clear is suppressed mid-gesture and re-evaluated on release.
    /// </summary>
    public bool TweakMouseButtonDown { get; set; }

    /// <summary>Clears dither when all sliders are back at their defaults (suppressed mid-gesture).</summary>
    private void ClearTweakDitherIfUnused()
    {
        if (TweakMouseButtonDown) return;
        EvaluateTweakDitherClear();
    }

    /// <summary>Clears the dither checkbox when no slider differs from its default; called on mouse release.</summary>
    public void EvaluateTweakDitherClear()
    {
        if (!_tweakDither || TweakSlidersModified) return;
        _tweakDither = false;
        NotifyTweakFilterProperties();
    }

    /// <summary>
    /// AviSynth built-in Tweak() call. Parameters at their filter defaults are omitted;
    /// sse=true is emitted only for YUY2 sources, where Tweak can re-enable its SSE path;
    /// dither_strength is only emitted together with dither=true, and dither=true itself
    /// only alongside a non-default slider parameter (never Tweak(dither=true) alone).
    /// </summary>
    private string AviSynthTweakFilterChain
    {
        get
        {
            List<string> parts = [];
            if (_tweakHue != TweakHueDefault)
                parts.Add($"hue={FormatTrimmedDecimal(_tweakHue)}");
            if (_tweakSat != TweakSatTickDefault)
                parts.Add($"sat={FormatTrimmedDecimal(_tweakSat * TweakSatScale)}");
            if (_tweakBright != TweakBrightDefault)
                parts.Add($"bright={FormatTrimmedDecimal(_tweakBright)}");
            if (_tweakCont != TweakContTickDefault)
                parts.Add($"cont={FormatTrimmedDecimal(_tweakCont * TweakContScale)}");
            if (_sourceFormat.Has("yuy2"))
                parts.Add("sse=true");
            if (_tweakDither && TweakSlidersModified)
            {
                parts.Add("dither=true");
                if (_tweakDitherStrength != TweakDitherStrengthDefault)
                    parts.Add($"dither_strength={FormatTrimmedDecimal(_tweakDitherStrength)}");
            }
            return parts.Count == 0
                ? LangProviderBase.NAText
                : "Tweak(" + string.Join(", ", parts) + ")";
        }
    }

    public string AviSynthTweakFilter => AviSynthTweakFilterChain;

    /// <summary>
    /// VapourSynth tweak_vs.dll Tweak() call. The port keeps the AviSynth defaults
    /// (sat=1.0, hue=0.0, bright=0.0, cont=1.0, coring=true), so only parameters moved
    /// off their defaults are emitted; sse and dither are AviSynth-only.
    /// </summary>
    private string VapourSynthTweakFilterChain
    {
        get
        {
            List<string> parts = [];
            if (_tweakSat != TweakSatTickDefault)
                parts.Add($"sat={FormatTrimmedDecimal(_tweakSat * TweakSatScale)}");
            if (_tweakHue != TweakHueDefault)
                parts.Add($"hue={FormatTrimmedDecimal(_tweakHue)}");
            if (_tweakBright != TweakBrightDefault)
                parts.Add($"bright={FormatTrimmedDecimal(_tweakBright)}");
            if (_tweakCont != TweakContTickDefault)
                parts.Add($"cont={FormatTrimmedDecimal(_tweakCont * TweakContScale)}");
            return parts.Count == 0
                ? LangProviderBase.NAText
                : $"src = core.tweak.Tweak(src, {string.Join(", ", parts)})";
        }
    }

    public string VapourSynthTweakFilter
    {
        get
        {
            string tweakPath = Path.Combine(TweakPluginDirectory, "tweak_vs.dll");
            return $"core.std.LoadPlugin(path=r\"{tweakPath}\")\r\n{VapourSynthTweakFilterChain}";
        }
    }

    public string VapourSynthTweakFilterDisplay => BuildPluginLoadDisplay(VapourSynthTweakFilter);

    public string SelectedTweakFilterDisplay =>
        GetSelectedTabFilter(AviSynthTweakFilter, VapourSynthTweakFilterDisplay, LangProviderBase.NAText);
    public string SelectedTweakFilter =>
        GetSelectedTabFilter(AviSynthTweakFilter, VapourSynthTweakFilter, LangProviderBase.NAText);

    // tweak_vs.dll is an x64-only plugin in the bundled folder.
    private static string TweakPluginDirectory =>
        BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");

    private void NotifyTweakFilterProperties()
    {
        NotifyProperties(
            nameof(TweakHue),
            nameof(TweakHueText),
            nameof(TweakSat),
            nameof(TweakSatText),
            nameof(TweakBright),
            nameof(TweakBrightText),
            nameof(TweakCont),
            nameof(TweakContText),
            nameof(TweakDither),
            nameof(TweakDitherStrength),
            nameof(TweakDitherStrengthText),
            nameof(TweakDitherEnabled),
            nameof(AviSynthTweakFilter),
            nameof(VapourSynthTweakFilter),
            nameof(VapourSynthTweakFilterDisplay),
            nameof(SelectedTweakFilterDisplay),
            nameof(SelectedTweakFilter));
    }

    #endregion

    #region Levels gamma (AviSynth Levels / VapourSynth std.Levels, Tweak gamma counterpart)

    // The AviSynth Tweak filter has no gamma parameter and tweak_vs.dll intentionally leaves
    // gamma to the native Levels filters, so this section serves both script tabs: AviSynth
    // Levels() and VapourSynth std.Levels. It mirrors the ffmpeg eq gamma control, so the title
    // reuses the shared LangProviderBase GammaMapping term (the same wording as the eq section
    // title). The tick range follows the blacken checkbox, exactly like the eq gamma slider.
    public static string LevelsGammaTitle => FilterScribeModalLangProvider.Current.GammaMapping;
    public static string LevelsGammaLabel => FilterScribeModalLangProvider.Current.GammaMapping;
    public static string LevelsBlackenLabel => FilterScribeModalLangProvider.Current["SrcScribe.EqBlackenLabel"];
    // Plane checkbox label is shared with the CAS planes slider ("Planes" / "平面").
    public static string LevelsPlanesLabel => FilterScribeModalLangProvider.Current["SrcScribe.CasPlanesLabel"];

    public bool LevelsGammaBlacken
    {
        get => _levelsGammaBlacken;
        set
        {
            if (_levelsGammaBlacken == value) return;
            _levelsGammaBlacken = value;
            _levelsGammaTick = value ? LevelsGammaBlackenTickDefault : LevelsGammaWhitenTickDefault;
            NotifyLevelsGammaFilterProperties();
        }
    }

    public int LevelsGammaTick
    {
        get => _levelsGammaTick;
        set
        {
            int clamped = Math.Clamp(value, LevelsGammaMinimum, LevelsGammaMaximum);
            if (!SetProperty(ref _levelsGammaTick, clamped)) return;
            NotifyLevelsGammaFilterProperties();
        }
    }

    public int LevelsGammaMinimum => _levelsGammaBlacken ? LevelsGammaBlackenTickMinimum : LevelsGammaWhitenTickMinimum;
    public int LevelsGammaMaximum => _levelsGammaBlacken ? LevelsGammaBlackenTickMaximum : LevelsGammaWhitenTickMaximum;
    public string LevelsGammaText => FormatTrimmedDecimal(_levelsGammaTick * LevelsGammaScale);

    public List<int> LevelsGammaTickValuesList => GenerateTickValues(LevelsGammaMinimum, LevelsGammaMaximum, 5);
    public List<string> LevelsGammaTickLabels => GenerateScaledTickLabels(LevelsGammaTickValuesList, LevelsGammaScale);

    /// <summary>
    /// VapourSynth Levels plane checkboxes, one checkbox per plane index like the CAS group:
    /// availability follows the source plane count and at least one plane stays selected.
    /// </summary>
    public bool IsLevelsGammaPlane0
    {
        get => (_levelsGammaPlanes & LevelsGammaPlaneBit(0)) != 0;
        set => SetLevelsGammaPlane(0, value);
    }

    public bool IsLevelsGammaPlane1
    {
        get => (_levelsGammaPlanes & LevelsGammaPlaneBit(1)) != 0;
        set => SetLevelsGammaPlane(1, value);
    }

    public bool IsLevelsGammaPlane2
    {
        get => (_levelsGammaPlanes & LevelsGammaPlaneBit(2)) != 0;
        set => SetLevelsGammaPlane(2, value);
    }

    public bool IsLevelsGammaPlane3
    {
        get => (_levelsGammaPlanes & LevelsGammaPlaneBit(3)) != 0;
        set => SetLevelsGammaPlane(3, value);
    }

    public bool IsLevelsGammaPlane1Available => SourcePlaneCount >= 2;
    public bool IsLevelsGammaPlane2Available => SourcePlaneCount >= 3;
    public bool IsLevelsGammaPlane3Available => SourcePlaneCount >= 4;

    private static int LevelsGammaPlaneBit(int index) => 1 << index;

    private bool IsLevelsGammaPlaneAvailable(int index) => index switch
    {
        0 => true,
        1 => IsLevelsGammaPlane1Available,
        2 => IsLevelsGammaPlane2Available,
        3 => IsLevelsGammaPlane3Available,
        _ => false,
    };

    private void SetLevelsGammaPlane(int index, bool value)
    {
        if (!IsLevelsGammaPlaneAvailable(index))
        {
            NotifyLevelsGammaPlaneProperties();
            return;
        }

        int next = value ? _levelsGammaPlanes | LevelsGammaPlaneBit(index) : _levelsGammaPlanes & ~LevelsGammaPlaneBit(index);
        // Keep at least one plane selected so Levels never emits an empty planes list.
        if (next < 1)
        {
            NotifyLevelsGammaPlaneProperties();
            return;
        }

        if (!SetProperty(ref _levelsGammaPlanes, next)) return;
        NotifyLevelsGammaFilterProperties();
    }

    private List<int> GetSelectedLevelsGammaPlanes()
    {
        List<int> planes = [];
        for (int index = 0; index <= 3; index++)
        {
            if (IsLevelsGammaPlaneAvailable(index) && (_levelsGammaPlanes & LevelsGammaPlaneBit(index)) != 0)
                planes.Add(index);
        }

        // The source may not carry planes selected earlier; fall back to plane 0 like CAS.
        if (planes.Count == 0) planes.Add(0);
        return planes;
    }

    /// <summary>
    /// VapourSynth std.Levels gamma call. std is native, so no plugin load line is emitted;
    /// gamma is the only adjusted parameter and the planes list comes from the checkbox group,
    /// written the same way as the CAS and vs-zipcl Deband planes arguments.
    /// </summary>
    public string VapourSynthLevelsGammaFilter
    {
        get
        {
            string planes = string.Join(", ", GetSelectedLevelsGammaPlanes());
            return $"src = core.std.Levels(src, gamma={LevelsGammaText}, planes=[{planes}])";
        }
    }

    /// <summary>
    /// AviSynth Levels gamma call. Levels has no planes argument, so only the luma gamma is
    /// adjusted on YUV (all channels on RGB), matching the native filter's gamma handling.
    /// The range stays identity in the current bit depth so unrelated input/output bounds do
    /// not change pixels; coring and dither are intentionally not exposed. Levels takes
    /// positional arguments only: Levels(input_low, gamma, input_high, output_low, output_high).
    /// </summary>
    public string AviSynthLevelsGammaFilter
    {
        get
        {
            string codeMax = LevelsRangeCodeMax.ToString(CultureInfo.InvariantCulture);
            return $"Levels(0, {LevelsGammaText}, {codeMax}, 0, {codeMax})";
        }
    }

    public string SelectedLevelsGammaFilter =>
        GetSelectedTabFilter(AviSynthLevelsGammaFilter, VapourSynthLevelsGammaFilter, LangProviderBase.NAText);
    public string SelectedLevelsGammaFilterDisplay =>
        GetSelectedTabFilter(AviSynthLevelsGammaFilter, VapourSynthLevelsGammaFilter, LangProviderBase.NAText);

    private void NotifyLevelsGammaFilterProperties()
    {
        NotifyProperties(
            nameof(LevelsGammaBlacken),
            nameof(LevelsGammaTick),
            nameof(LevelsGammaMinimum),
            nameof(LevelsGammaMaximum),
            nameof(LevelsGammaText),
            nameof(LevelsGammaTickValuesList),
            nameof(LevelsGammaTickLabels),
            nameof(VapourSynthLevelsGammaFilter),
            nameof(AviSynthLevelsGammaFilter),
            nameof(SelectedLevelsGammaFilter),
            nameof(SelectedLevelsGammaFilterDisplay));
        NotifyLevelsGammaPlaneProperties();
    }

    private void NotifyLevelsGammaPlaneProperties()
    {
        NotifyProperties(
            nameof(IsLevelsGammaPlane0),
            nameof(IsLevelsGammaPlane1),
            nameof(IsLevelsGammaPlane2),
            nameof(IsLevelsGammaPlane3));
    }

    private void NotifyLevelsGammaPlanesAvailability()
    {
        NotifyProperties(
            nameof(IsLevelsGammaPlane1Available),
            nameof(IsLevelsGammaPlane2Available),
            nameof(IsLevelsGammaPlane3Available));
        NotifyLevelsGammaPlaneProperties();
        NotifyProperties(
            nameof(VapourSynthLevelsGammaFilter),
            nameof(AviSynthLevelsGammaFilter),
            nameof(SelectedLevelsGammaFilter),
            nameof(SelectedLevelsGammaFilterDisplay));
    }

    #endregion

    #region ColorBalance filter (ColorBalance_x64.dll, AVS+VS)

    // Section title is shared with the ffmpeg colorbalance section (ColorBalanceTitle).
    public static string AvsColorBalanceKeepLumaLabel => FilterScribeModalLangProvider.Current["SrcScribe.AvsColorBalanceKeepLumaLabel"];
    public static string AvsColorBalanceCurveModeLabel => FilterScribeModalLangProvider.Current["SrcScribe.AvsColorBalanceCurveModeLabel"];
    public static string AvsColorBalanceDitherLabel => Lang.Dither;
    public static string AvsColorBalanceDitherNoneLabel => Lang.None;
    public static string AvsColorBalanceDitherOrderedLabel => Lang.Ordered;

    /// <summary>curve_mode picker; display labels carry the raw plugin values "gimp" / "cinepaint" in Tag.</summary>
    public DropdownMenuVM AvsColorBalanceCurveDropdown { get; } = new();

    public bool AvsColorBalanceAdvanced
    {
        get => _avsColorBalanceAdvanced;
        set
        {
            if (!SetProperty(ref _avsColorBalanceAdvanced, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public bool IsAvsColorBalanceBasicVisible => !_avsColorBalanceAdvanced;
    public bool IsAvsColorBalanceAdvancedVisible => _avsColorBalanceAdvanced;

    // Integer values -100..100 emitted as-is; 0 is neutral and omitted; five evenly spaced
    // labels keep the axis readable, the value popup above the thumb spells out the value.
    private static readonly List<int> AvsColorBalanceTickValuesList =
        GenerateTickValues(AvsColorBalanceTickMinimum, AvsColorBalanceTickMaximum, 5);
    private static readonly List<string> AvsColorBalanceTickLabelsList =
        [.. AvsColorBalanceTickValuesList.Select(value => value.ToString(CultureInfo.InvariantCulture))];

    public static int AvsColorBalanceMinimum => AvsColorBalanceTickMinimum;
    public static int AvsColorBalanceMaximum => AvsColorBalanceTickMaximum;
    public static List<int> AvsColorBalanceTickValues => AvsColorBalanceTickValuesList;
    public static List<string> AvsColorBalanceTickLabels => AvsColorBalanceTickLabelsList;

    private static string FormatAvsColorBalanceValue(int tick) =>
        tick.ToString(CultureInfo.InvariantCulture);

    private static bool SetAvsColorBalanceTick(ref int field, int value)
    {
        int clamped = Math.Clamp(value, AvsColorBalanceTickMinimum, AvsColorBalanceTickMaximum);
        if (field == clamped) return false;
        field = clamped;
        return true;
    }

    public int AvsColorBalanceRTick
    {
        get => _avsColorBalanceRTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceRTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceRText => FormatAvsColorBalanceValue(_avsColorBalanceRTick);

    public int AvsColorBalanceGTick
    {
        get => _avsColorBalanceGTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceGTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceGText => FormatAvsColorBalanceValue(_avsColorBalanceGTick);

    public int AvsColorBalanceBTick
    {
        get => _avsColorBalanceBTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceBTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceBText => FormatAvsColorBalanceValue(_avsColorBalanceBTick);

    public bool AvsColorBalanceKeepLuma
    {
        get => _avsColorBalanceKeepLuma;
        set
        {
            if (!SetProperty(ref _avsColorBalanceKeepLuma, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public bool IsAvsColorBalanceDitherNone
    {
        get => _avsColorBalanceDither == AvsColorBalanceDitherNoneValue;
        set
        {
            if (value) SetAvsColorBalanceDither(AvsColorBalanceDitherNoneValue);
            else RefreshAvsColorBalanceDitherSelection();
        }
    }

    public bool IsAvsColorBalanceDitherOrdered
    {
        get => _avsColorBalanceDither == AvsColorBalanceDitherOrderedValue;
        set
        {
            if (value) SetAvsColorBalanceDither(AvsColorBalanceDitherOrderedValue);
            else RefreshAvsColorBalanceDitherSelection();
        }
    }

    public bool IsAvsColorBalanceDitherFloydSteinberg
    {
        get => _avsColorBalanceDither == AvsColorBalanceDitherFloydSteinbergValue;
        set
        {
            if (value) SetAvsColorBalanceDither(AvsColorBalanceDitherFloydSteinbergValue);
            else RefreshAvsColorBalanceDitherSelection();
        }
    }

    private void SetAvsColorBalanceDither(int value)
    {
        _avsColorBalanceDither = value;
        // Always refresh the group so clicking the already-selected checkbox snaps back on.
        RefreshAvsColorBalanceDitherSelection();
    }

    private void RefreshAvsColorBalanceDitherSelection()
    {
        NotifyProperties(
            nameof(IsAvsColorBalanceDitherNone),
            nameof(IsAvsColorBalanceDitherOrdered),
            nameof(IsAvsColorBalanceDitherFloydSteinberg),
            nameof(AviSynthColorBalanceFilter),
            nameof(AviSynthColorBalanceFilterDisplay),
            nameof(VapourSynthColorBalanceFilter),
            nameof(VapourSynthColorBalanceFilterDisplay),
            nameof(SelectedColorBalanceFilter),
            nameof(SelectedColorBalanceFilterDisplay));
    }

    public int AvsColorBalanceRsTick
    {
        get => _avsColorBalanceRsTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceRsTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceRsText => FormatAvsColorBalanceValue(_avsColorBalanceRsTick);

    public int AvsColorBalanceGsTick
    {
        get => _avsColorBalanceGsTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceGsTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceGsText => FormatAvsColorBalanceValue(_avsColorBalanceGsTick);

    public int AvsColorBalanceBsTick
    {
        get => _avsColorBalanceBsTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceBsTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceBsText => FormatAvsColorBalanceValue(_avsColorBalanceBsTick);

    public int AvsColorBalanceRmTick
    {
        get => _avsColorBalanceRmTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceRmTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceRmText => FormatAvsColorBalanceValue(_avsColorBalanceRmTick);

    public int AvsColorBalanceGmTick
    {
        get => _avsColorBalanceGmTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceGmTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceGmText => FormatAvsColorBalanceValue(_avsColorBalanceGmTick);

    public int AvsColorBalanceBmTick
    {
        get => _avsColorBalanceBmTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceBmTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceBmText => FormatAvsColorBalanceValue(_avsColorBalanceBmTick);

    public int AvsColorBalanceRhTick
    {
        get => _avsColorBalanceRhTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceRhTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceRhText => FormatAvsColorBalanceValue(_avsColorBalanceRhTick);

    public int AvsColorBalanceGhTick
    {
        get => _avsColorBalanceGhTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceGhTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceGhText => FormatAvsColorBalanceValue(_avsColorBalanceGhTick);

    public int AvsColorBalanceBhTick
    {
        get => _avsColorBalanceBhTick;
        set
        {
            if (!SetAvsColorBalanceTick(ref _avsColorBalanceBhTick, value)) return;
            NotifyAvsColorBalanceFilterProperties();
        }
    }

    public string AvsColorBalanceBhText => FormatAvsColorBalanceValue(_avsColorBalanceBhTick);

    private string AvsColorBalanceCurveModeValue =>
        AvsColorBalanceCurveDropdown.SelectedItem?.Tag as string ?? "gimp";

    /// <summary>
    /// ColorBalance_x64.dll call shared by the AviSynth and VapourSynth tabs. Basic mode writes
    /// each channel value to its rs/rm/rh group, advanced mode emits the nine rs..bh parameters;
    /// parameters at 0 are omitted so the plugin keeps its 0.0 defaults. coring, matrix and
    /// out_sixteen_bit are deliberately not exposed and stay at the plugin defaults.
    /// </summary>
    private List<string> BuildColorBalanceToneParts()
    {
        List<string> parts = [];
        if (_avsColorBalanceAdvanced)
        {
            AddColorBalancePart(parts, "rs", _avsColorBalanceRsTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gs", _avsColorBalanceGsTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bs", _avsColorBalanceBsTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "rm", _avsColorBalanceRmTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gm", _avsColorBalanceGmTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bm", _avsColorBalanceBmTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "rh", _avsColorBalanceRhTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gh", _avsColorBalanceGhTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bh", _avsColorBalanceBhTick, FormatAvsColorBalanceValue);
        }
        else
        {
            AddColorBalancePart(parts, "rs", _avsColorBalanceRTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gs", _avsColorBalanceGTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bs", _avsColorBalanceBTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "rm", _avsColorBalanceRTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gm", _avsColorBalanceGTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bm", _avsColorBalanceBTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "rh", _avsColorBalanceRTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "gh", _avsColorBalanceGTick, FormatAvsColorBalanceValue);
            AddColorBalancePart(parts, "bh", _avsColorBalanceBTick, FormatAvsColorBalanceValue);
        }
        return parts;
    }

    // Every tone slider of the panel sits at 0: no parts are emitted, so the plugin call is
    // N/A instead of a bare no-op ColorBalance(). keep_luma/dither/curve_mode stay at their
    // plugin defaults and add nothing on their own.
    private List<string>? BuildColorBalanceCallParts(bool python)
    {
        List<string> parts = BuildColorBalanceToneParts();
        if (parts.Count == 0)
            return null;

        parts.Add($"keep_luma={(_avsColorBalanceKeepLuma ? (python ? "True" : "true") : (python ? "False" : "false"))}");
        parts.Add($"curve_mode=\"{AvsColorBalanceCurveModeValue}\"");
        parts.Add($"dither={_avsColorBalanceDither}");
        return parts;
    }

    private string AvsColorBalanceFilterChain =>
        BuildColorBalanceCallParts(false) is List<string> parts
            ? "ColorBalance(" + string.Join(", ", parts) + ")"
            : LangProviderBase.NAText;

    // VapourSynth takes the same parameters; only keep_luma uses the Python True/False spelling.
    private string VapourSynthColorBalanceFilterChain =>
        BuildColorBalanceCallParts(true) is List<string> parts
            ? $"src = core.colorbalance.ColorBalance(src, {string.Join(", ", parts)})"
            : LangProviderBase.NAText;

    public string AviSynthColorBalanceFilter
    {
        get
        {
            if (AvsColorBalanceFilterChain == LangProviderBase.NAText)
                return LangProviderBase.NAText;
            string colorBalancePath = Path.Combine(ColorBalancePluginDirectory, "ColorBalance_x64.dll");
            return $"LoadPlugin(\"{colorBalancePath}\")\r\n{AvsColorBalanceFilterChain}";
        }
    }

    public string AviSynthColorBalanceFilterDisplay => BuildPluginLoadDisplay(AviSynthColorBalanceFilter);

    public string VapourSynthColorBalanceFilter
    {
        get
        {
            if (VapourSynthColorBalanceFilterChain == LangProviderBase.NAText)
                return LangProviderBase.NAText;
            string colorBalancePath = Path.Combine(ColorBalancePluginDirectory, "ColorBalance_x64.dll");
            return $"core.std.LoadPlugin(path=r\"{colorBalancePath}\")\r\n{VapourSynthColorBalanceFilterChain}";
        }
    }

    public string VapourSynthColorBalanceFilterDisplay => BuildPluginLoadDisplay(VapourSynthColorBalanceFilter);

    public string SelectedColorBalanceFilterDisplay =>
        GetSelectedTabFilter(AviSynthColorBalanceFilterDisplay, VapourSynthColorBalanceFilterDisplay, LangProviderBase.NAText);
    public string SelectedColorBalanceFilter =>
        GetSelectedTabFilter(AviSynthColorBalanceFilter, VapourSynthColorBalanceFilter, LangProviderBase.NAText);

    // ColorBalance_x64.dll is an x64-only experimental plugin in the bundled folder.
    private static string ColorBalancePluginDirectory =>
        BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins");

    private void NotifyAvsColorBalanceFilterProperties()
    {
        NotifyProperties(
            nameof(AvsColorBalanceAdvanced),
            nameof(IsAvsColorBalanceBasicVisible),
            nameof(IsAvsColorBalanceAdvancedVisible),
            nameof(AvsColorBalanceRTick),
            nameof(AvsColorBalanceRText),
            nameof(AvsColorBalanceGTick),
            nameof(AvsColorBalanceGText),
            nameof(AvsColorBalanceBTick),
            nameof(AvsColorBalanceBText),
            nameof(AvsColorBalanceRsTick),
            nameof(AvsColorBalanceRsText),
            nameof(AvsColorBalanceGsTick),
            nameof(AvsColorBalanceGsText),
            nameof(AvsColorBalanceBsTick),
            nameof(AvsColorBalanceBsText),
            nameof(AvsColorBalanceRmTick),
            nameof(AvsColorBalanceRmText),
            nameof(AvsColorBalanceGmTick),
            nameof(AvsColorBalanceGmText),
            nameof(AvsColorBalanceBmTick),
            nameof(AvsColorBalanceBmText),
            nameof(AvsColorBalanceRhTick),
            nameof(AvsColorBalanceRhText),
            nameof(AvsColorBalanceGhTick),
            nameof(AvsColorBalanceGhText),
            nameof(AvsColorBalanceBhTick),
            nameof(AvsColorBalanceBhText),
            nameof(AvsColorBalanceKeepLuma),
            nameof(AviSynthColorBalanceFilter),
            nameof(AviSynthColorBalanceFilterDisplay),
            nameof(VapourSynthColorBalanceFilter),
            nameof(VapourSynthColorBalanceFilterDisplay),
            nameof(SelectedColorBalanceFilter),
            nameof(SelectedColorBalanceFilterDisplay));
    }

    #endregion

    public static string UnsharpTitle =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpTitle"];
    public static string UnsharpLumaMatrixWidthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpLumaMatrixWidthLabel"];
    public static string UnsharpLumaMatrixHeightLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpLumaMatrixHeightLabel"];
    public static string UnsharpReuseLumaWidthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpReuseLumaWidthLabel"];
    public static string UnsharpLumaStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpLumaStrengthLabel"];
    public static string UnsharpChromaPlanesLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpChromaPlanesLabel"];
    public static string UnsharpChromaProportionalLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpChromaProportionalLabel"];
    public static string UnsharpChromaMatrixWidthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpChromaMatrixWidthLabel"];
    public static string UnsharpChromaMatrixHeightLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpChromaMatrixHeightLabel"];
    public static string UnsharpChromaStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpChromaStrengthLabel"];
    public static string UnsharpAlphaPlanesLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpAlphaPlanesLabel"];
    public static string UnsharpAlphaMatrixWidthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpAlphaMatrixWidthLabel"];
    public static string UnsharpAlphaMatrixHeightLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpAlphaMatrixHeightLabel"];
    public static string UnsharpReuseAlphaWidthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpReuseAlphaWidthLabel"];
    public static string UnsharpAlphaStrengthLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpAlphaStrengthLabel"];
    public static string UnsharpUseAsBlurLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.UnsharpUseAsBlurLabel"];

    public static int UnsharpMatrixSizeMinimum => UnsharpMatrixSizeMinimumValue;
    public static int UnsharpMatrixSizeMaximum => UnsharpMatrixSizeMaximumValue;
    public static int UnsharpMatrixSizeTickCount => UnsharpMatrixSizeTickCountValue;

    private static readonly List<int> UnsharpMatrixSizeTickValuesList =
        [.. Enumerable.Range(0, UnsharpMatrixSizeTickCountValue)
            .Select(i => UnsharpMatrixSizeMinimumValue + i * UnsharpMatrixSizeStepValue)];
    private static readonly List<string> UnsharpMatrixSizeTickLabelsList =
        [.. UnsharpMatrixSizeTickValuesList.Select(value => value.ToString())];
    private static readonly List<int> UnsharpPositiveStrengthTickValuesList =
        GenerateTickValues(UnsharpStrengthMinimumTick, UnsharpStrengthMaximumTick, 5);
    private static readonly List<int> UnsharpNegativeStrengthTickValuesList =
        GenerateTickValues(UnsharpBlurStrengthMinimumTick, UnsharpBlurStrengthMaximumTick, 5);
    private static readonly List<string> UnsharpPositiveStrengthTickLabelsList =
        [.. UnsharpPositiveStrengthTickValuesList.Select(FormatUnsharpStrength)];
    private static readonly List<string> UnsharpNegativeStrengthTickLabelsList =
        [.. UnsharpNegativeStrengthTickValuesList.Select(FormatUnsharpStrength)];

    public static List<int> UnsharpMatrixSizeTickValues => UnsharpMatrixSizeTickValuesList;
    public static List<string> UnsharpMatrixSizeTickLabels => UnsharpMatrixSizeTickLabelsList;

    public int UnsharpLx
    {
        get => _unsharpLx;
        set
        {
            if (!SetProperty(ref _unsharpLx, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpLy
    {
        get => _unsharpLy;
        set
        {
            if (!SetProperty(ref _unsharpLy, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    /// <summary>
    /// When checked, unsharp reuses the luma matrix width as its height, so the ly slider
    /// is hidden and ly follows lx.
    /// </summary>
    public bool UnsharpReuseLumaWidth
    {
        get => _unsharpReuseLumaWidth;
        set
        {
            if (!SetProperty(ref _unsharpReuseLumaWidth, value)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpLumaStrengthMinimum =>
        UnsharpLumaUseAsBlur ? UnsharpBlurStrengthMinimumTick : UnsharpStrengthMinimumTick;
    public int UnsharpLumaStrengthMaximum =>
        UnsharpLumaUseAsBlur ? UnsharpBlurStrengthMaximumTick : UnsharpStrengthMaximumTick;

    public int UnsharpLumaStrength
    {
        get => _unsharpLumaStrength;
        set
        {
            int clamped = ClampUnsharpStrength(value, UnsharpLumaUseAsBlur);
            if (!SetProperty(ref _unsharpLumaStrength, clamped)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public bool UnsharpLumaUseAsBlur
    {
        get => _unsharpLumaUseAsBlur;
        set
        {
            if (!SetProperty(ref _unsharpLumaUseAsBlur, value)) return;
            // Match the AviSynth Blur checkbox: switching modes resets to the 1.0 / -1.0 step.
            SetProperty(ref _unsharpLumaStrength,
                value ? UnsharpBlurStrengthDefaultTick : UnsharpStrengthDefaultTick,
                nameof(UnsharpLumaStrength));
            NotifyUnsharpFilterProperties();
        }
    }

    public string UnsharpLumaStrengthText => FormatUnsharpStrength(UnsharpLumaStrength);

    public List<string> UnsharpLumaStrengthTickLabels => UnsharpLumaUseAsBlur
        ? UnsharpNegativeStrengthTickLabelsList
        : UnsharpPositiveStrengthTickLabelsList;
    public List<int> UnsharpLumaStrengthTickValues => UnsharpLumaUseAsBlur
        ? UnsharpNegativeStrengthTickValuesList
        : UnsharpPositiveStrengthTickValuesList;

    public bool IsUnsharpChromaAvailable =>
        _hasSourceAnalysis && FFProbePixelFormatRules.SupportsUnsharpChroma(_sourceFormat);

    public bool UnsharpChromaEnabled
    {
        get => _unsharpChromaEnabled;
        set
        {
            bool next = value && IsUnsharpChromaAvailable;
            if (!SetProperty(ref _unsharpChromaEnabled, next)) return;
            if (next)
            {
                _unsharpChromaUseAsBlur = false;
                _unsharpChromaStrength = UnsharpStrengthDefaultTick;
            }
            NotifyUnsharpFilterProperties();
        }
    }

    /// <summary>
    /// When checked, cx/cy are derived from lx/ly with the source chroma subsampling and
    /// the manual cx/cy sliders are hidden.
    /// </summary>
    public bool UnsharpChromaProportional
    {
        get => _unsharpChromaProportional;
        set
        {
            if (!SetProperty(ref _unsharpChromaProportional, value)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpCx
    {
        get => _unsharpCx;
        set
        {
            if (!SetProperty(ref _unsharpCx, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpCy
    {
        get => _unsharpCy;
        set
        {
            if (!SetProperty(ref _unsharpCy, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpChromaStrengthMinimum =>
        UnsharpChromaUseAsBlur ? UnsharpBlurStrengthMinimumTick : UnsharpStrengthMinimumTick;
    public int UnsharpChromaStrengthMaximum =>
        UnsharpChromaUseAsBlur ? UnsharpBlurStrengthMaximumTick : UnsharpStrengthMaximumTick;

    public int UnsharpChromaStrength
    {
        get => _unsharpChromaStrength;
        set
        {
            int clamped = ClampUnsharpStrength(value, UnsharpChromaUseAsBlur);
            if (!SetProperty(ref _unsharpChromaStrength, clamped)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public bool UnsharpChromaUseAsBlur
    {
        get => _unsharpChromaUseAsBlur;
        set
        {
            if (!SetProperty(ref _unsharpChromaUseAsBlur, value)) return;
            SetProperty(ref _unsharpChromaStrength,
                value ? UnsharpBlurStrengthDefaultTick : UnsharpStrengthDefaultTick,
                nameof(UnsharpChromaStrength));
            NotifyUnsharpFilterProperties();
        }
    }

    public string UnsharpChromaStrengthText => FormatUnsharpStrength(UnsharpChromaStrength);

    public List<string> UnsharpChromaStrengthTickLabels => UnsharpChromaUseAsBlur
        ? UnsharpNegativeStrengthTickLabelsList
        : UnsharpPositiveStrengthTickLabelsList;
    public List<int> UnsharpChromaStrengthTickValues => UnsharpChromaUseAsBlur
        ? UnsharpNegativeStrengthTickValuesList
        : UnsharpPositiveStrengthTickValuesList;

    public bool IsUnsharpAlphaAvailable =>
        _hasSourceAnalysis && FFProbePixelFormatRules.HasAlphaPlane(_sourceFormat);

    public bool UnsharpAlphaEnabled
    {
        get => _unsharpAlphaEnabled;
        set
        {
            bool next = value && IsUnsharpAlphaAvailable;
            if (!SetProperty(ref _unsharpAlphaEnabled, next)) return;
            if (next)
            {
                _unsharpAlphaUseAsBlur = false;
                _unsharpAlphaStrength = UnsharpStrengthDefaultTick;
            }
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpAx
    {
        get => _unsharpAx;
        set
        {
            if (!SetProperty(ref _unsharpAx, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpAy
    {
        get => _unsharpAy;
        set
        {
            if (!SetProperty(ref _unsharpAy, NormalizeUnsharpMatrixSize(value))) return;
            NotifyUnsharpFilterProperties();
        }
    }

    /// <summary>
    /// When checked, the alpha matrix height follows its width, so the ay slider is hidden.
    /// </summary>
    public bool UnsharpReuseAlphaWidth
    {
        get => _unsharpReuseAlphaWidth;
        set
        {
            if (!SetProperty(ref _unsharpReuseAlphaWidth, value)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public int UnsharpAlphaStrengthMinimum =>
        UnsharpAlphaUseAsBlur ? UnsharpBlurStrengthMinimumTick : UnsharpStrengthMinimumTick;
    public int UnsharpAlphaStrengthMaximum =>
        UnsharpAlphaUseAsBlur ? UnsharpBlurStrengthMaximumTick : UnsharpStrengthMaximumTick;

    public int UnsharpAlphaStrength
    {
        get => _unsharpAlphaStrength;
        set
        {
            int clamped = ClampUnsharpStrength(value, UnsharpAlphaUseAsBlur);
            if (!SetProperty(ref _unsharpAlphaStrength, clamped)) return;
            NotifyUnsharpFilterProperties();
        }
    }

    public bool UnsharpAlphaUseAsBlur
    {
        get => _unsharpAlphaUseAsBlur;
        set
        {
            if (!SetProperty(ref _unsharpAlphaUseAsBlur, value)) return;
            SetProperty(ref _unsharpAlphaStrength,
                value ? UnsharpBlurStrengthDefaultTick : UnsharpStrengthDefaultTick,
                nameof(UnsharpAlphaStrength));
            NotifyUnsharpFilterProperties();
        }
    }

    public string UnsharpAlphaStrengthText => FormatUnsharpStrength(UnsharpAlphaStrength);

    public List<string> UnsharpAlphaStrengthTickLabels => UnsharpAlphaUseAsBlur
        ? UnsharpNegativeStrengthTickLabelsList
        : UnsharpPositiveStrengthTickLabelsList;
    public List<int> UnsharpAlphaStrengthTickValues => UnsharpAlphaUseAsBlur
        ? UnsharpNegativeStrengthTickValuesList
        : UnsharpPositiveStrengthTickValuesList;

    private int UnsharpEffectiveLy => UnsharpReuseLumaWidth ? UnsharpLx : UnsharpLy;
    private int UnsharpEffectiveAy => UnsharpReuseAlphaWidth ? UnsharpAx : UnsharpAy;

    private (int Cx, int Cy) GetEffectiveUnsharpChromaSize()
    {
        if (UnsharpChromaProportional
            && FFProbePixelFormatRules.GetUnsharpChromaMatrixSize(
                UnsharpLx, UnsharpEffectiveLy, _sourceFormat) is { } scaled)
        {
            return scaled;
        }

        return (UnsharpCx, UnsharpCy);
    }

    private static int NormalizeUnsharpMatrixSize(int value)
    {
        int clamped = Math.Clamp(value, UnsharpMatrixSizeMinimumValue, UnsharpMatrixSizeMaximumValue);
        return (clamped & 1) == 0 ? Math.Min(UnsharpMatrixSizeMaximumValue, clamped + 1) : clamped;
    }

    private static int ClampUnsharpStrength(int value, bool useAsBlur) => useAsBlur
        ? Math.Clamp(value, UnsharpBlurStrengthMinimumTick, UnsharpBlurStrengthMaximumTick)
        : Math.Clamp(value, UnsharpStrengthMinimumTick, UnsharpStrengthMaximumTick);

    private static string FormatUnsharpStrength(int tick) =>
        FormatTrimmedDecimal(tick * UnsharpStrengthScale);

    private string UnsharpFilterChain
    {
        get
        {
            var (cx, cy) = GetEffectiveUnsharpChromaSize();
            string chroma = UnsharpChromaEnabled
                ? $":cx={cx}:cy={cy}:ca={UnsharpChromaStrengthText}"
                : string.Empty;
            string alpha = UnsharpAlphaEnabled
                ? $":ax={UnsharpAx}:ay={UnsharpEffectiveAy}:aa={UnsharpAlphaStrengthText}"
                : string.Empty;
            return $"unsharp=lx={UnsharpLx}:ly={UnsharpEffectiveLy}:la={UnsharpLumaStrengthText}"
                + chroma + alpha;
        }
    }

    public string UnsharpFilter => $"-filter:v \"{UnsharpFilterChain}\"";
    public string UnsharpFilterDisplay => UnsharpFilterChain;

    private void NotifyUnsharpFilterProperties()
    {
        NotifyProperties(
            nameof(UnsharpLx),
            nameof(UnsharpLy),
            nameof(UnsharpReuseLumaWidth),
            nameof(UnsharpLumaStrength),
            nameof(UnsharpLumaUseAsBlur),
            nameof(UnsharpLumaStrengthMinimum),
            nameof(UnsharpLumaStrengthMaximum),
            nameof(UnsharpLumaStrengthText),
            nameof(UnsharpLumaStrengthTickLabels),
            nameof(UnsharpLumaStrengthTickValues),
            nameof(IsUnsharpChromaAvailable),
            nameof(UnsharpChromaEnabled),
            nameof(UnsharpChromaProportional),
            nameof(UnsharpCx),
            nameof(UnsharpCy),
            nameof(UnsharpChromaStrength),
            nameof(UnsharpChromaUseAsBlur),
            nameof(UnsharpChromaStrengthMinimum),
            nameof(UnsharpChromaStrengthMaximum),
            nameof(UnsharpChromaStrengthText),
            nameof(UnsharpChromaStrengthTickLabels),
            nameof(UnsharpChromaStrengthTickValues),
            nameof(IsUnsharpAlphaAvailable),
            nameof(UnsharpAlphaEnabled),
            nameof(UnsharpAx),
            nameof(UnsharpAy),
            nameof(UnsharpReuseAlphaWidth),
            nameof(UnsharpAlphaStrength),
            nameof(UnsharpAlphaUseAsBlur),
            nameof(UnsharpAlphaStrengthMinimum),
            nameof(UnsharpAlphaStrengthMaximum),
            nameof(UnsharpAlphaStrengthText),
            nameof(UnsharpAlphaStrengthTickLabels),
            nameof(UnsharpAlphaStrengthTickValues),
            nameof(UnsharpFilter),
            nameof(UnsharpFilterDisplay));
    }

    public static string FFmpegSubtitleFilter =>
        "-filter_complex \"ass='X\\:/path/to/subtitle.ass':fontsdir='Y\\:/dir/of/fonts'\"";
    public static string FFmpegSubtitleFilterDisplay =>
        "\"ass='X\\:/path/to/subtitle.ass':fontsdir='Y\\:/dir/of/fonts'\"";

    private static string FormatAviSynthAssRenderDimension(int value, string name) =>
        value > 0 ? value.ToString() : $"<ffprobe {name}>";

    public string FFmpegFpsScaleFilter =>
        HasFpsFilter && HasScaleFilter
            ? BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: false, FpsFilterChain, ResolutionFilterChain)
            : LangProviderBase.NAText;

    public string FFmpegLowToHighColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.LowToHigh);
    public string FFmpegLowToHighColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.LowToHigh) ?? LangProviderBase.NAText;
    public string FFmpegHighToLowColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.HighToLow);
    public string FFmpegHighToLowColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.HighToLow) ?? LangProviderBase.NAText;
    public string FFmpegHdrToSdrColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.HdrToSdr);
    public string FFmpegHdrToSdrColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.HdrToSdr) ?? LangProviderBase.NAText;
    public string FFmpegHighHdrToLowSdrColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.HighHdrToSdr);
    public string FFmpegHighHdrToLowSdrColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.HighHdrToSdr) ?? LangProviderBase.NAText;
    public string FFmpegHlgToSdrColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.HlgToSdr);
    public string FFmpegHlgToSdrColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.HlgToSdr) ?? LangProviderBase.NAText;
    public string FFmpegDoviSdrTo709ColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.DoviSdrTo709);
    public string FFmpegDoviSdrTo709ColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.DoviSdrTo709) ?? LangProviderBase.NAText;
    public string FFmpegDoviHdrToSdrColorFilter =>
        GetColorSpaceStrategyFilter(ColorSpaceStrategy.DoviHdrToSdr);
    public string FFmpegDoviHdrToSdrColorFilterDisplay =>
        GetColorSpaceStrategyFilterChain(ColorSpaceStrategy.DoviHdrToSdr) ?? LangProviderBase.NAText;

    // VapourSynth color space filters
    public string VapourSynthLowToHighColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.LowToHigh) ?? LangProviderBase.NAText;
    public string VapourSynthHighToLowColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.HighToLow) ?? LangProviderBase.NAText;
    public string VapourSynthHdrToSdrColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.HdrToSdr) ?? LangProviderBase.NAText;
    public string VapourSynthHighHdrToLowSdrColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.HighHdrToSdr) ?? LangProviderBase.NAText;
    public string VapourSynthHlgToSdrColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.HlgToSdr) ?? LangProviderBase.NAText;
    public string VapourSynthDoviSdrTo709ColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.DoviSdrTo709) ?? LangProviderBase.NAText;
    public string VapourSynthDoviHdrToSdrColorFilterDisplay =>
        GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy.DoviHdrToSdr) ?? LangProviderBase.NAText;

    // AviSynth color space filters
    public string AviSynthLowToHighColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.LowToHigh) ?? LangProviderBase.NAText;
    public string AviSynthHighToLowColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.HighToLow) ?? LangProviderBase.NAText;
    public string AviSynthHdrToSdrColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.HdrToSdr) ?? LangProviderBase.NAText;
    public string AviSynthHighHdrToLowSdrColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.HighHdrToSdr) ?? LangProviderBase.NAText;
    public string AviSynthHlgToSdrColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.HlgToSdr) ?? LangProviderBase.NAText;
    public string AviSynthDoviSdrTo709ColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.DoviSdrTo709) ?? LangProviderBase.NAText;
    public string AviSynthDoviHdrToSdrColorFilterDisplay =>
        GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy.DoviHdrToSdr) ?? LangProviderBase.NAText;
    public string AviSynthChroma422Filter => BuildAviSynthChromaFilter("422") ?? LangProviderBase.NAText;
    public string AviSynthChroma420Filter => BuildAviSynthChromaFilter("420") ?? LangProviderBase.NAText;
    public string VapourSynthChroma422Filter => BuildVapourSynthChromaFilter("422") ?? LangProviderBase.NAText;
    public string VapourSynthChroma420Filter => BuildVapourSynthChromaFilter("420") ?? LangProviderBase.NAText;
    public string FFmpegChroma422Filter => BuildFFmpegChromaFilter("422") ?? LangProviderBase.NAText;
    public string FFmpegChroma420Filter => BuildFFmpegChromaFilter("420") ?? LangProviderBase.NAText;
    // VapourSynth chroma conversion is preceded by a fmtconv LoadPlugin line, which is
    // summarised for display but inserted in full.
    public string AviSynthChroma422FilterDisplay => AviSynthChroma422Filter;
    public string AviSynthChroma420FilterDisplay => AviSynthChroma420Filter;
    public string VapourSynthChroma422FilterDisplay => BuildPluginLoadDisplay(VapourSynthChroma422Filter);
    public string VapourSynthChroma420FilterDisplay => BuildPluginLoadDisplay(VapourSynthChroma420Filter);
    public string FFmpegChroma422FilterDisplay => FFmpegChroma422Filter;
    public string FFmpegChroma420FilterDisplay => FFmpegChroma420Filter;

    // LoadPlugin commands for color space filters
    public static string VapourSynthPlaceboLoadCommand => BuildVapourSynthPlaceboLoadCommand();
    public static string AviSynthPlaceboLoadCommand => BuildAviSynthPlaceboLoadCommand();
    public static string VapourSynthPlaceboLoadCommandDisplay => BuildPluginLoadDisplay(VapourSynthPlaceboLoadCommand);
    public static string AviSynthPlaceboLoadCommandDisplay => BuildPluginLoadDisplay(AviSynthPlaceboLoadCommand);

    public bool CanInsertAviSynthChroma422Filter => CanUseChromaSubsampling(ChromaSubsampling.Yuv444);
    public bool CanInsertAviSynthChroma420Filter => CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
        || CanUseChromaSubsampling(ChromaSubsampling.Yuv422);
    public bool CanInsertVapourSynthChroma422Filter => CanUseChromaSubsampling(ChromaSubsampling.Yuv444);
    public bool CanInsertVapourSynthChroma420Filter => CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
        || CanUseChromaSubsampling(ChromaSubsampling.Yuv422);
    public bool CanInsertFFmpegChroma422Filter => CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
        && FFProbePixelFormatRules.GetYuv422PixelFormat(_sourceBitDepth) != null;
    public bool CanInsertFFmpegChroma420Filter => (CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
        || CanUseChromaSubsampling(ChromaSubsampling.Yuv422))
        && FFProbePixelFormatRules.GetYuv420PixelFormat(_sourceBitDepth) != null;

    private ChromaSubsampling SourceChromaSubsampling =>
        FFProbePixelFormatRules.GetChromaSubsampling(_sourceFormat);

    private string? SourceChromaLocation => NormalizeChromaLocation(_colorSpaceAnalysis.ColorChromaLocation);

    private bool CanUseChromaSubsampling(ChromaSubsampling source) =>
        !_hasSourceValidationError()
        && SourceChromaSubsampling == source;

    private string? BuildAviSynthChromaFilter(string target)
    {
        ChromaSubsampling source = SourceChromaSubsampling;
        bool canConvert = target == "422"
            ? CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
            : CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
                || CanUseChromaSubsampling(ChromaSubsampling.Yuv422);
        if (!canConvert) return null;

        // YUV444 has no subsampled chroma to locate; YUV422 without signalled
        // chroma_location omits ChromaInPlacement and lets AviSynth use its default
        // instead of guessing a placement value.
        string inputPlacement = source == ChromaSubsampling.Yuv422 && SourceChromaLocation != null
            ? $"ChromaInPlacement=\"{SourceChromaLocation}\", "
            : string.Empty;
        return $"ConvertToYUV{target}({inputPlacement}ChromaOutPlacement=\"left\", Chromaresample=\"spline36\")";
    }

    private string? BuildVapourSynthChromaFilter(string target)
    {
        ChromaSubsampling source = SourceChromaSubsampling;
        bool canConvert = target == "422"
            ? CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
            : CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
                || CanUseChromaSubsampling(ChromaSubsampling.Yuv422);
        if (!canConvert) return null;

        string inputPlacement = source == ChromaSubsampling.Yuv422 && SourceChromaLocation != null
            ? $", cplace_in=\"{SourceChromaLocation}\""
            : string.Empty;
        string pluginsDir = Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
        string fmtconvPath = Path.Combine(pluginsDir, "fmtconv.dll");
        return $"core.std.LoadPlugin(r\"{fmtconvPath}\")\r\n" +
               $"src = core.fmtc.resample(src, css=\"{target}\", kernel=\"spline36\", cplace=\"left\"{inputPlacement})";
    }

    /// <summary>
    /// Create ffmpeg YUV444→YUV422, YUV444→YUV420, YUV422→YUV420 filter string
    /// </summary>
    /// <param name="target">
    /// Downsample target: "422" or "420". The output -pix_fmt follows the target and source bit depth.
    /// </param>
    /// <remarks>libplacebo (is not designed) to handle chroma resizing</remarks>
    /// <returns></returns>
    private string? BuildFFmpegChromaFilter(string target)
    {
        bool is422Target = target == "422";
        if (is422Target)
        {
            if (!CanUseChromaSubsampling(ChromaSubsampling.Yuv444))
                return null;
        }
        else if (!CanUseChromaSubsampling(ChromaSubsampling.Yuv444)
            && !CanUseChromaSubsampling(ChromaSubsampling.Yuv422))
        {
            return null;
        }

        string? outputFormat = is422Target
            ? FFProbePixelFormatRules.GetYuv422PixelFormat(_sourceBitDepth)
            : FFProbePixelFormatRules.GetYuv420PixelFormat(_sourceBitDepth);
        if (outputFormat == null) return null;

        // YUV444 has no subsampled input to locate; YUV422 without signalled
        // chroma_location omits in_chroma_loc and lets swscale use its default
        // instead of guessing a location value.
        string chromaInPart = SourceChromaSubsampling == ChromaSubsampling.Yuv422 && SourceChromaLocation != null
            ? $":in_chroma_loc={SourceChromaLocation}"
            : string.Empty;
        string filter = $"scale=flags=spline+accurate_rnd+full_chroma_int{chromaInPart}:out_chroma_loc=left";
        string args = BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: false, filter);
        return $"{args} -pix_fmt {outputFormat}";
    }

    private static string? NormalizeChromaLocation(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        return value.Trim().ToLowerInvariant() switch
        {
            "left" => "left",
            "center" => "center",
            "topleft" or "top_left" => "top_left",
            "top" => "top",
            "bottomleft" or "bottom_left" => "bottom_left",
            "bottom" => "bottom",
            "dv" => "dv",
            _ => null
        };
    }

    public string FFmpegFpsColorScaleFilter
    {
        get
        {
            string? color = ColorSpaceFilterChain;
            string? fps = FpsFilterChain;
            string? scale = ResolutionFilterChain;
            if (color == null || fps == null || scale == null) return LangProviderBase.NAText;
            return BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: color != null, fps, color, scale);
        }
    }

    public string FFmpegFullChainFilter
    {
        get
        {
            string? sar = SarRepairFilterChain;
            string? color = ColorSpaceFilterChain;
            string? fps = FpsFilterChain;
            string? scale = ResolutionFilterChain;
            if (sar == null || color == null || fps == null || scale == null) return LangProviderBase.NAText;
            return BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: color != null, fps, sar, color, scale);
        }
    }

    public string FFmpegHqdn3dFullChainFilter
    {
        get
        {
            string? sar = SarRepairFilterChain;
            string? color = ColorSpaceFilterChain;
            string? fps = FpsFilterChain;
            string? scale = ResolutionFilterChain;
            if (sar == null || color == null || fps == null || scale == null) return LangProviderBase.NAText;
            return BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: color != null, FFmpegHqdn3dFilterChain, fps, sar, color, scale);
        }
    }

    public bool CanInsertFFmpegFpsFilter => HasFpsFilter;
    public bool CanInsertFFmpegSarRepairFilter => HasSarRepairFilter;
    public bool CanInsertFFmpegResizeFilter => HasScaleFilter;
    public bool CanInsertFFmpegLowToHighColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.LowToHigh);
    public bool CanInsertFFmpegHighToLowColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.HighToLow);
    public bool CanInsertFFmpegHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HdrToSdr);
    public bool CanInsertFFmpegHighHdrToLowSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HighHdrToSdr);
    public bool CanInsertFFmpegHlgToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HlgToSdr);
    public bool CanInsertFFmpegDoviSdrTo709ColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviSdrTo709);
    public bool CanInsertFFmpegDoviHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviHdrToSdr);

    public bool CanInsertVapourSynthLowToHighColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.LowToHigh);
    public bool CanInsertVapourSynthHighToLowColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.HighToLow);
    public bool CanInsertVapourSynthHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HdrToSdr) && HasColorSpacePeakNits;
    public bool CanInsertVapourSynthHighHdrToLowSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HighHdrToSdr) && HasColorSpacePeakNits;
    public bool CanInsertVapourSynthHlgToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HlgToSdr) && HasColorSpacePeakNits;
    public bool CanInsertVapourSynthDoviSdrTo709ColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviSdrTo709);
    public bool CanInsertVapourSynthDoviHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviHdrToSdr) && HasColorSpacePeakNits;

    public bool CanInsertAviSynthLowToHighColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.LowToHigh);
    public bool CanInsertAviSynthHighToLowColorFilter => IsColorSpaceStrategyShown(ColorSpaceStrategy.HighToLow);
    public bool CanInsertAviSynthHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HdrToSdr) && HasColorSpacePeakNits;
    public bool CanInsertAviSynthHighHdrToLowSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HighHdrToSdr) && HasColorSpacePeakNits;
    public bool CanInsertAviSynthHlgToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.HlgToSdr) && HasColorSpacePeakNits;
    public bool CanInsertAviSynthDoviSdrTo709ColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviSdrTo709);
    public bool CanInsertAviSynthDoviHdrToSdrColorFilter =>
        IsColorSpaceStrategyShown(ColorSpaceStrategy.DoviHdrToSdr) && HasColorSpacePeakNits;

    private string GetColorSpaceStrategyFilter(ColorSpaceStrategy strategy) =>
        IsColorSpaceStrategyShown(strategy)
            ? BuildFFmpegFilterArgs(includeSwsFlags: false, includeCsp709Flags: true, BuildColorSpaceStrategyFilterChain(strategy))
            : LangProviderBase.NAText;

    private string? GetColorSpaceStrategyFilterChain(ColorSpaceStrategy strategy) =>
        IsColorSpaceStrategyShown(strategy)
            ? BuildColorSpaceStrategyFilterChain(strategy)
            : null;

    private static string? BuildColorSpaceStrategyFilterChain(ColorSpaceStrategy strategy) =>
        ColorSpaceConverter.BuildFFmpegFilter(strategy);

    private string? GetVapourSynthColorSpaceFilterChain(ColorSpaceStrategy strategy)
    {
        if (!IsColorSpaceStrategyShown(strategy)) return null;

        string? filter = ColorSpaceConverter.BuildVapourSynthFilter(
            strategy,
            _colorSpaceAnalysis.ColorTransfer);

        if (filter == null) return null;

        filter = ReplaceColorSpacePeakNits(filter, strategy);
        int outputBitDepth = GetPlaceboOutputBitDepth();
        return $"src = core.fmtc.bitdepth(src, bits=16)\r\n{filter}\r\nsrc = core.fmtc.bitdepth(src, bits={outputBitDepth})";
    }

    private string? GetAviSynthColorSpaceFilterChain(ColorSpaceStrategy strategy)
    {
        if (!IsColorSpaceStrategyShown(strategy)) return null;

        string? filter = ColorSpaceConverter.BuildAviSynthFilter(
            strategy,
            _colorSpaceAnalysis.ColorTransfer,
            _colorSpaceAnalysis.ColorPrimaries,
            _colorSpaceAnalysis.ColorMatrix,
            _colorSpaceAnalysis.FrameRate);

        if (filter == null) return null;

        // Undeterminable Bt601 standard: report "N/A" as-is, without the bit depth wrapper
        if (filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal)) return filter;

        filter = ReplaceColorSpacePeakNits(filter, strategy);
        int outputBitDepth = GetPlaceboOutputBitDepth();
        // Warning: AviSynth does not use "src =" pattern, it is VapourSynth specific
        return $"fmtc_bitdepth(bits=16)\r\n{filter}\r\nfmtc_bitdepth(bits={outputBitDepth})";
    }

    private string ReplaceColorSpacePeakNits(string filter, ColorSpaceStrategy strategy)
    {
        if (!RequiresColorSpacePeakNits(strategy)
            || !HasColorSpacePeakNits
            || !double.TryParse(ColorSpacePeakNits, NumberStyles.Float, CultureInfo.InvariantCulture, out double peakNits))
            return filter;

        return filter.Replace("<nits>", peakNits.ToString("G", CultureInfo.InvariantCulture));
    }

    private int GetPlaceboOutputBitDepth() =>
        _sourceBitDepth is 8 or 10 or 12 or 14 or 16 or 32 ? _sourceBitDepth : 16;

    private static string BuildVapourSynthPlaceboLoadCommand()
    {
        string pluginsDir = Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
        string placeboPath = Path.Combine(pluginsDir, "libvs_placebo.dll");
        string fmtconvPath = Path.Combine(pluginsDir, "fmtconv.dll");
        return $"core.std.LoadPlugin(r\"{placeboPath}\")\r\n" +
               $"core.std.LoadPlugin(r\"{fmtconvPath}\")";
    }

    private static string BuildAviSynthPlaceboLoadCommand()
    {
        string pluginsDir = Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
        string placeboPath = Path.Combine(pluginsDir, "libplacebo_Render.dll");
        string fmtconvPath = Path.Combine(pluginsDir, "fmtconv.dll");
        return $"LoadPlugin(\"{placeboPath}\")\r\n" +
               $"LoadPlugin(\"{fmtconvPath}\")";
    }

    private void RefreshColorSpaceFilters()
    {
        NotifyProperties(
            nameof(ColorSpaceFilterChain),
            nameof(FFmpegLowToHighColorFilter),
            nameof(FFmpegLowToHighColorFilterDisplay),
            nameof(FFmpegHighToLowColorFilter),
            nameof(FFmpegHighToLowColorFilterDisplay),
            nameof(FFmpegHdrToSdrColorFilter),
            nameof(FFmpegHdrToSdrColorFilterDisplay),
            nameof(FFmpegHighHdrToLowSdrColorFilter),
            nameof(FFmpegHighHdrToLowSdrColorFilterDisplay),
            nameof(FFmpegHlgToSdrColorFilter),
            nameof(FFmpegHlgToSdrColorFilterDisplay),
            nameof(FFmpegDoviSdrTo709ColorFilter),
            nameof(FFmpegDoviSdrTo709ColorFilterDisplay),
            nameof(FFmpegDoviHdrToSdrColorFilter),
            nameof(FFmpegDoviHdrToSdrColorFilterDisplay),
            nameof(VapourSynthLowToHighColorFilterDisplay),
            nameof(VapourSynthHighToLowColorFilterDisplay),
            nameof(VapourSynthHdrToSdrColorFilterDisplay),
            nameof(VapourSynthHighHdrToLowSdrColorFilterDisplay),
            nameof(VapourSynthHlgToSdrColorFilterDisplay),
            nameof(VapourSynthDoviSdrTo709ColorFilterDisplay),
            nameof(VapourSynthDoviHdrToSdrColorFilterDisplay),
            nameof(AviSynthLowToHighColorFilterDisplay),
            nameof(AviSynthHighToLowColorFilterDisplay),
            nameof(AviSynthHdrToSdrColorFilterDisplay),
            nameof(AviSynthHighHdrToLowSdrColorFilterDisplay),
            nameof(AviSynthHlgToSdrColorFilterDisplay),
            nameof(AviSynthDoviSdrTo709ColorFilterDisplay),
            nameof(AviSynthDoviHdrToSdrColorFilterDisplay),
            nameof(SelectedLowToHighColorFilterDisplay),
            nameof(SelectedLowToHighColorFilter),
            nameof(SelectedHighToLowColorFilterDisplay),
            nameof(SelectedHighToLowColorFilter),
            nameof(SelectedHdrToSdrColorFilterDisplay),
            nameof(SelectedHdrToSdrColorFilter),
            nameof(SelectedHighHdrToLowSdrColorFilterDisplay),
            nameof(SelectedHighHdrToLowSdrColorFilter),
            nameof(SelectedHlgToSdrColorFilterDisplay),
            nameof(SelectedHlgToSdrColorFilter),
            nameof(SelectedDoviSdrTo709ColorFilterDisplay),
            nameof(SelectedDoviSdrTo709ColorFilter),
            nameof(SelectedDoviHdrToSdrColorFilterDisplay),
            nameof(SelectedDoviHdrToSdrColorFilter),
            nameof(VapourSynthPlaceboLoadCommand),
            nameof(VapourSynthPlaceboLoadCommandDisplay),
            nameof(AviSynthPlaceboLoadCommand),
            nameof(AviSynthPlaceboLoadCommandDisplay),
            nameof(AviSynthChroma422Filter),
            nameof(AviSynthChroma420Filter),
            nameof(VapourSynthChroma422Filter),
            nameof(VapourSynthChroma420Filter),
            nameof(FFmpegChroma422Filter),
            nameof(FFmpegChroma420Filter),
            nameof(AviSynthChroma422FilterDisplay),
            nameof(AviSynthChroma420FilterDisplay),
            nameof(VapourSynthChroma422FilterDisplay),
            nameof(VapourSynthChroma420FilterDisplay),
            nameof(FFmpegChroma422FilterDisplay),
            nameof(FFmpegChroma420FilterDisplay),
            nameof(SelectedChroma422FilterDisplay),
            nameof(SelectedChroma422Filter),
            nameof(SelectedChroma420FilterDisplay),
            nameof(SelectedChroma420Filter),
            nameof(CanInsertAviSynthChroma422Filter),
            nameof(CanInsertAviSynthChroma420Filter),
            nameof(CanInsertVapourSynthChroma422Filter),
            nameof(CanInsertVapourSynthChroma420Filter),
            nameof(CanInsertFFmpegChroma422Filter),
            nameof(CanInsertFFmpegChroma420Filter),
            nameof(FFmpegFpsColorScaleFilter),
            nameof(FFmpegFullChainFilter),
            nameof(FFmpegHqdn3dFullChainFilter),
            nameof(CanInsertFFmpegLowToHighColorFilter),
            nameof(CanInsertFFmpegHighToLowColorFilter),
            nameof(CanInsertFFmpegHdrToSdrColorFilter),
            nameof(CanInsertFFmpegHighHdrToLowSdrColorFilter),
            nameof(CanInsertFFmpegHlgToSdrColorFilter),
            nameof(CanInsertFFmpegDoviSdrTo709ColorFilter),
            nameof(CanInsertFFmpegDoviHdrToSdrColorFilter),
            nameof(CanInsertVapourSynthLowToHighColorFilter),
            nameof(CanInsertVapourSynthHighToLowColorFilter),
            nameof(CanInsertVapourSynthHdrToSdrColorFilter),
            nameof(CanInsertVapourSynthHighHdrToLowSdrColorFilter),
            nameof(CanInsertVapourSynthHlgToSdrColorFilter),
            nameof(CanInsertVapourSynthDoviSdrTo709ColorFilter),
            nameof(CanInsertVapourSynthDoviHdrToSdrColorFilter),
            nameof(CanInsertAviSynthLowToHighColorFilter),
            nameof(CanInsertAviSynthHighToLowColorFilter),
            nameof(CanInsertAviSynthHdrToSdrColorFilter),
            nameof(CanInsertAviSynthHighHdrToLowSdrColorFilter),
            nameof(CanInsertAviSynthHlgToSdrColorFilter),
            nameof(CanInsertAviSynthDoviSdrTo709ColorFilter),
            nameof(CanInsertAviSynthDoviHdrToSdrColorFilter));
    }

    private string BuildFFmpegFilterArgs(bool includeSwsFlags, bool includeCsp709Flags, params string?[] filters)
    {
        return FFMpegFilterArgs.Build(includeSwsFlags, includeCsp709Flags, _colorSpaceAnalysis.PixelFormat, filters);
    }

    private bool NeedsResolutionBitDepthWrapper =>
        _sourceBitDepth > 0 && !IsNativeWorkingBitDepth(_sourceBitDepth);

    /// <summary>Depths vszipcl and libplacebo work in natively; others need a fmtconv wrapper.</summary>
    private static bool IsNativeWorkingBitDepth(int bitDepth) => bitDepth is 8 or 16 or 32;

    private int ResolutionWorkingBitDepth => _sourceBitDepth switch
    {
        > 0 and < 8 => 8,
        > 8 and < 16 => 16,
        > 16 => 32,
        _ => _sourceBitDepth
    };

    private string BuildVapourSynthResolutionFilter()
    {
        string filter =
            $"src = core.placebo.Resample(src, width={ResolutionWidth}, height={ResolutionHeight}, filter=\"spline36\", antiring=0.1)";
        if (!NeedsResolutionBitDepthWrapper) return filter;

        return $"src = core.fmtc.bitdepth(src, bits={ResolutionWorkingBitDepth})\r\n" +
               filter +
               $"\r\nsrc = core.fmtc.bitdepth(src, bits={_sourceBitDepth})";
    }

    private string BuildAviSynthResolutionFilter()
    {
        string filter =
            $"libplacebo_Render(width={ResolutionWidth}, height={ResolutionHeight}, aspect_mode=\"fit\", upscaler=\"spline36\", downscaler=\"spline36\", antiringing_strength=0.1)";
        if (!NeedsResolutionBitDepthWrapper) return filter;

        return $"fmtc_bitdepth(bits={ResolutionWorkingBitDepth})\r\n" +
               filter +
               $"\r\nfmtc_bitdepth(bits={_sourceBitDepth})";
    }

    public string VapourSynthResolutionPlaceboLoadCommand => BuildVapourSynthResolutionPlaceboLoadCommand();
    public string AviSynthResolutionPlaceboLoadCommand => BuildAviSynthResolutionPlaceboLoadCommand();

    private string BuildVapourSynthResolutionPlaceboLoadCommand()
    {
        string pluginsDir = Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
        string placeboPath = Path.Combine(pluginsDir, "libvs_placebo.dll");
        string command = $"core.std.LoadPlugin(r\"{placeboPath}\")";
        if (NeedsResolutionBitDepthWrapper)
            command += $"\r\ncore.std.LoadPlugin(r\"{Path.Combine(pluginsDir, "fmtconv.dll")}\")";
        return command;
    }

    private string BuildAviSynthResolutionPlaceboLoadCommand()
    {
        string pluginsDir = Environment.Is64BitProcess
            ? BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins")
            : BundledToolPathResolver.ResolveFolder("x86-AVS-VS-plugins");
        string command = $"LoadPlugin(\"{Path.Combine(pluginsDir, "libplacebo_Render.dll")}\")";
        if (NeedsResolutionBitDepthWrapper)
            command += $"\r\nLoadPlugin(\"{Path.Combine(pluginsDir, "fmtconv.dll")}\")";
        return command;
    }

    public string VapourSynthResizeFilter =>
        HasScaleFilter ? BuildVapourSynthResolutionFilter() : LangProviderBase.NAText;

    public string VapourSynthResizeFilterWithImport =>
        HasScaleFilter
            ? $"{VapourSynthResolutionPlaceboLoadCommand}\r\n{VapourSynthResizeFilter}"
            : LangProviderBase.NAText;

    public string VapourSynthCropFilter =>
        HasCropFilter
            ? $"src = core.std.CropAbs(src, {CropWidth}, {CropHeight})"
            : LangProviderBase.NAText;

    public string AviSynthResizeFilter =>
        HasScaleFilter ? BuildAviSynthResolutionFilter() : LangProviderBase.NAText;

    public string AviSynthResizeFilterWithImport =>
        HasScaleFilter
            ? $"{AviSynthResolutionPlaceboLoadCommand}\r\n{AviSynthResizeFilter}"
            : LangProviderBase.NAText;

    public string AviSynthCropFilter =>
        HasCropFilter
            // AviSynth Crop(left, top, right, bottom) counts a negative right or bottom from the far
            // edge, which is exactly the L / T / R / B pixel counts the sliders hold.
            ? $"Crop({CropLeft}, {CropTop}, -{CropRight}, -{CropBottom})"
            : LangProviderBase.NAText;

    public bool CanInsertAviSynthResizeFilter => HasScaleFilter;
    public bool CanInsertVapourSynthResizeFilter => HasScaleFilter;
    public bool CanInsertAviSynthCropFilter => HasCropFilter;
    public bool CanInsertVapourSynthCropFilter => HasCropFilter;
    public bool CanInsertFFmpegCropFilter => HasCropFilter;
    public bool CanInsertVSZipCLFilter => CanUseVSZipCL;

    private bool CanUseVSZipCL =>
        LibImportProviderM.IsOpenCLAvailable
        && FFProbePixelFormatRules.IsYuvRgbOrGray(_sourceFormat);

    #region Nearest-neighbor scaling

    // Point-resample counterpart of the libplacebo resize group: the same slider layout, but the
    // target starts in upscale mode and the emitted filters are the nearest-neighbor variants of
    // each frame server (PointResize / resize.Point / scale flags=neighbor). None of them needs a
    // plugin load or a bit-depth wrapper, they resample in the source format natively.
    private bool _isNearestNeighborUpscale = true;
    public bool IsNearestNeighborUpscale
    {
        get => _isNearestNeighborUpscale;
        set
        {
            if (!SetProperty(ref _isNearestNeighborUpscale, value)) return;
            ResetNearestNeighborTarget();
            NotifyNearestNeighborFilterProperties();
        }
    }

    private bool _isNearestNeighborAspectLocked = true;
    public bool IsNearestNeighborAspectLocked
    {
        get => _isNearestNeighborAspectLocked;
        set
        {
            if (!SetProperty(ref _isNearestNeighborAspectLocked, value)) return;
            if (value) SetNearestNeighborHeight(_nearestNeighborHeight);
            NotifyNearestNeighborFilterProperties();
        }
    }

    private int _nearestNeighborWidth;
    public int NearestNeighborWidth
    {
        get => _nearestNeighborWidth;
        set
        {
            int clamped = ResolutionScale.EnsureEven(Math.Clamp(value, NearestNeighborWidthMinimum, NearestNeighborWidthMaximum));
            if (!SetProperty(ref _nearestNeighborWidth, clamped)) return;
            if (IsNearestNeighborAspectLocked)
                SetNearestNeighborHeightFromWidth(clamped);
            NotifyNearestNeighborFilterProperties();
        }
    }

    private int _nearestNeighborHeight;
    public int NearestNeighborHeight
    {
        get => _nearestNeighborHeight;
        set => SetNearestNeighborHeight(value);
    }

    private void SetNearestNeighborHeight(int value)
    {
        int clamped = ResolutionScale.EnsureEven(Math.Clamp(value, NearestNeighborHeightMinimum, NearestNeighborHeightMaximum));
        if (!SetProperty(ref _nearestNeighborHeight, clamped)) return;
        if (IsNearestNeighborAspectLocked)
            SetNearestNeighborWidthFromHeight(clamped);
        NotifyNearestNeighborFilterProperties();
    }

    private void SetNearestNeighborHeightFromWidth(int width)
    {
        if (!HasSource || ScaleSourceWidth <= 0) return;
        int height = ResolutionScale.EnsureValid((int)Math.Round(width * (double)ScaleSourceHeight / ScaleSourceWidth));
        SetProperty(ref _nearestNeighborHeight, Math.Clamp(height, NearestNeighborHeightMinimum, NearestNeighborHeightMaximum), nameof(NearestNeighborHeight));
    }

    private void SetNearestNeighborWidthFromHeight(int height)
    {
        if (!HasSource || ScaleSourceHeight <= 0) return;
        int width = ResolutionScale.EnsureValid((int)Math.Round(height * (double)ScaleSourceWidth / ScaleSourceHeight));
        SetProperty(ref _nearestNeighborWidth, Math.Clamp(width, NearestNeighborWidthMinimum, NearestNeighborWidthMaximum), nameof(NearestNeighborWidth));
    }

    public int NearestNeighborWidthMinimum => NearestNeighborMinimum(ScaleSourceWidth);
    public int NearestNeighborWidthMaximum => NearestNeighborMaximum(ScaleSourceWidth);
    public int NearestNeighborHeightMinimum => NearestNeighborMinimum(ScaleSourceHeight);
    public int NearestNeighborHeightMaximum => NearestNeighborMaximum(ScaleSourceHeight);
    public int NearestNeighborStep => FFProbePixelFormatRules.GetResolutionScaleStep(_sourceFormat);

    public List<string> NearestNeighborWidthTickLabels =>
        GetCachedTickLabels(ref _nearestNeighborWidthTickLabelCache, NearestNeighborWidthMinimum, NearestNeighborWidthMaximum,
            static (min, max) => ResolutionScale.GenerateHeightTickLabels(min, max, 5));
    public List<string> NearestNeighborHeightTickLabels =>
        GetCachedTickLabels(ref _nearestNeighborHeightTickLabelCache, NearestNeighborHeightMinimum, NearestNeighborHeightMaximum,
            static (min, max) => ResolutionScale.GenerateHeightTickLabels(min, max, 5));

    private (int Min, int Max, List<string> Labels)? _nearestNeighborWidthTickLabelCache;
    private (int Min, int Max, List<string> Labels)? _nearestNeighborHeightTickLabelCache;

    private int NearestNeighborMinimum(int sourceDimension) => IsNearestNeighborUpscale
        ? ResolutionScale.EnsureValid(sourceDimension)
        : ResolutionScale.MinimumTargetHeight;

    private int NearestNeighborMaximum(int sourceDimension) => !HasSource
        ? ResolutionScale.MinimumTargetHeight
        : IsNearestNeighborUpscale
            ? ResolutionScale.EnsureValid((int)Math.Min(int.MaxValue, (long)sourceDimension * 4))
            : ResolutionScale.EnsureValid(sourceDimension);

    public string NearestNeighborTargetDisplay => !HasSource ? "--" : $"{NearestNeighborWidth}x{NearestNeighborHeight}";

    private bool HasNearestNeighborFilter => HasSource
        && (NearestNeighborWidth != ScaleSourceWidth || NearestNeighborHeight != ScaleSourceHeight);

    private void ResetNearestNeighborTarget()
    {
        int width = IsNearestNeighborUpscale
            ? NearestNeighborWidthMinimum
            : NearestNeighborWidthMaximum;
        int height = IsNearestNeighborUpscale
            ? NearestNeighborHeightMinimum
            : NearestNeighborHeightMaximum;

        _nearestNeighborWidth = width;
        _nearestNeighborHeight = height;
        if (IsNearestNeighborAspectLocked && HasSource)
            SetNearestNeighborWidthFromHeight(height);

        OnPropertyChanged(nameof(NearestNeighborWidth));
        OnPropertyChanged(nameof(NearestNeighborHeight));
        NotifyNearestNeighborFilterProperties();
    }

    // The AviSynth and VapourSynth templates always take both dimensions. FFmpeg's scale filter
    // derives the missing axis from -2, so the locked case hands it the width alone and the
    // unlocked case spells both dimensions out.
    private string? NearestNeighborFilterChain => !HasNearestNeighborFilter
        ? null
        : IsNearestNeighborAspectLocked
            ? $"scale={NearestNeighborWidth}:-2:flags=neighbor"
            : $"scale={NearestNeighborWidth}:{NearestNeighborHeight}:flags=neighbor";

    public string AviSynthNearestNeighborFilter =>
        HasNearestNeighborFilter
            ? $"PointResize({NearestNeighborWidth}, {NearestNeighborHeight})"
            : LangProviderBase.NAText;

    public string VapourSynthNearestNeighborFilter =>
        HasNearestNeighborFilter
            ? $"src = core.resize.Point(src, width={NearestNeighborWidth}, height={NearestNeighborHeight})"
            : LangProviderBase.NAText;

    public string FFmpegNearestNeighborFilter =>
        NearestNeighborFilterChain is string filter
            ? $"-filter:v \"{filter}\""
            : LangProviderBase.NAText;

    public string FFmpegNearestNeighborFilterDisplay =>
        NearestNeighborFilterChain ?? LangProviderBase.NAText;

    public bool CanInsertAviSynthNearestNeighborFilter => HasNearestNeighborFilter;
    public bool CanInsertVapourSynthNearestNeighborFilter => HasNearestNeighborFilter;
    public bool CanInsertFFmpegNearestNeighborFilter => HasNearestNeighborFilter;

    private void NotifyNearestNeighborFilterProperties()
    {
        NotifyProperties(
            nameof(IsNearestNeighborUpscale),
            nameof(IsNearestNeighborAspectLocked),
            nameof(NearestNeighborWidth),
            nameof(NearestNeighborHeight),
            nameof(NearestNeighborWidthMinimum),
            nameof(NearestNeighborWidthMaximum),
            nameof(NearestNeighborHeightMinimum),
            nameof(NearestNeighborHeightMaximum),
            nameof(NearestNeighborStep),
            nameof(NearestNeighborWidthTickLabels),
            nameof(NearestNeighborHeightTickLabels),
            nameof(NearestNeighborTargetDisplay),
            nameof(AviSynthNearestNeighborFilter),
            nameof(VapourSynthNearestNeighborFilter),
            nameof(FFmpegNearestNeighborFilter),
            nameof(FFmpegNearestNeighborFilterDisplay),
            nameof(CanInsertAviSynthNearestNeighborFilter),
            nameof(CanInsertVapourSynthNearestNeighborFilter),
            nameof(CanInsertFFmpegNearestNeighborFilter),
            nameof(SelectedNearestNeighborFilterDisplay),
            nameof(SelectedNearestNeighborFilter));
    }

    #endregion

    #region MMPX 2x upscale

    // MMPX.dll is a dual AviSynth/VapourSynth plugin bundled in the x64 plugin folder: a fixed
    // 2x upscale without parameters, so the row is a single insert button. It resamples in the
    // source format natively and needs no bit-depth wrapper; ffmpeg has no counterpart.
    private static string MmpxPluginPath =>
        Path.Combine(BundledToolPathResolver.ResolveFolder("x64-AVS-VS-plugins"), "MMPX.dll");

    public string AviSynthMmpxFilter =>
        $"LoadPlugin(\"{MmpxPluginPath}\")\r\n" +
        $"MMPX()";

    public string AviSynthMmpxFilterDisplay => BuildPluginLoadDisplay(AviSynthMmpxFilter);

    public string VapourSynthMmpxFilter =>
        $"core.std.LoadPlugin(r\"{MmpxPluginPath}\")\r\n" +
        $"src = core.mmpx.MMPX(src)";

    public string VapourSynthMmpxFilterDisplay => BuildPluginLoadDisplay(VapourSynthMmpxFilter);

    #endregion

    private void RecomputeTarget()
    {
        ResetResolutionTarget();
        ResetNearestNeighborTarget();
        NotifyScaleFilterProperties();
    }

    private void ScheduleCropRefresh()
    {
        _cropRefreshPending = true;
        _cropRefreshTimer.Stop();
        _cropRefreshTimer.Start();
    }

    private void FlushPendingCropRefresh()
    {
        if (!_cropRefreshPending)
            return;

        _cropRefreshPending = false;
        _cropRefreshTimer.Stop();
        RefreshScaleForCropChange();
    }

    private void RefreshScaleForCropChange()
    {
        OnPropertyChanged(nameof(IsScaleApplicable));
        OnPropertyChanged(nameof(ResolutionWidthMinimum));
        OnPropertyChanged(nameof(ResolutionWidthMaximum));
        OnPropertyChanged(nameof(ResolutionHeightMinimum));
        OnPropertyChanged(nameof(ResolutionHeightMaximum));
        OnPropertyChanged(nameof(ResolutionWidthTickLabels));
        OnPropertyChanged(nameof(ResolutionHeightTickLabels));
        ResetResolutionTarget();
        ResetNearestNeighborTarget();
        NotifyScaleFilterProperties();
    }

    private void ResetCropEdges()
    {
        _cropLeft = 0;
        _cropTop = 0;
        _cropRight = 0;
        _cropBottom = 0;
        OnPropertyChanged(nameof(CropLeft));
        OnPropertyChanged(nameof(CropTop));
        OnPropertyChanged(nameof(CropRight));
        OnPropertyChanged(nameof(CropBottom));
        OnPropertyChanged(nameof(CropHorizontalMinValue));
        OnPropertyChanged(nameof(CropHorizontalMaxValue));
        OnPropertyChanged(nameof(CropVerticalMinValue));
        OnPropertyChanged(nameof(CropVerticalMaxValue));
        OnPropertyChanged(nameof(CropWidth));
        OnPropertyChanged(nameof(CropHeight));
    }

    private void RecomputeCrop()
    {
        OnPropertyChanged(nameof(CropWidthStep));
        OnPropertyChanged(nameof(CropHeightStep));
        OnPropertyChanged(nameof(CropHorizontalStep));
        OnPropertyChanged(nameof(CropVerticalStep));
        OnPropertyChanged(nameof(CropHorizontalMaximum));
        OnPropertyChanged(nameof(CropVerticalMaximum));
        OnPropertyChanged(nameof(CropHorizontalTickLabels));
        OnPropertyChanged(nameof(CropVerticalTickLabels));

        _cropLeft = 0;
        _cropTop = 0;
        _cropRight = 0;
        _cropBottom = 0;
        OnPropertyChanged(nameof(CropLeft));
        OnPropertyChanged(nameof(CropTop));
        OnPropertyChanged(nameof(CropRight));
        OnPropertyChanged(nameof(CropBottom));
        OnPropertyChanged(nameof(CropHorizontalMinValue));
        OnPropertyChanged(nameof(CropHorizontalMaxValue));
        OnPropertyChanged(nameof(CropVerticalMinValue));
        OnPropertyChanged(nameof(CropVerticalMaxValue));
        OnPropertyChanged(nameof(CropWidth));
        OnPropertyChanged(nameof(CropHeight));
        NotifyCropFilterProperties();
    }

    private static List<string> GenerateCropTickLabels(int min, int max, int count)
    {
        List<string> labels = [];
        if (count <= 1 || max <= min)
        {
            labels.Add(min.ToString(CultureInfo.InvariantCulture));
            return labels;
        }

        for (int i = 0; i < count; i++)
        {
            int value = min + (max - min) * i / (count - 1);
            labels.Add(value.ToString(CultureInfo.InvariantCulture));
        }
        return labels;
    }
    #endregion

    #region Source format options (VFR -> CFR, RGB -> YUV)
    private bool _isFrameRateVariable;
    private int _frameRateNum;
    private int _frameRateDen;
    private bool _avsEnableFpsParams;
    private bool _vpyEnableFpsParams;
    private bool _avsEnableRgbToYuv = true;
    private bool _vpyEnableRgbToYuv = true;

    public bool IsFrameRateVariable => _isFrameRateVariable;
    public bool IsFrameRateApplicable => HasSource && _isFrameRateVariable;

    public int FrameRateNum => _frameRateNum;
    public int FrameRateDen => _frameRateDen;

    public bool AvsEnableFpsParams
    {
        get => _avsEnableFpsParams;
        set
        {
            if (SetProperty(ref _avsEnableFpsParams, value))
            {
                OnPropertyChanged(nameof(AvsPrefix));
            }
        }
    }

    public bool VpyEnableFpsParams
    {
        get => _vpyEnableFpsParams;
        set
        {
            if (SetProperty(ref _vpyEnableFpsParams, value))
            {
                OnPropertyChanged(nameof(VpyPrefix));
            }
        }
    }

    public bool AvsEnableRgbToYuv
    {
        get => _avsEnableRgbToYuv;
        set
        {
            if (SetProperty(ref _avsEnableRgbToYuv, value))
            {
                OnPropertyChanged(nameof(AvsPrefix));
            }
        }
    }

    public bool VpyEnableRgbToYuv
    {
        get => _vpyEnableRgbToYuv;
        set
        {
            if (!SetProperty(ref _vpyEnableRgbToYuv, value)) return;

            OnPropertyChanged(nameof(VpyPrefix));
            OnPropertyChanged(nameof(VSZipCLHasRgbSource));
            RefreshVSZipCLSourceDependentProperties();
            NotifyCasPlanesAvailability();
            NotifyLevelsGammaPlanesAvailability();
            NotifyLevelsRangePlanesAvailability();
        }
    }

    public bool IsRgbToYuvConversionApplicable =>
        HasSource && FFProbePixelFormatRules.IsRgb(_sourceFormat);

    public static string EnableFpsParamsLabel => "LWLibav VFR\u2192CFR";
    public static string EnableRgbToYuvLabel =>
        FilterScribeModalLangProvider.Current["SrcScribe.EnableRgbToYuvLabel"];

    #endregion

    #region ffmpeg FreeText (session only)
    private string _ffmpegFreeText = "";
    public string FFmpegFreeText
    {
        get => _ffmpegFreeText;
        set
        {
            if (SetProperty(ref _ffmpegFreeText, value))
                OnFilterInputChanged();
        }
    }

    public bool CanClearFilters =>
        !string.IsNullOrEmpty(_selectedTabIndex switch
        {
            0 => _avsUserInput,
            1 => _vpyUserInput,
            2 => _ffmpegFreeText,
            _ => string.Empty
        });

    public static string ClearFiltersText => UILangProvider.Current["Clear"];

    private void OnFilterInputChanged()
    {
        OnPropertyChanged(nameof(CanClearFilters));
        ClearFiltersCommand?.OnCanExecuteChanged();
    }

    private void ClearFilters()
    {
        switch (_selectedTabIndex)
        {
            case 0:
                AvsUserInput = string.Empty;
                break;
            case 1:
                VpyUserInput = string.Empty;
                break;
            case 2:
                FFmpegFreeText = string.Empty;
                break;
        }
    }

    /// <summary>
    /// Open In IDE button label. Deliberately says IDE, not text editor: the editor executable
    /// is configurable in settings, reusing the same setting as the raw JSON viewer
    /// (OpenRawAnalysisCmd), with notepad as the fallback.
    /// </summary>
    public static string OpenInIdeText => FilterScribeModalLangProvider.Current["SrcScribe.OpenInIde"];

    private bool _isUserInputEditorOpen;

    /// <summary>Bound to every user input box: locked while the external editor holds it.</summary>
    public bool IsUserInputBoxEnabled => !_isUserInputEditorOpen;

    public bool CanOpenInIde => !_isUserInputEditorOpen;

    /// <summary>
    /// Dumps the selected tab's user input into a temp file with an extension/language suited
    /// to the external editor and waits for the configured editor. The input boxes lock
    /// meanwhile; whatever the editor saves is read back into the box, then the temp file is
    /// removed by <see cref="ExternalEditor"/>.
    /// </summary>
    private async Task OpenUserInputInIdeEditorAsync()
    {
        if (_isUserInputEditorOpen) return;

        int tabIndex = _selectedTabIndex;
        string content = tabIndex switch
        {
            0 => _avsUserInput,
            1 => _vpyUserInput,
            _ => _ffmpegFreeText
        };
        ScriptKind kind = tabIndex switch
        {
            0 => ScriptKind.AviSynth,
            1 => ScriptKind.VapourSynth,
            _ => ScriptKind.Cmd
        };

        SetUserInputEditorOpen(true);
        try
        {
            string? editorPath = _getTextEditorPath?.Invoke();
            if (string.IsNullOrWhiteSpace(editorPath)) editorPath = "notepad.exe";

            string sourceName = Path.GetFileNameWithoutExtension(_getsrcPath());
            if (string.IsNullOrWhiteSpace(sourceName)) sourceName = "FilterScribe";

            string edited = await ExternalEditor.EditAsync(
                content,
                kind,
                editorPath,
                WaitForExternalEditor,
                $"{sourceName}_UserInput");

            switch (tabIndex)
            {
                case 0:
                    AvsUserInput = edited;
                    break;
                case 1:
                    VpyUserInput = edited;
                    break;
                case 2:
                    FFmpegFreeText = edited;
                    break;
            }
        }
        catch (Exception ex)
        {
            new OpenErrModalCmd(
                _modalNavS,
                FilterScribeModalLangProvider.WindowTitle,
                ex.Message).Execute(null);
        }
        finally
        {
            SetUserInputEditorOpen(false);
        }
    }

    private Task WaitForExternalEditor()
    {
        new OpenInfoModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.WindowTitle,
            UILangProvider.Current["Editor.WaitMessage"]).Execute(null);
        return Task.CompletedTask;
    }

    private void SetUserInputEditorOpen(bool isOpen)
    {
        _isUserInputEditorOpen = isOpen;
        OnPropertyChanged(nameof(IsUserInputBoxEnabled));
        OnPropertyChanged(nameof(CanOpenInIde));
        OpenInIdeCommand.OnCanExecuteChanged();
    }

    private void AppendSelectedFilter(string? filter)
    {
        if (IsFFmpegTabSelected)
            AppendFFmpegFilter(filter);
        else if (IsVpyTabSelected)
            AppendScriptFilter(ref _vpyUserInput, filter, nameof(VpyUserInput));
        else
        {
            // Inserting a manyPlus frequency-domain filter is the first moment
            // the libfftw3f-3.dll dependency becomes certain; check then, once
            // per FilterScribe session, before the filter lands in the script.
            if (IsManyPlusFrequencyFilter(filter)) CheckAndOfferFftwCopy();
            AppendScriptFilter(ref _avsUserInput, filter, nameof(AvsUserInput));
        }
    }

    private static bool IsManyPlusFrequencyFilter(string? filter) =>
        !string.IsNullOrWhiteSpace(filter)
        && FrequencyFilterCallRegex.IsMatch(filter);

    private static readonly System.Text.RegularExpressions.Regex FrequencyFilterCallRegex =
        new(@"\bF[12]Q\w*\s*\(", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// manyPlus frequency-domain filters load libfftw3f-3.dll from the
    /// avs2yuv / avs2pipemod directory, but the bundled copy lives under
    /// 1cenc/x64-AVS-VS-plugins (64-bit) or x86-AVS-VS-plugins (32-bit).
    /// The file name is the same in both, so only the process-matching
    /// build can be copied. When a destination is missing, ask once
    /// whether to copy it there; declining (or a failed copy) never blocks
    /// the insert — the user can still fix it by hand.
    /// </summary>
    private static string FftwPluginFolder =>
        Environment.Is64BitProcess ? "x64-AVS-VS-plugins" : "x86-AVS-VS-plugins";
    private void CheckAndOfferFftwCopy()
    {
        if (_fftwCopyPromptShown) return;
        _fftwCopyPromptShown = true;

        List<string> destinations = [];
        foreach (string? toolPath in ExistingTools(_getAvs2yuvPath?.Invoke(), _getAvs2pipemodPath?.Invoke()))
        {
            string destination = Path.Combine(Path.GetDirectoryName(toolPath)!, "libfftw3f-3.dll");
            if (!File.Exists(destination)) destinations.Add(destination);
        }
        if (destinations.Count == 0) return;

        string source = Path.Combine(
            BundledToolPathResolver.ResolveFolder(FftwPluginFolder), "libfftw3f-3.dll");
        if (!File.Exists(source))
        {
            new OpenErrModalCmd(_modalNavS,
                FilterScribeModalLangProvider.Current["SrcScribe.FftwMissingTitle"],
                string.Format(FilterScribeModalLangProvider.Current["SrcScribe.FftwSourceMissing"], FftwPluginFolder)).Execute(null);
            return;
        }

        if (!ShowFftwCopyConfirmation(string.Join("\r\n", destinations), FftwPluginFolder)) return;

        try
        {
            foreach (string destination in destinations)
                File.Copy(source, destination, overwrite: true);
        }
        catch (Exception ex)
        {
            new OpenErrModalCmd(_modalNavS,
                FilterScribeModalLangProvider.Current["SrcScribe.FftwMissingTitle"], ex.Message).Execute(null);
        }
    }

    private bool ShowFftwCopyConfirmation(string destinations, string pluginFolder)
    {
        ConfirmationModal window = new();
        ConfirmationVM vm = ConfirmationVM.CreateWarning(
            FilterScribeModalLangProvider.Current["SrcScribe.FftwMissingTitle"],
            string.Format(FilterScribeModalLangProvider.Current["SrcScribe.FftwMissingMessage"], destinations, pluginFolder),
            new ActionCmd(_ => { window.DialogResult = false; window.Close(); }),
            new ActionCmd(_ => { window.DialogResult = true; window.Close(); }));
        window.DataContext = vm;
        Window? owner = OpenCloseBase.GetSafeOwnerWindow();
        if (owner != null) window.Owner = owner;
        _modalNavS.CurrentModalVM = vm;
        bool result = window.ShowDialog() == true;
        _modalNavS.Close();
        return result;
    }

    private static bool CanInsertFilter(object? parameter) =>
        parameter is string filter
        && !string.IsNullOrWhiteSpace(filter)
        && !filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal);

    private void AppendScriptFilter(ref string target, string? filter, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(filter) || filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal))
            return;

        filter = DropExistingPluginLoads(target, filter);
        if (string.IsNullOrWhiteSpace(filter))
            return;

        target = string.IsNullOrEmpty(target)
            ? filter
            : target.TrimEnd('\r', '\n') + "\r\n" + filter;

        OnPropertyChanged(propertyName);
        OnFilterInputChanged();
    }

    // Plugin loads all point at the same bundled folder, so a load line that already
    // exists in the script (whole-line match) is never inserted again; script import
    // lines (TAAmbk preamble, AviSynth Import) dedupe the same way, and the fmtconv
    // hasattr guard is dropped together with its load line to keep the block intact.
    private static string DropExistingPluginLoads(string script, string filter)
    {
        HashSet<string> scriptLines =
            [.. script.Split("\r\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        List<string> kept = [];
        string[] lines = filter.Split("\r\n");
        for (int i = 0; i < lines.Length; i++)
        {
            string trimmed = lines[i].Trim();
            if (trimmed.StartsWith(PluginLoadGuardPrefix, StringComparison.Ordinal))
            {
                string loadLine = i + 1 < lines.Length ? lines[i + 1].Trim() : string.Empty;
                if (scriptLines.Contains(loadLine, StringComparer.Ordinal))
                {
                    i++; // skip the guarded load line as well
                    continue;
                }
                kept.Add(lines[i]);
                continue;
            }

            if (IsPluginLoadLine(trimmed) && scriptLines.Contains(trimmed, StringComparer.Ordinal))
                continue;

            if (IsAvsScriptImportLine(trimmed) && scriptLines.Contains(trimmed, StringComparer.Ordinal))
                continue;

            if (IsTAAmbkPreambleLine(trimmed) && scriptLines.Contains(trimmed, StringComparer.Ordinal))
                continue;

            kept.Add(lines[i]);
        }
        return string.Join("\r\n", kept);
    }

    // AviSynth Import("...") lines dedupe like plugin loads: an identical whole line already
    // present in the script is never inserted again.
    private static bool IsAvsScriptImportLine(string trimmedLine) =>
        trimmedLine.StartsWith("Import(\"", StringComparison.Ordinal);

    private static bool IsTAAmbkPreambleLine(string trimmedLine) =>
        trimmedLine == "import sys"
        || trimmedLine == $"import {TAAmbkModuleName} as taa"
        || trimmedLine.StartsWith("sys.path.insert(0, r\"", StringComparison.Ordinal);

    private void AppendFFmpegFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter) || filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal))
            return;

        if (filter.StartsWith("-filter_complex", StringComparison.OrdinalIgnoreCase))
        {
            FFmpegFreeText = string.IsNullOrWhiteSpace(FFmpegFreeText)
                ? filter.Trim()
                : $"{FFmpegFreeText.Trim()} {filter.Trim()}";
            return;
        }

        if (!TrySplitVideoFilterArgs(filter, out string generatedChain, out string generatedSuffix, out string generatedPrefix))
        {
            FFmpegFreeText = string.IsNullOrWhiteSpace(FFmpegFreeText)
                ? filter.Trim()
                : $"{FFmpegFreeText.Trim()} {filter.Trim()}";
            return;
        }

        if (ContainsLibplaceboFilter(generatedChain))
        {
            AppendFFmpegLibplaceboChain(generatedChain, generatedSuffix, generatedPrefix);
            return;
        }

        AppendFFmpegChain(generatedChain, generatedSuffix, generatedPrefix);
    }

    private void AppendFFmpegNativeFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter) || filter.Contains(LangProviderBase.NAText, StringComparison.Ordinal))
            return;

        if (!TrySplitVideoFilterArgs(filter, out string generatedChain, out string generatedSuffix, out string generatedPrefix))
        {
            AppendFFmpegFilter(filter);
            return;
        }

        if (!TrySplitVideoFilterArgs(FFmpegFreeText, out string currentChain, out string currentSuffix, out string currentPrefix))
        {
            AppendFFmpegChain(generatedChain, generatedSuffix, generatedPrefix);
            return;
        }

        List<string> currentFilters = SplitFilterChain(currentChain);
        int libplaceboIndex = currentFilters.FindIndex(IsLibplaceboFilter);
        if (libplaceboIndex < 0)
        {
            AppendFFmpegChain(generatedChain, generatedSuffix, generatedPrefix);
            return;
        }

        currentFilters.InsertRange(libplaceboIndex, SplitFilterChain(generatedChain));
        string suffix = string.IsNullOrWhiteSpace(currentSuffix) ? generatedSuffix : currentSuffix;
        string prefix = string.IsNullOrWhiteSpace(generatedPrefix) ? currentPrefix : generatedPrefix;
        FFmpegFreeText = BuildVideoFilterArgs(string.Join(",", currentFilters), suffix, prefix);
    }

    private void AppendFFmpegLibplaceboChain(
        string generatedChain,
        string generatedSuffix,
        string generatedPrefix)
    {
        if (!TrySplitVideoFilterArgs(FFmpegFreeText, out string currentChain, out string currentSuffix, out string currentPrefix))
        {
            FFmpegFreeText = string.IsNullOrWhiteSpace(FFmpegFreeText)
                ? BuildVideoFilterArgs(generatedChain, generatedSuffix, generatedPrefix)
                : BuildVideoFilterArgs($"{FFmpegFreeText.Trim()},{generatedChain}", generatedSuffix, generatedPrefix);
            return;
        }

        List<string> filters = SplitFilterChain(currentChain);
        int libplaceboIndex = filters.FindIndex(IsLibplaceboFilter);
        if (libplaceboIndex < 0)
        {
            filters.Add(generatedChain);
        }
        else
        {
            string payload = string.Join(":", SplitFilterChain(generatedChain)
                .Where(IsLibplaceboFilter)
                .Select(GetLibplaceboPayload)
                .Where(payload => !string.IsNullOrWhiteSpace(payload)));

            if (!string.IsNullOrWhiteSpace(payload))
            {
                List<string> merged = [];
                for (int i = 0; i < filters.Count; i++)
                {
                    if (!IsLibplaceboFilter(filters[i]))
                    {
                        merged.Add(filters[i]);
                        continue;
                    }

                    if (i == libplaceboIndex)
                    {
                        string currentPayload = GetLibplaceboPayload(filters[i]);
                        merged.Add(string.IsNullOrWhiteSpace(currentPayload)
                            ? $"libplacebo={payload}"
                            : $"libplacebo={currentPayload}:{payload}");
                    }
                }
                filters = merged;
            }
        }

        string suffix = string.IsNullOrWhiteSpace(currentSuffix) ? generatedSuffix : currentSuffix;
        string prefix = string.IsNullOrWhiteSpace(generatedPrefix) ? currentPrefix : generatedPrefix;
        FFmpegFreeText = BuildVideoFilterArgs(string.Join(",", filters), suffix, prefix);
    }

    private void AppendFFmpegChain(
        string generatedChain,
        string generatedSuffix,
        string generatedPrefix)
    {
        if (!TrySplitVideoFilterArgs(FFmpegFreeText, out string currentChain, out string currentSuffix, out string currentPrefix))
        {
            FFmpegFreeText = string.IsNullOrWhiteSpace(FFmpegFreeText)
                ? BuildVideoFilterArgs(generatedChain, generatedSuffix, generatedPrefix)
                : BuildVideoFilterArgs($"{FFmpegFreeText.Trim()},{generatedChain}", generatedSuffix, generatedPrefix);
            return;
        }

        string suffix = string.IsNullOrWhiteSpace(currentSuffix) ? generatedSuffix : currentSuffix;
        string prefix = string.IsNullOrWhiteSpace(generatedPrefix) ? currentPrefix : generatedPrefix;
        FFmpegFreeText = BuildVideoFilterArgs($"{currentChain},{generatedChain}", suffix, prefix);
    }

    private static List<string> SplitFilterChain(string chain) =>
        [.. chain.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private static bool ContainsLibplaceboFilter(string chain) =>
        SplitFilterChain(chain).Any(IsLibplaceboFilter);

    private static bool IsLibplaceboFilter(string filter) =>
        filter.StartsWith("libplacebo", StringComparison.OrdinalIgnoreCase)
        && (filter.Length == "libplacebo".Length || filter["libplacebo".Length] == '=');

    private static string GetLibplaceboPayload(string filter)
    {
        int equalsIndex = filter.IndexOf('=');
        return equalsIndex < 0 ? string.Empty : filter[(equalsIndex + 1)..].Trim();
    }

    private static string BuildVideoFilterArgs(string chain, string suffix, string prefix)
    {
        string filterPart = $"-filter:v \"{chain}\"{suffix}".Trim();
        return string.IsNullOrWhiteSpace(prefix) ? filterPart : $"{prefix} {filterPart}".Trim();
    }

    private static bool TrySplitVideoFilterArgs(string? value, out string chain, out string suffix, out string prefix)
    {
        chain = string.Empty;
        suffix = string.Empty;
        prefix = string.Empty;
        if (string.IsNullOrWhiteSpace(value)) return false;

        int optionIndex = value.IndexOf("-filter:v", StringComparison.OrdinalIgnoreCase);
        string option = "-filter:v";
        if (optionIndex < 0)
        {
            optionIndex = value.IndexOf("-vf", StringComparison.OrdinalIgnoreCase);
            option = "-vf";
        }
        if (optionIndex < 0) return false;

        prefix = value[..optionIndex].Trim();

        int contentStart = optionIndex + option.Length;
        while (contentStart < value.Length && char.IsWhiteSpace(value[contentStart])) contentStart++;
        if (contentStart >= value.Length) return false;

        char quote = value[contentStart] is '"' or '\'' ? value[contentStart++] : '\0';
        int contentEnd = quote == '\0'
            ? value.IndexOf(' ', contentStart)
            : value.IndexOf(quote, contentStart);
        if (contentEnd < 0) contentEnd = value.Length;

        chain = value[contentStart..contentEnd].Trim();
        suffix = value[(contentEnd + (quote == '\0' ? 0 : 1))..];
        return !string.IsNullOrWhiteSpace(chain);
    }

    public string FFmpegConcatFileList => IsConcatMode
        ? ScriptTemplate.BuildConcatFfmpegFileList(GetDisplayConcatFilePaths())
        : string.Empty;
    #endregion

    #region UILang properties
    public static string WindowTitle => FilterScribeModalLangProvider.WindowTitle;

    public static string ScribeDescription => FilterScribeModalLangProvider.Current["SrcScribe.Description"];
    public static string EnvSettingsTitle => FilterScribeModalLangProvider.Current["SrcScribe.EnvSettingsTitle"];
    public static string PhaseRepairTitle => FilterScribeModalLangProvider.Current["SrcScribe.PhaseRepairTitle"];
    public static string PhaseStylizeTitle => FilterScribeModalLangProvider.Current["SrcScribe.PhaseStylizeTitle"];
    public static string PhaseOutputTitle => FilterScribeModalLangProvider.Current["SrcScribe.PhaseOutputTitle"];
    public static string DenoiseGroupTitle => FilterScribeModalLangProvider.Current["SrcScribe.DenoiseGroupTitle"];
    public static string DenoiseFrequencyDomainGroupTitle => FilterScribeModalLangProvider.Current["SrcScribe.DenoiseFrequencyDomainGroupTitle"];
    public static string ColorToneTitle => FilterScribeModalLangProvider.Current["SrcScribe.ColorToneTitle"];
    public static string TabAvs => LangProviderBase.AviSynth;
    public static string TabVpy => LangProviderBase.VapourSynth;
    public static string TabFFmpeg => LangProviderBase.FFmpeg;
    public static string ResizeTitle => FilterScribeModalLangProvider.Current["Resize"];
    public static string Downscale => FilterScribeModalLangProvider.Current["Downscale"];
    public string ResolutionModeLabel => IsResolutionUpscale
        ? LangProviderBase.MoveDownText
        : LangProviderBase.MoveUpText;
    public static string ResolutionLockAspectLabel => FilterScribeModalLangProvider.Current["SrcScribe.ResolutionLockAspect"];
    public static string NearestNeighborTitle => FilterScribeModalLangProvider.Current["SrcScribe.NearestNeighborTitle"];
    public static string MmpxTitle => FilterScribeModalLangProvider.Current["SrcScribe.MmpxTitle"];
    // The nearest-neighbor filter only ever upscales, so its checkbox label stays put instead of
    // flipping arrows like the resolution mode one.
    public string NearestNeighborModeLabel => LangProviderBase.MoveDownText;
    public static string FFmpegFreeTextHint => FilterScribeModalLangProvider.Current["SrcScribe.FFmpegFreeTextHint"];
    public static string SarRepairTitle => FilterScribeModalLangProvider.Current["SrcScribe.SarRepairTitle"];
    public static string DebandTitle => FilterScribeModalLangProvider.Current["SrcScribe.DebandTitle"];
    public static string FFmpegDebandTitle => FilterScribeModalLangProvider.Current["SrcScribe.FFmpegDebandTitle"];
    public static string RotateFlipTitle => FilterScribeModalLangProvider.Current["SrcScribe.RotateFlipTitle"];
    public static string Upscale => FilterScribeModalLangProvider.Current["Upscale"];
    public static string HorizontalFlipLabel => FilterScribeModalLangProvider.Current["SrcScribe.HorizontalFlipLabel"];
    public static string VerticalFlipLabel => FilterScribeModalLangProvider.Current["SrcScribe.VerticalFlipLabel"];
    public static string ColorSpaceConvertTitle => FilterScribeModalLangProvider.Current["SrcScribe.ColorSpaceConvertTitle"];
    public static string ChromaSubsamplingTitle => FilterScribeModalLangProvider.Current["SrcScribe.ChromaSubsamplingTitle"];
    public static string DenoiseTitle => FilterScribeModalLangProvider.Current["SrcScribe.DenoiseTitle"];
    public static string ScaleHint => FilterScribeModalLangProvider.Current["SrcScribe.ScaleHint"];
    public static string SubtitleBurnTitle => FilterScribeModalLangProvider.Current["SrcScribe.SubtitleBurnTitle"];
    public static string MultiFilterAssemblyTitle => FilterScribeModalLangProvider.Current["SrcScribe.MultiFilterAssemblyTitle"];
    public static string CropTitle => FilterScribeModalLangProvider.Current["SrcScribe.CropTitle"];
    #endregion

    public ButtonGroupVM FinishScribeButtons { get; private set; } = null!;
    public ActionCmd InsertSelectedFilterCommand { get; }
    public ActionCmd InsertFFmpegFlipFilterCommand { get; }
    public ActionCmd ClearFiltersCommand { get; }
    public ActionCmd OpenInIdeCommand { get; }
    private bool CanOpenVpyPreview => !LsmashIndexRunner.IsRunning && GetPreviewSourcePaths().Length > 0;
    private bool CanOpenAvsPreview => !LsmashIndexRunner.IsRunning
        && GetFrameServerToolPaths(FrameServerKind.AviSynth).Length > 0
        && GetPreviewSourcePaths().Length > 0;
    private bool CanOpenFfmpegPreview => !LsmashIndexRunner.IsRunning
        && GetFrameServerToolPaths(FrameServerKind.FFmpeg).Length > 0
        && GetPreviewSourcePaths().Length > 0;

    /// <summary>One previewer per frame server kind, so switching tabs back shows that tab's images.</summary>
    private readonly Dictionary<FrameServerKind, FrameServerPreviewerVM> _previewVms = [];

    /// <summary>
    /// Frame range and frame position of the frame slider, shared by every previewer above: all three
    /// frame servers serve the same source, so the tab switch keeps the frame that was picked.
    /// </summary>
    public PreviewFramePositionVM PreviewFramePosition { get; } = new();

    /// <summary>View model of the frame server preview column on the right of this window.</summary>
    private FrameServerPreviewerVM? _previewVM;
    public FrameServerPreviewerVM? PreviewVM
    {
        get => _previewVM;
        private set
        {
            if (ReferenceEquals(_previewVM, value)) return;
            _previewVM = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// The preview panel of one frame server kind, created on demand and kept for the whole window
    /// lifetime. It asks this view model for a fresh frame server on every preview, because the
    /// filter text may have changed since the last one.
    /// </summary>
    private FrameServerPreviewerVM PreviewerFor(FrameServerKind kind)
    {
        if (_previewVms.TryGetValue(kind, out FrameServerPreviewerVM? cached)) return cached;

        FrameServerPreviewerVM previewer = new(
            _modalNavS,
            kind,
            () => BuildPreviewRequest(kind, ResolvePreviewToolPath(kind)),
            () => CanPreviewKind(kind),
            () => _getTotalFrames?.Invoke() ?? 0,
            PreviewFramePosition);

        _previewVms[kind] = previewer;
        return previewer;
    }

    private bool CanPreviewKind(FrameServerKind kind) => kind switch
    {
        FrameServerKind.VapourSynth => CanOpenVpyPreview,
        FrameServerKind.FFmpeg => CanOpenFfmpegPreview,
        _ => CanOpenAvsPreview,
    };

    /// <summary>
    /// Called whenever the preview's prerequisites changed (window open, tab switch, language
    /// change, indexing state): re-checks the preview command and the source frame count the
    /// frame slider shows before the first preview.
    /// </summary>
    private void RefreshPreviewCommandStates()
    {
        foreach (FrameServerPreviewerVM previewer in _previewVms.Values)
        {
            previewer.RefreshFrameRange();
            previewer.RefreshCommandStates();
        }
    }

    public FilterScribeVM(
        ModalNavS modalNavS,
        Action closeAction,
        Func<string> getsrcPath,
        ToolItemCardVM avsItem,
        ToolItemCardVM vpyItem,
        Func<SrcFileKind?> getPreferredScriptSrcKind,
        Func<string?> getSelectedUpstreamExeName,
        Action<ToolItemCardVM, SrcFileKind, string> afterImport,
        Action<string?> applyFFmpegFilterArgs,
        Func<bool> hasSourceValidationError,
        Func<bool> hasSarRepairWarning,
        string? sourceFfprobeJson = null,
        Func<SrcRevisionRequest, string?>? reviseSource = null,
        Func<bool>? isQueueRoute = null,
        Func<string[]>? getQueueFilePaths = null,
        Func<bool>? isConcatRoute = null,
        Func<string[]>? getConcatFilePaths = null,
        Func<bool>? isRepartRoute = null,
        Action<string?, string?>? applyScriptFilters = null,
        Func<string?>? getVspipePath = null,
        Func<string?>? getVspipeY4mArg = null,
        Func<long>? getTotalFrames = null,
        Func<string?>? getAvs2yuvPath = null,
        Func<string?>? getAvs2pipemodPath = null,
        Func<string?>? getFfmpegPath = null,
        Func<string?>? getFFmpegFilterText = null,
        Func<string?>? getTextEditorPath = null)
    {
        _modalNavS = modalNavS;
        _closeAction = closeAction;
        CloseCmd = new CloseModalCmd(closeAction);
        _getsrcPath = getsrcPath;
        _avsItem = avsItem;
        _vpyItem = vpyItem;
        _getPreferredScriptSrcKind = getPreferredScriptSrcKind;
        _getSelectedUpstreamExeName = getSelectedUpstreamExeName;
        _afterImport = afterImport;
        _applyFFmpegFilterArgs = applyFFmpegFilterArgs;
        _sourceReviser = reviseSource ?? (_ => null);
        _hasSourceValidationError = hasSourceValidationError;
        _hasSarRepairWarning = hasSarRepairWarning;
        _isQueueRoute = isQueueRoute;
        _getQueueFilePaths = getQueueFilePaths;
        _isConcatRoute = isConcatRoute;
        _getConcatFilePaths = getConcatFilePaths;
        _isRepartRoute = isRepartRoute;
        _applyScriptFilters = applyScriptFilters;
        _getVspipePath = getVspipePath;
        _getVspipeY4mArg = getVspipeY4mArg;
        _getTotalFrames = getTotalFrames;
        _getAvs2yuvPath = getAvs2yuvPath;
        _getAvs2pipemodPath = getAvs2pipemodPath;
        _getFfmpegPath = getFfmpegPath;
        _getTextEditorPath = getTextEditorPath;
        _sourceFfprobeJson = sourceFfprobeJson;
        // The FFmpeg free text is session level: reopening the window restores what was applied
        // last time, so the preview and the Inspect command cannot drift apart from the box.
        _ffmpegFreeText = getFFmpegFilterText?.Invoke() ?? string.Empty;
        _baseAvsPrefix = FilterScribeModalLangProvider.Current["SrcScribe.AvsPrefix"];
        _baseVpyPrefix = FilterScribeModalLangProvider.Current["SrcScribe.VpyPrefix"];
        _hasSourceAnalysis = !string.IsNullOrWhiteSpace(sourceFfprobeJson);
        _cropRefreshTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(40)
        };
        _cropRefreshTimer.Tick += (_, _) => FlushPendingCropRefresh();
        BuildColorSpaceSettingsListing();
        BuildVSZipCLSettingsListing();
        BuildNlmVulkanSettingsListing();
        BuildFreeRotateSettingsListing();
        // ColorBalance_x64.dll curve_mode picker: display labels, Tag carries the raw plugin value.
        AvsColorBalanceCurveDropdown.Items.Add(new DropdownItemM(Lang["SrcScribe.AvsColorBalanceCurveGimp"]) { Tag = "gimp" });
        AvsColorBalanceCurveDropdown.Items.Add(new DropdownItemM(Lang["SrcScribe.AvsColorBalanceCurveCinepaint"]) { Tag = "cinepaint" });
        AvsColorBalanceCurveDropdown.SelectedItem = AvsColorBalanceCurveDropdown.Items[0];
        AvsColorBalanceCurveDropdown.SelectionChangedCommand = new ActionCmd(_ => NotifyAvsColorBalanceFilterProperties());
        InsertSelectedFilterCommand = new ActionCmd(filter => AppendSelectedFilter(filter as string), CanInsertFilter);
        InsertFFmpegFlipFilterCommand = new ActionCmd(filter => AppendFFmpegNativeFilter(filter as string), CanInsertFilter);
        _curvesRows = [.. Enumerable.Range(0, _curvesModel.MaxPoints - 2).Select(_ => new CurvePointRow(null))];
        _curvesModel.Changed += (_, _) => OnCurvesModelChanged();
        SyncCurvesRows();
        ClearFiltersCommand = new ActionCmd(_ => ClearFilters(), _ => CanClearFilters);
        OpenInIdeCommand = new ActionCmd(_ => _ = OpenUserInputInIdeEditorAsync(), _ => CanOpenInIde);
        ParseColorSpaceInfo(sourceFfprobeJson);
        ParseSourceResolution(sourceFfprobeJson);
        ParseFrameRateInfo(sourceFfprobeJson);
        BuildButtonGroups();
        _selectedTabIndex = GetInitialTabIndex(_getSelectedUpstreamExeName());
        // Called explicitly: assigning 0 through the property would not raise the change notification
        NotifyTabDependentProperties();
        UILangProvider.CurrentChanged += OnLanguageChanged;
        LsmashIndexRunner.RunningStateChanged += OnLsmashIndexingStateChanged;
    }

    private static int GetInitialTabIndex(string? upstreamExeName) => upstreamExeName?.ToLowerInvariant() switch
    {
        "ffmpeg.exe" => 2,
        "vspipe.exe" => 1,
        "avs2yuv.exe" or "avs2pipemod.exe" => 0,
        _ => 0
    };

    #region Concat Source Queries
    private string[] GetCurrentConcatFilePaths() =>
        IsConcatMode ? _getConcatFilePaths?.Invoke() ?? [] : [];

    private string[] GetDisplayConcatFilePaths()
    {
        string[] paths = GetCurrentConcatFilePaths();
        string[] displayPaths = new string[paths.Length];
        for (int i = 0; i < paths.Length; i++)
            displayPaths[i] = ShortenDisplayPath(paths[i]);
        return displayPaths;
    }

    private static string ShortenDisplayPath(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Length <= DisplayConcatPathMaxLength)
            return path;

        const string prefix = "...";
        int tailLength = DisplayConcatPathMaxLength - prefix.Length;
        return string.Concat(prefix, path.AsSpan(path.Length - tailLength, tailLength));
    }
    #endregion

    private void ParseColorSpaceInfo(string? sourceFfprobeJson)
    {
        _sourceBitDepth = FFProbeSrcVal.ReadBitDepthFromJson(sourceFfprobeJson);
        _sourceColorRange = FFProbeHdrInfoReader.Read(sourceFfprobeJson ?? string.Empty).ColorRange;
        _colorSpaceAnalysis = ColorSpaceConverter.Analyze(sourceFfprobeJson);
        _sourceFormat = PixelFormatDescriptor.Create(_colorSpaceAnalysis.PixelFormat);
        _sourceIsProgressive = string.IsNullOrWhiteSpace(sourceFfprobeJson) || FFProbeSrcVal.Analyze(sourceFfprobeJson).IsProgressive;
        if (!FFProbePixelFormatRules.SupportsUnsharpChroma(_sourceFormat))
            _unsharpChromaEnabled = false;
        if (!FFProbePixelFormatRules.HasAlphaPlane(_sourceFormat))
            _unsharpAlphaEnabled = false;
        OnPropertyChanged(nameof(AviSynthTweakFilter));
        OnPropertyChanged(nameof(ClaheFilter));
        OnPropertyChanged(nameof(ClaheFilterDisplay));
        OnPropertyChanged(nameof(ClaheLimitText));
        OnPropertyChanged(nameof(ClaheLimitTickLabels));
        OnPropertyChanged(nameof(ClaheHint));
        OnPropertyChanged(nameof(IsClaheLimitMapToBitDepthEnabled));
        NotifyLevelsRangePlanesAvailability();
        OnPropertyChanged(nameof(IsColorSpacePeakNitsVisible));
        OnPropertyChanged(nameof(ColorSpaceSourceHint));
        OnPropertyChanged(nameof(IsLowToHighColorFilterVisible));
        OnPropertyChanged(nameof(IsHighToLowColorFilterVisible));
        OnPropertyChanged(nameof(IsHdrToSdrColorFilterVisible));
        OnPropertyChanged(nameof(IsHighHdrToLowSdrColorFilterVisible));
        OnPropertyChanged(nameof(IsHlgToSdrColorFilterVisible));
        OnPropertyChanged(nameof(IsDoviSdrTo709ColorFilterVisible));
        OnPropertyChanged(nameof(IsDoviHdrToSdrColorFilterVisible));
        OnPropertyChanged(nameof(FFmpegLowToHighColorFilter));
        OnPropertyChanged(nameof(FFmpegLowToHighColorFilterDisplay));
        OnPropertyChanged(nameof(FFmpegHighToLowColorFilter));
        OnPropertyChanged(nameof(FFmpegHighToLowColorFilterDisplay));
        OnPropertyChanged(nameof(FFmpegHdrToSdrColorFilter));
        OnPropertyChanged(nameof(FFmpegHdrToSdrColorFilterDisplay));
        OnPropertyChanged(nameof(FFmpegHighHdrToLowSdrColorFilter));
        OnPropertyChanged(nameof(FFmpegHighHdrToLowSdrColorFilterDisplay));
        OnPropertyChanged(nameof(AviSynthChroma422Filter));
        OnPropertyChanged(nameof(AviSynthChroma420Filter));
        OnPropertyChanged(nameof(VapourSynthChroma422Filter));
        OnPropertyChanged(nameof(VapourSynthChroma420Filter));
        OnPropertyChanged(nameof(FFmpegChroma422Filter));
        OnPropertyChanged(nameof(FFmpegChroma420Filter));
        OnPropertyChanged(nameof(AviSynthChroma422FilterDisplay));
        OnPropertyChanged(nameof(AviSynthChroma420FilterDisplay));
        OnPropertyChanged(nameof(VapourSynthChroma422FilterDisplay));
        OnPropertyChanged(nameof(VapourSynthChroma420FilterDisplay));
        OnPropertyChanged(nameof(FFmpegChroma422FilterDisplay));
        OnPropertyChanged(nameof(FFmpegChroma420FilterDisplay));
        OnPropertyChanged(nameof(CanInsertAviSynthChroma422Filter));
        OnPropertyChanged(nameof(CanInsertAviSynthChroma420Filter));
        OnPropertyChanged(nameof(CanInsertVapourSynthChroma422Filter));
        OnPropertyChanged(nameof(CanInsertVapourSynthChroma420Filter));
        OnPropertyChanged(nameof(CanInsertFFmpegChroma422Filter));
        OnPropertyChanged(nameof(CanInsertFFmpegChroma420Filter));
        OnPropertyChanged(nameof(CanInsertFFmpegLowToHighColorFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegHighToLowColorFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegHdrToSdrColorFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegHighHdrToLowSdrColorFilter));
        OnPropertyChanged(nameof(FFmpegFpsColorScaleFilter));
        OnPropertyChanged(nameof(FFmpegFullChainFilter));
        OnPropertyChanged(nameof(FFmpegHqdn3dFullChainFilter));
        OnPropertyChanged(nameof(AvsPrefix));
        NotifyVSZipCLFilter(nameof(VSZipCLDebandFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLNLMeansFilter));
        NotifyVSZipCLFilter(nameof(VSZipCLGaussBlurFilter));
        OnPropertyChanged(nameof(IsRgbToYuvConversionApplicable));
        OnPropertyChanged(nameof(VSZipCLHasFmtconv));
        OnPropertyChanged(nameof(VSZipCLFmtconvHint));
        OnPropertyChanged(nameof(VSZipCLHasRgbSource));
        OnPropertyChanged(nameof(VSZipCLRgbHint));
        RefreshVSZipCLSourceDependentProperties();
        RefreshTAAmbkSourceDependentProperties();
        OnPropertyChanged(nameof(CanInsertVSZipCLFilter));
        NotifyCasPlanesAvailability();
        NotifyLevelsGammaPlanesAvailability();
        OnPropertyChanged(nameof(VpyPrefix));
        NotifyUnsharpFilterProperties();
        RecomputeCrop();
    }

    private void BuildColorSpaceSettingsListing()
    {
        TextBox textBox = new()
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        textBox.PreviewTextInput += PeakNitsPreviewTextInput;
        DataObject.AddPastingHandler(textBox, PeakNitsPasting);
        textBox.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(ColorSpacePeakNits))
            {
                Source = this,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        SettingsListing.Add(new AppConfItem
        {
            Text = "HDR peak",
            Content = textBox
        });
    }

    private void BuildVSZipCLSettingsListing()
    {
        TextBox textBox = new()
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        textBox.PreviewTextInput += VSZipCLDeviceIdPreviewTextInput;
        DataObject.AddPastingHandler(textBox, VSZipCLDeviceIdPasting);
        textBox.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(VSZipCLDeviceId))
            {
                Source = this,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        VSZipCLSettingsListing.Add(new AppConfItem
        {
            Text = "OpenCL Device ID",
            Content = textBox
        });
    }

    private void BuildFreeRotateSettingsListing()
    {
        HexColorTextBox fillColorBox = new()
        {
            MinWidth = 150,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        fillColorBox.SetBinding(
            HexColorTextBox.TextProperty,
            new Binding(nameof(FreeRotateFillColor))
            {
                Source = this,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        AppConfItem item = new()
        {
            Text = FreeRotateFillColorLabel,
            Content = fillColorBox
        };
        item.SetBinding(
            AppConfItem.TextProperty,
            new Binding(nameof(FreeRotateFillColorLabel)) { Source = this });
        FreeRotateSettingsListing.Add(item);
    }

    private void BuildNlmVulkanSettingsListing()
    {
        TextBox vramBox = new()
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        vramBox.PreviewTextInput += NlmIntegerPreviewTextInput;
        DataObject.AddPastingHandler(vramBox, NlmIntegerPasting);
        vramBox.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(NlmVramGb))
            {
                Source = this,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        NlmSettingsListing.Add(new AppConfItem
        {
            Text = NlmVramLabel,
            Content = vramBox
        });

        TextBox deviceBox = new()
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        deviceBox.PreviewTextInput += NlmIntegerPreviewTextInput;
        DataObject.AddPastingHandler(deviceBox, NlmIntegerPasting);
        deviceBox.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(NlmVkDeviceId))
            {
                Source = this,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        NlmSettingsListing.Add(new AppConfItem
        {
            Text = NlmVkDeviceIdLabel,
            Content = deviceBox
        });
    }

    private static void NlmIntegerPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        e.Handled = !IsValidVSZipCLDeviceIdText(textBox, e.Text);
    }

    private static void NlmIntegerPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        string? pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.DataObject.GetData(DataFormats.Text) as string;
        if (pastedText is null || !IsValidVSZipCLDeviceIdText(textBox, pastedText))
            e.CancelCommand();
    }

    private static void PeakNitsPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        e.Handled = !IsValidPeakNitsText(textBox, e.Text);
    }

    private static void PeakNitsPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        string? pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.DataObject.GetData(DataFormats.Text) as string;
        if (pastedText is null || !IsValidPeakNitsText(textBox, pastedText))
            e.CancelCommand();
    }

    private static bool IsValidPeakNitsText(TextBox textBox, string insertedText)
    {
        if (insertedText.Any(character => !char.IsDigit(character) && character != '.'))
            return false;

        string proposedText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength)
            .Insert(textBox.SelectionStart, insertedText);
        return proposedText.Count(character => character == '.') <= 1;
    }

    private static void VSZipCLDeviceIdPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        e.Handled = !IsValidVSZipCLDeviceIdText(textBox, e.Text);
    }

    private static void VSZipCLDeviceIdPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        string? pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.DataObject.GetData(DataFormats.Text) as string;
        if (pastedText is null || !IsValidVSZipCLDeviceIdText(textBox, pastedText))
            e.CancelCommand();
    }

    private static bool IsValidVSZipCLDeviceIdText(TextBox textBox, string insertedText)
    {
        if (insertedText.Any(character => !char.IsDigit(character)))
            return false;

        string proposedText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength)
            .Insert(textBox.SelectionStart, insertedText);
        return proposedText.Length > 0 && proposedText.All(char.IsDigit);
    }

    public void RefreshGeneratedFFmpegFilters()
    {
        FlushPendingCropRefresh();
        OnPropertyChanged(nameof(FFmpegSarRepairFilter));
        OnPropertyChanged(nameof(FFmpegSarRepairFilterDisplay));
        OnPropertyChanged(nameof(FFmpegDebandFilter));
        OnPropertyChanged(nameof(FFmpegDebandFilterDisplay));
        OnPropertyChanged(nameof(FFmpegRotateFilter));
        OnPropertyChanged(nameof(FFmpegRotateFilterDisplay));
        OnPropertyChanged(nameof(FFmpegUpscaleFilter));
        OnPropertyChanged(nameof(FFmpegUpscaleFilterDisplay));
        OnPropertyChanged(nameof(FFmpegFlipFilter));
        OnPropertyChanged(nameof(FFmpegFlipFilterDisplay));
        OnPropertyChanged(nameof(FFmpegFpsScaleFilter));
        OnPropertyChanged(nameof(FFmpegFpsColorScaleFilter));
        OnPropertyChanged(nameof(FFmpegFullChainFilter));
        OnPropertyChanged(nameof(FFmpegHqdn3dDenoiseFilter));
        OnPropertyChanged(nameof(FFmpegHqdn3dDenoiseFilterDisplay));
        OnPropertyChanged(nameof(FFmpegHqdn3dFullChainFilter));
        OnPropertyChanged(nameof(SelectedDenoiseFilter));
        OnPropertyChanged(nameof(SelectedDenoiseFilterDisplay));
        OnPropertyChanged(nameof(FFmpegCropFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegFpsFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegSarRepairFilter));
        OnPropertyChanged(nameof(CanInsertFFmpegResizeFilter));
        NotifyNlmVulkanProperties();
    }

    private void ParseSourceResolution(string? sourceFfprobeJson)
    {
        _sourceAspectRatio = FFProbeAspectRatioResolver.Resolve(sourceFfprobeJson);
        var resolution = FFProbeSrcResolution.Read(sourceFfprobeJson);
        if (resolution.HasValue)
        {
            SourceWidth = resolution.Value.width;
            SourceHeight = resolution.Value.height;
        }
        RecomputeCrop();
        OnPropertyChanged(nameof(AviSynthAssRenderFilter));
        NotifyNlmVulkanProperties();
        RefreshTAAmbkSourceDependentProperties();
    }

    private void ParseFrameRateInfo(string? sourceFfprobeJson)
    {
        var info = FrameRate.GetVariableFrameRateInfo(sourceFfprobeJson);
        if (!info.HasValue) return;

        _isFrameRateVariable = info.Value.isVariable;
        if (_isFrameRateVariable)
        {
            _frameRateNum = info.Value.num;
            _frameRateDen = info.Value.den;
        }

        OnPropertyChanged(nameof(IsFrameRateVariable));
        OnPropertyChanged(nameof(IsFrameRateApplicable));
        OnPropertyChanged(nameof(FrameRateNum));
        OnPropertyChanged(nameof(FrameRateDen));
        OnPropertyChanged(nameof(FFmpegFpsFilter));
        OnPropertyChanged(nameof(FFmpegFpsFilterDisplay));
        OnPropertyChanged(nameof(FFmpegFpsScaleFilter));
        OnPropertyChanged(nameof(FFmpegFpsColorScaleFilter));
        OnPropertyChanged(nameof(FFmpegFullChainFilter));
        OnPropertyChanged(nameof(FFmpegHqdn3dFullChainFilter));
    }

    private void BuildButtonGroups()
    {
        FinishScribeButtons = ButtonGroupVM.CreateThreeButton(
            FilterScribeModalLangProvider.Current["SrcScribe.Cancel"],
            FilterScribeModalLangProvider.Current["SrcScribe.Confirm1"],
            FilterScribeModalLangProvider.Current["SrcScribe.Confirm2"],
            CloseCmd,
            new ActionCmd(_ => ApplyFFmpegFilterArgsOnly()),
            new ActionCmd(_ => SaveAndImportAll()));

        UpdateFinishButtonState();
    }

    public void SetSourceAnalysisState(bool hasSourceAnalysis)
    {
        if (!SetProperty(ref _hasSourceAnalysis, hasSourceAnalysis)) return;

        if (!hasSourceAnalysis)
        {
            _unsharpChromaEnabled = false;
            _unsharpAlphaEnabled = false;
        }
        NotifyUnsharpFilterProperties();
        RefreshTAAmbkSourceDependentProperties();
        UpdateFinishButtonState();
    }

    private void UpdateFinishButtonState()
    {
        if (FinishScribeButtons == null) return;

        FinishScribeButtons.B3_2IsEnabled = _hasSourceAnalysis;
        FinishScribeButtons.B3_3IsEnabled = _hasSourceAnalysis;
    }

    private void ExecuteQueueSaveAndImport()
    {
        string[] srcPaths = _getQueueFilePaths?.Invoke() ?? [];
        if (srcPaths.Length == 0 || string.IsNullOrWhiteSpace(srcPaths[0])) return;

        OpenFolderDialog dialog = new()
        {
            Title = FilterScribeModalLangProvider.SavingScriptWindowTitle
        };

        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return;

        string directory = dialog.FolderName;
        int avsFpsnum = _avsEnableFpsParams ? _frameRateNum : 0;
        int avsFpsden = _avsEnableFpsParams ? _frameRateDen : 0;
        int vpyFpsnum = _vpyEnableFpsParams ? _frameRateNum : 0;
        int vpyFpsden = _vpyEnableFpsParams ? _frameRateDen : 0;
        List<string> savedPaths = [];

        try
        {
            foreach (string srcPath in srcPaths)
            {
                string baseName = Path.GetFileNameWithoutExtension(srcPath);
                string avsPath = Path.Combine(directory, baseName + ".avs");
                string vpyPath = Path.Combine(directory, baseName + ".vpy");

                File.WriteAllText(avsPath, ScriptTemplate.BuildAvsExportScript(
                    srcPath, AvsPrefix2, AvsSuffix, AvsUserInput, avsFpsnum, avsFpsden,
                    sourceFormat: AvsSourceFormat));
                File.WriteAllText(vpyPath, ScriptTemplate.BuildVpyExportScript(
                    srcPath, VpyPrefix2, VpySuffix, VpyUserInput, vpyFpsnum, vpyFpsden,
                    sourceFormat: VpySourceFormat));
                savedPaths.Add(avsPath);
                savedPaths.Add(vpyPath);
            }
        }
        catch (Exception ex)
        {
            ShowSaveError(ex);
            return;
        }

        // Extract saved script file names for card display and hover tooltip
        string[] avsFileNames = [.. savedPaths.Where(path => path
            .EndsWith(".avs", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)];
        string[] vpyFileNames = [.. savedPaths.Where(path => path
            .EndsWith(".vpy", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)];

        _avsItem.P2TextData = directory;
        _avsItem.P1TextData = BrowseCmdBase.FormatQueueP1Text(avsFileNames);
        _avsItem.P1TooltipText = BrowseCmdBase.FormatQueueP1TooltipText(avsFileNames);
        _vpyItem.P2TextData = directory;
        _vpyItem.P1TextData = BrowseCmdBase.FormatQueueP1Text(vpyFileNames);
        _vpyItem.P1TooltipText = BrowseCmdBase.FormatQueueP1TooltipText(vpyFileNames);

        SelectPreferredScriptItem();

        new OpenSuccModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.WindowTitle,
            string.Format(UILangProvider.Current["ScriptGen.ScriptsSaved"],
            string.Join(Environment.NewLine, savedPaths))).Execute(null);
        _closeAction();
    }

    private void SaveAndImportAll()
    {
        if (!IsRepartMode && !ShowSourceReviserModal()) return;

        ApplyFFmpegFilterArgs();

        if (IsRepartMode)
            _applyScriptFilters?.Invoke(AvsUserInput, VpyUserInput);

        if (_isQueueRoute?.Invoke() == true)
        {
            ExecuteQueueSaveAndImport();
            return;
        }

        if (IsConcatMode)
        {
            ExecuteConcatSaveAndImport();
            return;
        }

        string srcPath = _getsrcPath();
        string avsScript = ScriptTemplate.BuildAvsExportScript(
            srcPath, AvsPrefix2, AvsSuffix, AvsUserInput,
            _avsEnableFpsParams ? _frameRateNum : 0, _avsEnableFpsParams ? _frameRateDen : 0,
            sourceFormat: AvsSourceFormat);
        string vpyScript = ScriptTemplate.BuildVpyExportScript(
            srcPath, VpyPrefix2, VpySuffix, VpyUserInput,
            _vpyEnableFpsParams ? _frameRateNum : 0, _vpyEnableFpsParams ? _frameRateDen : 0,
            VpySourceFormat);

        SaveFileDialog dialog = new()
        {
            Title = FilterScribeModalLangProvider.SavingScriptWindowTitle,
            Filter = FilterScribeModalLangProvider.Current["SrcScribe.FilterAvs"],
            FileName = FilterScribeScriptPersistence.GetScriptFileName(srcPath, ".avs")
        };

        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return;

        string avsPath = dialog.FileName;
        string directory = Path.GetDirectoryName(avsPath) ?? ".";
        string vpyPath = Path.Combine(directory, Path.GetFileNameWithoutExtension(avsPath) + ".vpy");

        if (!FilterScribeScriptPersistence.TryWriteScripts(avsPath, avsScript, vpyPath, vpyScript, ShowSaveError)) return;

        SrcFileKind? preferredKind = _getPreferredScriptSrcKind();
        if (preferredKind == SrcFileKind.AviSynthScript)
        {
            ImportScript(_avsItem, SrcFileKind.AviSynthScript, avsPath);
        }
        else if (preferredKind == SrcFileKind.VapourSynthScript)
        {
            ImportScript(_vpyItem, SrcFileKind.VapourSynthScript, vpyPath);
        }
        else
        {
            ImportScript(_avsItem, SrcFileKind.AviSynthScript, avsPath);
            ImportScript(_vpyItem, SrcFileKind.VapourSynthScript, vpyPath);
        }

        SelectPreferredScriptItem();
        new OpenSuccModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.WindowTitle,
            string.Format(UILangProvider.Current["ScriptGen.ScriptsSaved"], $"{avsPath}\n{vpyPath}")).Execute(null);
        _closeAction();
    }

    private void ExecuteConcatSaveAndImport()
    {
        string[] concatPaths = GetCurrentConcatFilePaths();
        if (!EnsureConcatSourceCount(concatPaths)) return;

        int avsFpsnum = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateNum : 0;
        int avsFpsden = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateDen : 0;
        int vpyFpsnum = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateNum : 0;
        int vpyFpsden = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateDen : 0;
        string avsScript = ScriptTemplate.BuildConcatAvsExportScript(
            concatPaths,
            AvsPrefix2,
            AvsSuffix,
            AvsUserInput,
            avsFpsnum,
            avsFpsden,
            sourceFormat: AvsSourceFormat);
        string vpyScript = ScriptTemplate.BuildConcatVpyExportScript(
            concatPaths,
            VpyPrefix2,
            VpySuffix,
            VpyUserInput,
            vpyFpsnum,
            vpyFpsden,
            sourceFormat: VpySourceFormat);

        SaveFileDialog dialog = new()
        {
            Title = FilterScribeModalLangProvider.SavingScriptWindowTitle,
            Filter = FilterScribeModalLangProvider.Current["SrcScribe.FilterAvs"],
            FileName = BrowseSrcQueueCmd.FormatConcatFileName(concatPaths) + "_concat.avs"
        };

        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return;

        string avsPath = dialog.FileName;
        string directory = Path.GetDirectoryName(avsPath) ?? ".";
        string vpyPath = Path.Combine(directory, Path.GetFileNameWithoutExtension(avsPath) + ".vpy");

        if (!FilterScribeScriptPersistence.TryWriteScripts(avsPath, avsScript, vpyPath, vpyScript, ShowSaveError)) return;

        SrcFileKind? preferredKind = _getPreferredScriptSrcKind();
        if (preferredKind == SrcFileKind.AviSynthScript)
        {
            ImportScript(_avsItem, SrcFileKind.AviSynthScript, avsPath);
        }
        else if (preferredKind == SrcFileKind.VapourSynthScript)
        {
            ImportScript(_vpyItem, SrcFileKind.VapourSynthScript, vpyPath);
        }
        else
        {
            ImportScript(_avsItem, SrcFileKind.AviSynthScript, avsPath);
            ImportScript(_vpyItem, SrcFileKind.VapourSynthScript, vpyPath);
        }

        SelectPreferredScriptItem();
        new OpenSuccModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.WindowTitle,
            string.Format(UILangProvider.Current["ScriptGen.ScriptsSaved"], $"{avsPath}\n{vpyPath}")).Execute(null);
        _closeAction();
    }

    private bool EnsureConcatSourceCount(string[] concatPaths)
    {
        if (concatPaths.Length > 1) return true;

        new OpenErrModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.Current["SrcScribe.ConcatNeedMultipleSourcesTitle"],
            FilterScribeModalLangProvider.Current["SrcScribe.ConcatNeedMultipleSources"]).Execute(null);
        return false;
    }

    private void ApplyFFmpegFilterArgsOnly()
    {
        if (!IsRepartMode && !ShowSourceReviserModal()) return;

        ApplyFFmpegFilterArgs();
        _closeAction();
    }

    private void ApplyFFmpegFilterArgs()
    {
        FlushPendingCropRefresh();
        _applyFFmpegFilterArgs(FFmpegFreeText.Trim());
    }

    private bool ShowSourceReviserModal()
    {
        var (suggestedWidth, suggestedHeight) = GetSuggestedOutputResolution();
        return ShowSourceReviserModal(suggestedWidth, suggestedHeight);
    }

    private bool ShowSourceReviserModal(int suggestedWidth, int suggestedHeight)
    {
        SrcReviserModal window = new();
        (int freeRotateWidth, int freeRotateHeight) = GetFreeRotateResolution();
        SrcReviserVM vm = new(
            _modalNavS,
            window.Close,
            result => window.DialogResult = result,
            _sourceReviser,
            SourceWidth,
            SourceHeight,
            suggestedWidth,
            suggestedHeight,
            HasCropFilter ? CropWidth : 0,
            HasCropFilter ? CropHeight : 0,
            HasUpscaleOutput ? UpscaleTargetWidth : 0,
            HasUpscaleOutput ? UpscaleTargetHeight : 0,
            RotateMode % 2 == 1,
            freeRotateWidth,
            freeRotateHeight);

        window.DataContext = vm;
        window.Owner = Application.Current.Windows
            .OfType<FilterScribeModal>()
            .FirstOrDefault(w => ReferenceEquals(w.DataContext, this))
            ?? Application.Current.MainWindow;
        window.Closed += (_, _) => _modalNavS.Close();
        _modalNavS.CurrentModalVM = vm;

        bool confirmed = window.ShowDialog() == true;
        if (confirmed)
        {
            SourceWidth = vm.ResolutionWidth;
            SourceHeight = vm.ResolutionHeight;
        }
        return confirmed;
    }

    private (int width, int height) GetSuggestedOutputResolution()
    {
        if (HasScaleFilter && TargetWidth > 0 && TargetHeight > 0)
            return (TargetWidth, TargetHeight);

        return HasSource ? (SourceWidth, SourceHeight) : (0, 0);
    }

    /// <summary>
    /// Resolution the free rotate filter yields for the source reviser: the padded bounding
    /// box when auto pad is on, otherwise the unchanged source size. (0, 0) when no angle
    /// is set, so the reviser row stays disabled.
    /// </summary>
    private (int Width, int Height) GetFreeRotateResolution()
    {
        if (FreeRotateAngleHundredths == 0) return (0, 0);
        if (!_freeRotateAutoPad || !HasSource) return (SourceWidth, SourceHeight);

        return RotateGeometryM.ComputeFreeRotatePaddedSize(
            SourceWidth, SourceHeight, FreeRotateAngleHundredths);
    }



    private void ImportScript(ToolItemCardVM item, SrcFileKind kind, string path)
    {
        item.P2TextData = path;
        item.P1TextData = SrcFilePicker.GetPrimaryText(kind, path);
        _afterImport(item, kind, path);
    }

    private void SelectPreferredScriptItem()
    {
        SrcFileKind? preferredKind = _getPreferredScriptSrcKind();
        if (preferredKind == null) return;

        ToolItemCardVM target = preferredKind == SrcFileKind.AviSynthScript ? _avsItem : _vpyItem;
        if (target == _avsItem)
            _vpyItem.IsSelected = false;
        else
            _avsItem.IsSelected = false;

        if (target.IsEnabled && !string.IsNullOrWhiteSpace(target.P2TextData)) target.IsSelected = true;
    }

    private void ShowSaveError(Exception ex)
    {
        new OpenErrModalCmd(
            _modalNavS,
            FilterScribeModalLangProvider.WindowTitle,
            string.Format(FilterScribeModalLangProvider.Current["SrcScribe.FailedToSave"], ex.Message)).Execute(null);
    }


    #region Shared preview panel
    /// <summary>
    /// Frame size the previewer shows: the scaled target, otherwise the cropped source,
    /// otherwise the ffprobe source size. 0x0 when the source is unknown, so the
    /// previewer falls back to its own image-based fit decision.
    /// </summary>
    private (int width, int height) GetPreviewOutputResolution()
    {
        if (HasScaleFilter && TargetWidth > 0 && TargetHeight > 0)
            return (TargetWidth, TargetHeight);

        return HasCropFilter ? (CropWidth, CropHeight) : (SourceWidth, SourceHeight);
    }

    /// <summary>Frame server the selected tab previews with.</summary>
    private FrameServerKind CurrentPreviewKind => _selectedTabIndex switch
    {
        1 => FrameServerKind.VapourSynth,
        2 => FrameServerKind.FFmpeg,
        _ => FrameServerKind.AviSynth,
    };

    /// <summary>
    /// Builds the frame server of one tab from the current filter text, right before a preview,
    /// so a frame is never rendered from a stale script.
    /// </summary>
    private FrameServerPreviewRequest? BuildPreviewRequest(FrameServerKind kind, string? toolPath) => kind switch
    {
        FrameServerKind.VapourSynth => BuildVpyPreviewRequest(toolPath),
        FrameServerKind.FFmpeg => BuildFfmpegPreviewRequest(toolPath),
        _ => BuildAvsPreviewRequest(toolPath),
    };

    /// <summary>The executable the next preview of one tab runs through, resolved on every preview.</summary>
    private string? ResolvePreviewToolPath(FrameServerKind kind) =>
        GetPreferredFrameServerToolPath(kind, GetFrameServerToolPaths(kind));

    /// <summary>The executables one tab can run the preview through, existing files only.</summary>
    private string[] GetFrameServerToolPaths(FrameServerKind kind) => kind switch
    {
        FrameServerKind.VapourSynth => ExistingTools(_getVspipePath?.Invoke()),
        FrameServerKind.FFmpeg => ExistingTools(_getFfmpegPath?.Invoke()),
        _ => ExistingTools(_getAvs2yuvPath?.Invoke(), _getAvs2pipemodPath?.Invoke()),
    };

    private static string[] ExistingTools(params string?[] candidates) =>
        [.. candidates
            .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            .Select(path => path!)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// The upstream exe picked in MainUI is the natural default on the AviSynth tab, because both
    /// avs2yuv and avs2pipemod can serve the script; every other frame server has a single exe.
    /// </summary>
    private string? GetPreferredFrameServerToolPath(FrameServerKind kind, IReadOnlyList<string> paths)
    {
        if (paths.Count == 0) return null;
        if (kind != FrameServerKind.AviSynth) return paths[0];

        string upstreamExe = _getSelectedUpstreamExeName() ?? string.Empty;
        foreach (string path in paths)
        {
            if (Path.GetFileName(path).Equals(upstreamExe, StringComparison.OrdinalIgnoreCase))
                return path;
        }
        return paths[0];
    }

    private string GetPreviewSourcePath() =>
        GetPreviewSourcePaths().FirstOrDefault() ?? string.Empty;

    private string[] GetPreviewSourcePaths()
    {
        if (_isQueueRoute?.Invoke() == true)
            return [.. (_getQueueFilePaths?.Invoke() ?? []).Where(path => !string.IsNullOrWhiteSpace(path))];

        if (IsConcatMode)
            return [.. GetCurrentConcatFilePaths().Where(path => !string.IsNullOrWhiteSpace(path))];

        string srcPath = _getsrcPath();
        return string.IsNullOrWhiteSpace(srcPath) ? [] : [srcPath];
    }

    /// <summary>
    /// Concat sources the frame server has to splice for the preview, null when the preview is a single
    /// file. The frame slider of concat mode spans the concat total frame count, so a preview built from
    /// one segment only would report a frame index beyond that clip's end.
    /// </summary>
    private string[]? GetPreviewConcatSourcePaths()
    {
        // Queue mode is one preview per file, only the concat route is one spliced timeline.
        if (!IsConcatMode) return null;

        string[] paths = GetCurrentConcatFilePaths();
        return paths.Length >= 2 ? paths : null;
    }

    #endregion

    #region AviSynth Preview
    private FrameServerPreviewRequest? BuildAvsPreviewRequest(string? toolPath)
    {
        if (!CanOpenAvsPreview || toolPath == null) return null;

        string srcPath = GetPreviewSourcePath();
        int fpsnum = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateNum : 0;
        int fpsden = _isFrameRateVariable && _avsEnableFpsParams ? _frameRateDen : 0;
        // The toggles are read when the script is built, so they apply to the next preview only.
        // Both source.avs and preview.avs get the overlay so A/B compares the two histograms.
        (bool histogramEnabled, bool histogramRgbEnabled) = _previewVms.TryGetValue(FrameServerKind.AviSynth, out FrameServerPreviewerVM? previewer)
            ? (previewer.HistogramEnabled, previewer.HistogramRgbEnabled)
            : (false, false);
        string[]? concatPaths = GetPreviewConcatSourcePaths();
        string script = concatPaths != null
            ? ScriptTemplate.BuildConcatAvsPreviewScript(concatPaths, AvsUserInput, fpsnum, fpsden, AvsSourceFormat, histogramEnabled, histogramRgbEnabled)
            : ScriptTemplate.BuildAvsPreviewScript(srcPath, AvsUserInput, fpsnum, fpsden, AvsSourceFormat, histogramEnabled, histogramRgbEnabled);
        long total = _getTotalFrames?.Invoke() ?? 0;
        int frameCount = (int)Math.Min(total > 0 ? total : 1, int.MaxValue);
        string[] previewSourcePaths = GetPreviewSourcePaths();
        // A concat script already carries every segment, so picking one of them cannot replace it, and
        // the frame slider keeps addressing the spliced timeline.
        string buildScript(string path) => concatPaths != null
            ? script
            : ScriptTemplate.BuildAvsPreviewScript(path, AvsUserInput, fpsnum, fpsden, AvsSourceFormat, histogramEnabled, histogramRgbEnabled);
        string buildSourceScript(string path) => concatPaths != null
            ? ScriptTemplate.BuildConcatAvsPreviewSourceScript(concatPaths, fpsnum, fpsden, AvsSourceFormat, histogramEnabled, histogramRgbEnabled)
            : ScriptTemplate.BuildAvsPreviewSourceScript(path, fpsnum, fpsden, AvsSourceFormat, histogramEnabled, histogramRgbEnabled);

        return new FrameServerPreviewRequest(
            new AvsFrameServerRunner(toolPath, script, buildScript, buildSourceScript),
            srcPath,
            frameCount,
            previewSourcePaths);
    }

    #endregion

    #region FFmpeg Preview
    private FrameServerPreviewRequest? BuildFfmpegPreviewRequest(string? toolPath)
    {
        if (!CanOpenFfmpegPreview || toolPath == null) return null;

        string srcPath = GetPreviewSourcePath();
        if (string.IsNullOrWhiteSpace(srcPath)) return null;

        long total = _getTotalFrames?.Invoke() ?? 0;
        int frameCount = (int)Math.Min(total > 0 ? total : 1, int.MaxValue);
        string[] previewSourcePaths = GetPreviewSourcePaths();
        // The toggles are read when the runner is built, so they apply to the next preview only.
        (bool histogramEnabled, bool histogramRgbEnabled) = _previewVms.TryGetValue(FrameServerKind.FFmpeg, out FrameServerPreviewerVM? previewer)
            ? (previewer.HistogramEnabled, previewer.HistogramRgbEnabled)
            : (false, false);

        return new FrameServerPreviewRequest(
            new FFmpegFrameServerRunner(
                toolPath,
                () => FFmpegFreeText,
                _sourceFfprobeJson,
                GetPreviewConcatSourcePaths(),
                histogramEnabled,
                histogramRgbEnabled),
            srcPath,
            frameCount,
            previewSourcePaths);
    }

    #endregion

    #region VapourSynth Preview
    private FrameServerPreviewRequest? BuildVpyPreviewRequest(string? toolPath)
    {
        if (!CanOpenVpyPreview) return null;

        string? vspipePath = toolPath ?? _getVspipePath?.Invoke();
        if (string.IsNullOrWhiteSpace(vspipePath) || !File.Exists(vspipePath))
        {
            new OpenErrModalCmd(
                _modalNavS,
                FrameServerTitles.VapourSynth,
                "!vspipe.exe").Execute(null);
            return null;
        }

        string? vspipeY4mArg = _getVspipeY4mArg?.Invoke();
        if (string.IsNullOrWhiteSpace(vspipeY4mArg))
        {
            new OpenErrModalCmd(
                _modalNavS,
                FrameServerTitles.VapourSynth,
                "!vspipe Y4M args").Execute(null);
            return null;
        }

        string srcPath = GetPreviewSourcePath();
        if (string.IsNullOrWhiteSpace(srcPath))
        {
            new OpenErrModalCmd(
                _modalNavS,
                FrameServerTitles.VapourSynth,
                "!source").Execute(null);
            return null;
        }

        int fpsnum = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateNum : 0;
        int fpsden = _isFrameRateVariable && _vpyEnableFpsParams ? _frameRateDen : 0;
        // The toggles are read when the script is built, so they apply to the next preview only.
        // The overlay itself is generated into the VapourSynth script; FFmpeg is not used here.
        // The RGB toggle is FFmpeg-only (the VS overlay adapts to RGB sources on its own).
        bool histogramEnabled = _previewVms.TryGetValue(FrameServerKind.VapourSynth, out FrameServerPreviewerVM? previewer)
            ? previewer.HistogramEnabled
            : false;
        string[]? concatPaths = GetPreviewConcatSourcePaths();
        string script = concatPaths != null
            ? ScriptTemplate.BuildConcatVpyPreviewScript(concatPaths, VpyUserInput, fpsnum, fpsden, VpySourceFormat, histogramEnabled)
            : ScriptTemplate.BuildVpyPreviewScript(srcPath, VpyUserInput, fpsnum, fpsden, VpySourceFormat, histogramEnabled);

        long total = _getTotalFrames?.Invoke() ?? 0;
        int frameCount = (int)Math.Min(total > 0 ? total : 1, int.MaxValue);

        string[] previewSourcePaths = GetPreviewSourcePaths();
        // A concat script already splices every segment, so picking one of them cannot replace it, and
        // the frame slider keeps addressing the spliced timeline.
        string buildPreviewScript(string path) => concatPaths != null
            ? script
            : ScriptTemplate.BuildVpyPreviewScript(
                path,
                VpyUserInput,
                fpsnum,
                fpsden,
                string.Equals(path, srcPath, StringComparison.OrdinalIgnoreCase) ? VpySourceFormat : null,
                histogramEnabled);

        (int previewFrameWidth, int previewFrameHeight) = GetPreviewOutputResolution();

        return new FrameServerPreviewRequest(
            new VspipeFrameServerRunner(
                vspipePath,
                vspipeY4mArg,
                script,
                buildPreviewScript,
                previewFrameWidth,
                previewFrameHeight),
            srcPath,
            frameCount,
            previewSourcePaths);
    }
    #endregion

    #region Language switching
    private void OnLanguageChanged()
    {
        _baseAvsPrefix = FilterScribeModalLangProvider.Current["SrcScribe.AvsPrefix"];
        _baseVpyPrefix = FilterScribeModalLangProvider.Current["SrcScribe.VpyPrefix"];

        OnPropertyChanged(nameof(ScribeDescription));
        OnPropertyChanged(nameof(PhaseRepairTitle));
        OnPropertyChanged(nameof(PhaseStylizeTitle));
        OnPropertyChanged(nameof(PhaseOutputTitle));
        OnPropertyChanged(nameof(DenoiseGroupTitle));
        OnPropertyChanged(nameof(DenoiseFrequencyDomainGroupTitle));
        OnPropertyChanged(nameof(DenoiseManyPlusGroupTitle));
        OnPropertyChanged(nameof(DenoiseVcmGroupTitle));
        OnPropertyChanged(nameof(FanTitle));
        OnPropertyChanged(nameof(FanSpanLabel));
        OnPropertyChanged(nameof(FanEdgeLabel));
        OnPropertyChanged(nameof(FanUvLabel));
        OnPropertyChanged(nameof(FanPlusLabel));
        OnPropertyChanged(nameof(FanMinusLabel));
        OnPropertyChanged(nameof(MedianTitle));
        OnPropertyChanged(nameof(MedianMaxgridLabel));
        OnPropertyChanged(nameof(MedianYPlaneLabel));
        OnPropertyChanged(nameof(MedianUPlaneLabel));
        OnPropertyChanged(nameof(MedianVPlaneLabel));
        OnPropertyChanged(nameof(MedianPlanesLabel));
        OnPropertyChanged(nameof(MeanTitle));
        OnPropertyChanged(nameof(MeanGridLabel));
        OnPropertyChanged(nameof(MeanTolLabel));
        OnPropertyChanged(nameof(MeanUvLabel));
        OnPropertyChanged(nameof(DeJitterTitle));
        OnPropertyChanged(nameof(DeJitterJmaxLabel));
        OnPropertyChanged(nameof(DeJitterThLabel));
        OnPropertyChanged(nameof(DeJitterWsynLabel));
        OnPropertyChanged(nameof(StepFilterTitle));
        OnPropertyChanged(nameof(StepFilterAddLabel));
        OnPropertyChanged(nameof(StepFilterBoostLabel));
        OnPropertyChanged(nameof(StepFilterSegmentHorLabel));
        OnPropertyChanged(nameof(StepFilterSegmentVertLabel));
        OnPropertyChanged(nameof(StepFilterClipLabel));
        OnPropertyChanged(nameof(StepFilterLimitLabel));
        OnPropertyChanged(nameof(VeedTitle));
        OnPropertyChanged(nameof(VeedRadLabel));
        OnPropertyChanged(nameof(VeedStrLabel));
        OnPropertyChanged(nameof(VeedRyLabel));
        OnPropertyChanged(nameof(VeedGuLabel));
        OnPropertyChanged(nameof(VeedBvLabel));
        OnPropertyChanged(nameof(VeedPryLabel));
        OnPropertyChanged(nameof(VeedPguLabel));
        OnPropertyChanged(nameof(VeedPbvLabel));
        OnPropertyChanged(nameof(VeedPlanesLabel));
        OnPropertyChanged(nameof(VeedPlimitLabel));
        OnPropertyChanged(nameof(VeedMlimitLabel));
        OnPropertyChanged(nameof(VeedIndividualPlimitLabel));
        OnPropertyChanged(nameof(VeedIndividualMlimitLabel));
        OnPropertyChanged(nameof(SaltPepperTitle));
        OnPropertyChanged(nameof(SaltPepperOptLabel));
        OnPropertyChanged(nameof(SaltPepperSaltLabel));
        OnPropertyChanged(nameof(SaltPepperPepperLabel));
        OnPropertyChanged(nameof(SaltPepperBothLabel));
        OnPropertyChanged(nameof(SaltPepperUvLabel));
        OnPropertyChanged(nameof(SaltPepperAvgLabel));
        OnPropertyChanged(nameof(SaltPepperFeedbackLabel));
        OnPropertyChanged(nameof(SaltPepperFeedbackEnabledLabel));
        OnPropertyChanged(nameof(SaltPepperPlanesLabel));
        OnPropertyChanged(nameof(SaltPepperTolLabel));
        OnPropertyChanged(nameof(ColorToneTitle));
        OnPropertyChanged(nameof(AvsPrefix));
        OnPropertyChanged(nameof(AvsSuffix));
        OnPropertyChanged(nameof(VpyPrefix));
        OnPropertyChanged(nameof(VpySuffix));
        OnPropertyChanged(nameof(Lang));
        OnPropertyChanged(nameof(FFmpegConcatFileList));
        OnPropertyChanged(nameof(CropTitle));
        OnPropertyChanged(nameof(CropTargetDisplay));
        OnPropertyChanged(nameof(HasCropFilter));
        OnPropertyChanged(nameof(FFmpegCropFilter));
        OnPropertyChanged(nameof(VapourSynthCropFilter));
        OnPropertyChanged(nameof(AviSynthCropFilter));
        OnPropertyChanged(nameof(CropWidthStep));
        OnPropertyChanged(nameof(CropHeightStep));
        OnPropertyChanged(nameof(CropHorizontalStep));
        OnPropertyChanged(nameof(CropVerticalStep));
        OnPropertyChanged(nameof(CropHorizontalMaximum));
        OnPropertyChanged(nameof(CropVerticalMaximum));
        OnPropertyChanged(nameof(CropHorizontalTickLabels));
        OnPropertyChanged(nameof(CropVerticalTickLabels));
        OnPropertyChanged(nameof(ResizeTitle));
        OnPropertyChanged(nameof(Downscale));
        OnPropertyChanged(nameof(ResolutionModeLabel));
        OnPropertyChanged(nameof(ResolutionLockAspectLabel));
        OnPropertyChanged(nameof(NearestNeighborTitle));
        OnPropertyChanged(nameof(MmpxTitle));
        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(ScaleNotApplicableText));
        OnPropertyChanged(nameof(TargetDisplay));
        OnPropertyChanged(nameof(FFmpegFreeTextHint));
        OnPropertyChanged(nameof(SarRepairTitle));
        OnPropertyChanged(nameof(DebandTitle));
        OnPropertyChanged(nameof(FFmpegDebandTitle));
        OnPropertyChanged(nameof(RotateFlipTitle));
        OnPropertyChanged(nameof(FreeRotateTitle));
        OnPropertyChanged(nameof(FreeRotateFineLabel));
        OnPropertyChanged(nameof(FreeRotateCoarseLabel));
        OnPropertyChanged(nameof(FreeRotateNegativeLabel));
        OnPropertyChanged(nameof(FreeRotateAutoPadLabel));
        OnPropertyChanged(nameof(FreeRotateFillColorLabel));
        OnPropertyChanged(nameof(FreeRotateHint));
        OnPropertyChanged(nameof(Upscale));
        OnPropertyChanged(nameof(HorizontalFlipLabel));
        OnPropertyChanged(nameof(VerticalFlipLabel));
        OnPropertyChanged(nameof(FFmpegSarRepairFilter));
        OnPropertyChanged(nameof(FFmpegDebandFilter));
        OnPropertyChanged(nameof(FFmpegRotateFilter));
        OnPropertyChanged(nameof(FFmpegUpscaleFilter));
        OnPropertyChanged(nameof(FFmpegFlipFilter));
        OnPropertyChanged(nameof(FFmpegHqdn3dDenoiseFilter));
        OnPropertyChanged(nameof(FFmpegSubtitleFilter));
        OnPropertyChanged(nameof(FFmpegFpsScaleFilter));
        OnPropertyChanged(nameof(FFmpegFpsColorScaleFilter));
        OnPropertyChanged(nameof(FFmpegFullChainFilter));
        OnPropertyChanged(nameof(EnvSettingsTitle));
        OnPropertyChanged(nameof(VSZipCLDebandTitle));
        OnPropertyChanged(nameof(VSZipCLNLMeansTitle));
        OnPropertyChanged(nameof(VSZipCLGaussBlurTitle));
        OnPropertyChanged(nameof(VSZipCLDeviceHint));
        OnPropertyChanged(nameof(VSZipCLFmtconvHint));
        OnPropertyChanged(nameof(VSZipCLRgbHint));
        OnPropertyChanged(nameof(EnableRgbToYuvLabel));
        OnPropertyChanged(nameof(VSZipCLNumStreamsLabel));
        OnPropertyChanged(nameof(VSZipCLDebandIterationsLabel));
        OnPropertyChanged(nameof(VSZipCLDebandThresholdLabel));
        OnPropertyChanged(nameof(VSZipCLDebandRadiusLabel));
        OnPropertyChanged(nameof(VSZipCLDebandGrainLabel));
        OnPropertyChanged(nameof(VSZipCLDebandDitherLabel));
        OnPropertyChanged(nameof(VSZipCLDebandDitherAlgoLabel));
        OnPropertyChanged(nameof(VSZipCLDebandDitherAlgoTickLabels));
        OnPropertyChanged(nameof(VSZipCLDebandDitherAlgoText));
        OnPropertyChanged(nameof(VSZipCLDebandPlanesLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansTemporalRadiusLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansSpatialRadiusLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansPatchRadiusLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansStrengthLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansWModeLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansWRefLabel));
        OnPropertyChanged(nameof(VSZipCLNLMeansChannelsLabel));
        OnPropertyChanged(nameof(VSZipCLGaussBlurSigmaLabel));
        OnPropertyChanged(nameof(TAAmbkTitle));
        OnPropertyChanged(nameof(TAAmbkAaPlanesLabel));
        OnPropertyChanged(nameof(TAAmbkKernelLabel));
        OnPropertyChanged(nameof(TAAmbkKernelEedi3Label));
        OnPropertyChanged(nameof(TAAmbkKernelNnedi3Label));
        OnPropertyChanged(nameof(TAAmbkStrengthLabel));
        OnPropertyChanged(nameof(TAAmbkCycleLabel));
        OnPropertyChanged(nameof(TAAmbkMTypeLabel));
        OnPropertyChanged(nameof(TAAmbkMTypeText));
        OnPropertyChanged(nameof(TAAmbkMTypeTickLabels));
        OnPropertyChanged(nameof(TAAmbkMThrLabel));
        OnPropertyChanged(nameof(TAAmbkTxtMaskLabel));
        OnPropertyChanged(nameof(TAAmbkTxtFadeLabel));
        OnPropertyChanged(nameof(TAAmbkThinLabel));
        OnPropertyChanged(nameof(TAAmbkSharpLabel));
        OnPropertyChanged(nameof(TAAmbkSharpOffLabel));
        OnPropertyChanged(nameof(TAAmbkSharpConvolutionLabel));
        OnPropertyChanged(nameof(TAAmbkSharpContraLabel));
        OnPropertyChanged(nameof(TAAmbkSharpStrengthLabel));
        OnPropertyChanged(nameof(TAAmbkAaRepairLabel));
        OnPropertyChanged(nameof(TAAmbkPostAaLabel));
        OnPropertyChanged(nameof(TAAmbkPostAaAutoLabel));
        OnPropertyChanged(nameof(TAAmbkPostAaOnLabel));
        OnPropertyChanged(nameof(TAAmbkPostAaOffLabel));
        OnPropertyChanged(nameof(TAAmbkStabilizeLabel));
        OnPropertyChanged(nameof(TAAmbkDown8Label));
        OnPropertyChanged(nameof(ColorSpaceConvertTitle));
        OnPropertyChanged(nameof(ColorSpaceSourceHint));
        OnPropertyChanged(nameof(DenoiseTitle));
        OnPropertyChanged(nameof(Hqdn3dLumaSpatialLabel));
        OnPropertyChanged(nameof(Hqdn3dChromaSpatialEnabledLabel));
        OnPropertyChanged(nameof(Hqdn3dChromaSpatialLabel));
        OnPropertyChanged(nameof(Hqdn3dLumaTemporalEnabledLabel));
        OnPropertyChanged(nameof(Hqdn3dLumaTemporalLabel));
        OnPropertyChanged(nameof(Hqdn3dChromaTemporalEnabledLabel));
        OnPropertyChanged(nameof(Hqdn3dChromaTemporalLabel));
        OnPropertyChanged(nameof(FFmpegHqdn3dDenoiseFilterDisplay));
        OnPropertyChanged(nameof(SelectedDenoiseFilterDisplay));
        OnPropertyChanged(nameof(SelectedDenoiseFilter));
        OnPropertyChanged(nameof(ScaleHint));
        OnPropertyChanged(nameof(SubtitleBurnTitle));
        OnPropertyChanged(nameof(MultiFilterAssemblyTitle));
        OnPropertyChanged(nameof(BlurSharpenTitle));
        OnPropertyChanged(nameof(BlurSharpenFrequencyDomainTitle));
        OnPropertyChanged(nameof(BlurTitle));
        OnPropertyChanged(nameof(AsharpMaxStrengthLabel));
        OnPropertyChanged(nameof(AsharpSensitivityLabel));
        OnPropertyChanged(nameof(AsharpBlockEdgeLabel));
        OnPropertyChanged(nameof(AsharpBlockySourceLabel));
        OnPropertyChanged(nameof(SelectedBlurFilterDisplay));
        OnPropertyChanged(nameof(SelectedBlurFilter));
        OnPropertyChanged(nameof(VSZipBlurRadiusLabel));
        OnPropertyChanged(nameof(VSZipBlurCyclesLabel));
        OnPropertyChanged(nameof(SelectedAsharpFilterDisplay));
        OnPropertyChanged(nameof(GBlurTitle));
        OnPropertyChanged(nameof(GBlurRadiusLabel));
        OnPropertyChanged(nameof(GBlurSdLabel));
        OnPropertyChanged(nameof(GBlurUPlaneLabel));
        OnPropertyChanged(nameof(GBlurVPlaneLabel));
        OnPropertyChanged(nameof(GBlurHint));
        OnPropertyChanged(nameof(SelectedGBlurFilterDisplay));
        OnPropertyChanged(nameof(SelectedGBlurFilter));
        OnPropertyChanged(nameof(F2QBlurTitle));
        OnPropertyChanged(nameof(F2QBlurLinearLabel));
        OnPropertyChanged(nameof(F2QBlurFocusLabel));
        OnPropertyChanged(nameof(F2QBlurXLabel));
        OnPropertyChanged(nameof(F2QBlurYLabel));
        OnPropertyChanged(nameof(F2QBlurNegativeLabel));
        OnPropertyChanged(nameof(SelectedF2QBlurFilterDisplay));
        OnPropertyChanged(nameof(SelectedF2QBlurFilter));
        OnPropertyChanged(nameof(F2QSharpTitle));
        OnPropertyChanged(nameof(F2QSharpLinearLabel));
        OnPropertyChanged(nameof(F2QSharpFocusLabel));
        OnPropertyChanged(nameof(F2QSharpXLabel));
        OnPropertyChanged(nameof(F2QSharpYLabel));
        OnPropertyChanged(nameof(F2QSharpNegativeLabel));
        OnPropertyChanged(nameof(F2QSharpWnLabel));
        OnPropertyChanged(nameof(F2QSharpScaleLabel));
        OnPropertyChanged(nameof(F2QSharpScaleX1000Label));
        OnPropertyChanged(nameof(F2QSharpFradLabel));
        OnPropertyChanged(nameof(F2QSharpHamLabel));
        OnPropertyChanged(nameof(F2QSharpUvLabel));
        OnPropertyChanged(nameof(F2QSharpPlanesLabel));
        OnPropertyChanged(nameof(SelectedF2QSharpFilterDisplay));
        OnPropertyChanged(nameof(SelectedF2QSharpFilter));
        OnPropertyChanged(nameof(MorphTitle));
        OnPropertyChanged(nameof(MorphOptLabel));
        OnPropertyChanged(nameof(MorphStrLabel));
        OnPropertyChanged(nameof(MorphIterLabel));
        OnPropertyChanged(nameof(MorphIterEnabledLabel));
        OnPropertyChanged(nameof(MorphHint));
        OnPropertyChanged(nameof(SelectedMorphFilterDisplay));
        OnPropertyChanged(nameof(SelectedMorphFilter));
        OnPropertyChanged(nameof(BlurRadiusLabel));
        OnPropertyChanged(nameof(BlurAsSharpenLabel));
        OnPropertyChanged(nameof(HisteqTitle));
        OnPropertyChanged(nameof(HisteqStrengthLabel));
        OnPropertyChanged(nameof(HisteqIntensityLabel));
        OnPropertyChanged(nameof(HisteqAntibandingLabel));
        OnPropertyChanged(nameof(HisteqHint));
        OnPropertyChanged(nameof(ClaheTitle));
        OnPropertyChanged(nameof(ClaheLimitLabel));
        OnPropertyChanged(nameof(ClaheLimitMapLabel));
        OnPropertyChanged(nameof(ClaheTilesHorizontalLabel));
        OnPropertyChanged(nameof(ClaheTilesVerticalLabel));
        OnPropertyChanged(nameof(ClaheHint));
        OnPropertyChanged(nameof(EqTitle));
        OnPropertyChanged(nameof(EqBrightnessLabel));
        OnPropertyChanged(nameof(EqContrastLabel));
        OnPropertyChanged(nameof(EqContrastExtremePositiveLabel));
        OnPropertyChanged(nameof(EqContrastExtremeNegativeLabel));
        OnPropertyChanged(nameof(EqSaturationLabel));
        OnPropertyChanged(nameof(EqGammaLabel));
        OnPropertyChanged(nameof(EqGammaWeightLabel));
        OnPropertyChanged(nameof(EqBlackenLabel));
        OnPropertyChanged(nameof(EqRgbLabel));
        OnPropertyChanged(nameof(EqHint));
        OnPropertyChanged(nameof(CurvesTitle));
        OnPropertyChanged(nameof(CurvesHint));
        OnPropertyChanged(nameof(CurvesAddLabel));
        OnPropertyChanged(nameof(CurvesDeleteLabel));
        OnPropertyChanged(nameof(CurvesPointCountText));
        OnPropertyChanged(nameof(CurvesNotice));
        OnPropertyChanged(nameof(TweakTitle));
        OnPropertyChanged(nameof(TweakHueLabel));
        OnPropertyChanged(nameof(TweakSatLabel));
        OnPropertyChanged(nameof(TweakBrightLabel));
        OnPropertyChanged(nameof(TweakContLabel));
        OnPropertyChanged(nameof(TweakDitherLabel));
        OnPropertyChanged(nameof(TweakDitherStrengthLabel));
        OnPropertyChanged(nameof(LevelsGammaTitle));
        OnPropertyChanged(nameof(LevelsGammaLabel));
        OnPropertyChanged(nameof(LevelsBlackenLabel));
        OnPropertyChanged(nameof(LevelsPlanesLabel));
        OnPropertyChanged(nameof(CasTitle));
        OnPropertyChanged(nameof(CasStrengthLabel));
        OnPropertyChanged(nameof(CasPlanesLabel));
        OnPropertyChanged(nameof(LevelsRangeTitle));
        OnPropertyChanged(nameof(LevelsRangePointsLabel));
        OnPropertyChanged(nameof(LevelsRangeUChromaPointsLabel));
        OnPropertyChanged(nameof(LevelsRangeVChromaPointsLabel));
        OnPropertyChanged(nameof(LevelsRangeCompressLabel));
        OnPropertyChanged(nameof(LevelsRangeStretchLabel));
        OnPropertyChanged(nameof(UnsharpTitle));
        OnPropertyChanged(nameof(UnsharpLumaMatrixWidthLabel));
        OnPropertyChanged(nameof(UnsharpLumaMatrixHeightLabel));
        OnPropertyChanged(nameof(UnsharpReuseLumaWidthLabel));
        OnPropertyChanged(nameof(UnsharpLumaStrengthLabel));
        OnPropertyChanged(nameof(UnsharpChromaPlanesLabel));
        OnPropertyChanged(nameof(UnsharpChromaProportionalLabel));
        OnPropertyChanged(nameof(UnsharpChromaMatrixWidthLabel));
        OnPropertyChanged(nameof(UnsharpChromaMatrixHeightLabel));
        OnPropertyChanged(nameof(UnsharpChromaStrengthLabel));
        OnPropertyChanged(nameof(UnsharpAlphaPlanesLabel));
        OnPropertyChanged(nameof(UnsharpAlphaMatrixWidthLabel));
        OnPropertyChanged(nameof(UnsharpAlphaMatrixHeightLabel));
        OnPropertyChanged(nameof(UnsharpReuseAlphaWidthLabel));
        OnPropertyChanged(nameof(UnsharpAlphaStrengthLabel));
        OnPropertyChanged(nameof(UnsharpUseAsBlurLabel));
        OnPropertyChanged(nameof(FFmpegLowToHighColorFilter));
        OnPropertyChanged(nameof(FFmpegHighToLowColorFilter));
        OnPropertyChanged(nameof(FFmpegHdrToSdrColorFilter));
        OnPropertyChanged(nameof(FFmpegHighHdrToLowSdrColorFilter));
        OnPropertyChanged(nameof(EnableFpsParamsLabel));
        OnPropertyChanged(nameof(IsConcatMode));
        OnPropertyChanged(nameof(ClearFiltersText));
        OnPropertyChanged(nameof(CanClearFilters));
        ClearFiltersCommand.OnCanExecuteChanged();

        BuildButtonGroups();
        OnPropertyChanged(nameof(FinishScribeButtons));
        RefreshPreviewCommandStates();
    }

    private void OnLsmashIndexingStateChanged() => RefreshPreviewCommandStates();
    #endregion

    public override void Dispose()
    {
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        LsmashIndexRunner.RunningStateChanged -= OnLsmashIndexingStateChanged;
        _cropRefreshTimer.Stop();

        foreach (FrameServerPreviewerVM previewVm in _previewVms.Values)
            previewVm.Dispose();

        _previewVms.Clear();
        _previewVM = null;
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
