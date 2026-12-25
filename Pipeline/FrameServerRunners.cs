using OneColumnEncoder.ConcatManagement;
using System.IO;

namespace OneColumnEncoder.Pipeline;

/// <summary>
/// VapourSynth preview: vspipe writes two y4m files (output 0 = source, output 1 = filtered),
/// the first frame of each is returned for the A/B view.
/// </summary>
public sealed class VspipeFrameServerRunner(
    string vspipePath,
    string vspipeY4mArg,
    string scriptContent,
    Func<string, string>? buildPreviewScript = null,
    int frameWidth = 0,
    int frameHeight = 0) : FrameServerProcessRunnerBase
{
    private readonly string _workDirectory = FrameServerPipeline.CreateWorkDirectory("1cenc-fs-preview-vpy-");
    private string ScriptPath => Path.Combine(_workDirectory, "preview.vpy");

    private string _scriptContent = scriptContent;

    public override FrameServerKind Kind => FrameServerKind.VapourSynth;
    public override int FrameWidth { get; } = frameWidth;
    public override int FrameHeight { get; } = frameHeight;
    public override string WindowTitle => FrameServerTitles.VapourSynth;

    public override string? Validate() =>
        string.IsNullOrWhiteSpace(vspipePath) || !File.Exists(vspipePath) ? "!vspipe.exe" : null;

    public override void RefreshScripts(string sourcePath)
    {
        if (buildPreviewScript != null)
            _scriptContent = buildPreviewScript(sourcePath);

        File.WriteAllText(ScriptPath, _scriptContent);
    }

    protected override async Task<FrameServerPreviewResult> RenderFrameAsync(int frame, CancellationToken token)
    {
        string sourcePath = Path.Combine(_workDirectory, "output-0.y4m");
        string filteredPath = Path.Combine(_workDirectory, "output-1.y4m");

        await RunVspipeAsync(0, sourcePath, frame, token);
        await RunVspipeAsync(1, filteredPath, frame, token);

        return new FrameServerPreviewResult(LoadFrame(sourcePath), LoadFrame(filteredPath));
    }

    private async Task RunVspipeAsync(int outputIndex, string outputY4mPath, int frame, CancellationToken token)
    {
        ProcessStartInfo psi = new()
        {
            FileName = vspipePath,
            WorkingDirectory = _workDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            CreateNoWindow = true
        };

        foreach (string arg in FrameServerPipeline.BuildVspipeY4mArgs(ScriptPath, outputIndex, frame, vspipeY4mArg, outputY4mPath))
            psi.ArgumentList.Add(arg);

        await RunProcessAsync(psi, "vspipe", pipeStdoutToFile: false, outputPath: null, token);
    }

    public override void AppendDebugInfo(StringBuilder builder)
    {
        FrameServerPreviewerLangProvider lang = FrameServerPreviewerLangProvider.Current;
        builder.AppendLine(string.Format(CultureInfo.CurrentCulture, lang.DebugVspipePath, vspipePath));
        builder.AppendLine(string.Format(CultureInfo.CurrentCulture, lang.DebugVspipeY4mArg, vspipeY4mArg));
        builder.AppendLine();
        builder.AppendLine(lang.DebugPreviewScript);
        builder.AppendLine(_scriptContent);
    }

    /// <summary>
    /// The two single-frame invocations for <paramref name="frame"/> (output 0 = source, output 1 = filtered),
    /// built with the same arguments as the render pass so the shown command matches the frame on screen.
    /// </summary>
    public override string? GetCommandLinePreview(int frame)
    {
        List<string> lines = [];
        foreach (int outputIndex in new[] { 0, 1 })
        {
            string outputY4mPath = Path.Combine(_workDirectory, $"output-{outputIndex}.y4m");
            string[] args = FrameServerPipeline.BuildVspipeY4mArgs(ScriptPath, outputIndex, frame, vspipeY4mArg, outputY4mPath);
            lines.Add($"{FFmpegFrameServerRunner.QuoteArgument(vspipePath)} {string.Join(' ', args.Select(FFmpegFrameServerRunner.QuoteArgument))}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    public override void Dispose()
    {
        base.Dispose();
        // Work directory may survive if the window closes while vspipe is still writing the y4m file.
        try
        {
            FrameServerPipeline.DeleteDirectoryQuietly(_workDirectory);
        }
        catch (IOException)
        {
            Task.Delay(500).ContinueWith(_ => FrameServerPipeline.DeleteDirectoryQuietly(_workDirectory));
        }
        catch (UnauthorizedAccessException) { }
    }

    private static ImageSource? LoadFrame(string path) =>
        File.Exists(path) ? Y4mFrameReader.LoadFirstFrame(path) : null;
}

/// <summary>
/// AviSynth preview: avs2yuv or avs2pipemod streams one y4m frame to stdout, twice,
/// once from source.avs (A) and once from preview.avs (B).
/// </summary>
public sealed class AvsFrameServerRunner(
    string toolPath,
    string scriptContent,
    Func<string, string>? buildPreviewScript = null,
    Func<string, string>? buildSourceScript = null,
    int frameWidth = 0,
    int frameHeight = 0) : FrameServerProcessRunnerBase
{
    private readonly string _workDirectory = FrameServerPipeline.CreateWorkDirectory("1cenc-fs-preview-avs-");
    private readonly string _toolName = Path.GetFileNameWithoutExtension(toolPath);

    private string _scriptContent = scriptContent;

    public override FrameServerKind Kind => FrameServerKind.AviSynth;
    public override int FrameWidth { get; } = frameWidth;
    public override int FrameHeight { get; } = frameHeight;
    public override string WindowTitle => FrameServerTitles.AviSynth;

    public override string? Validate() =>
        string.IsNullOrWhiteSpace(toolPath) || !File.Exists(toolPath) ? "!avs2yuv.exe / !avs2pipemod.exe" : null;

    public override void RefreshScripts(string sourcePath)
    {
        File.WriteAllText(
            Path.Combine(_workDirectory, "source.avs"),
            buildSourceScript?.Invoke(sourcePath) ?? _scriptContent);
        File.WriteAllText(
            Path.Combine(_workDirectory, "preview.avs"),
            buildPreviewScript?.Invoke(sourcePath) ?? _scriptContent);
    }

    protected override async Task<FrameServerPreviewResult> RenderFrameAsync(int frame, CancellationToken token)
    {
        string sourcePath = Path.Combine(_workDirectory, "output-0.y4m");
        string filteredPath = Path.Combine(_workDirectory, "output-1.y4m");

        await RunToolAsync(Path.Combine(_workDirectory, "source.avs"), sourcePath, frame, token);
        await RunToolAsync(Path.Combine(_workDirectory, "preview.avs"), filteredPath, frame, token);

        return new FrameServerPreviewResult(LoadFrame(sourcePath), LoadFrame(filteredPath));
    }

    private async Task RunToolAsync(string scriptPath, string outputPath, int frame, CancellationToken token)
    {
        ProcessStartInfo psi = new()
        {
            FileName = toolPath,
            WorkingDirectory = _workDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        string[] args = _toolName.Equals("avs2yuv", StringComparison.OrdinalIgnoreCase)
            ? FrameServerPipeline.BuildAvs2yuvY4mArgs(scriptPath, frame)
            : FrameServerPipeline.BuildAvs2pipemodY4mArgs(scriptPath, frame);
        foreach (string arg in args)
            psi.ArgumentList.Add(arg);

        await RunProcessAsync(psi, _toolName, pipeStdoutToFile: true, outputPath, token);
    }

    /// <summary>
    /// avs2yuv and avs2pipemod are chatty, keep only lines the user can act on.
    /// </summary>
    protected override bool IsUsefulLogLine(string line)
    {
        bool isAvs2pipemod = _toolName.Equals("avs2pipemod", StringComparison.OrdinalIgnoreCase)
            || line.StartsWith("avs2pipemod[", StringComparison.OrdinalIgnoreCase);

        if (isAvs2pipemod)
            return line.Contains("avs2pipemod[info]: writing", StringComparison.OrdinalIgnoreCase)
                || IsStatusLogLine(line);

        bool isAvs2yuv = _toolName.Equals("avs2yuv", StringComparison.OrdinalIgnoreCase)
            || _toolName.Equals("avs2yuv.exe", StringComparison.OrdinalIgnoreCase);

        if (!isAvs2yuv)
            return !line.Contains("Creating lwi index file", StringComparison.OrdinalIgnoreCase);

        return line.StartsWith("Script file:", StringComparison.OrdinalIgnoreCase)
            || line.StartsWith("Creating lwi index file", StringComparison.OrdinalIgnoreCase)
            || IsStatusLogLine(line);
    }

    private static bool IsStatusLogLine(string line) =>
        line.StartsWith("Error:", StringComparison.OrdinalIgnoreCase) ||
        line.Contains("[error]", StringComparison.OrdinalIgnoreCase) ||
        line.Contains("exit code", StringComparison.OrdinalIgnoreCase) ||
        line.Contains("Cancelled", StringComparison.OrdinalIgnoreCase);

    public override void AppendDebugInfo(StringBuilder builder)
    {
        FrameServerPreviewerLangProvider lang = FrameServerPreviewerLangProvider.Current;
        builder.AppendLine(string.Format(CultureInfo.CurrentCulture, lang.DebugAvsToolPath, toolPath));
        builder.AppendLine();
        builder.AppendLine(lang.DebugPreviewScript);
        builder.AppendLine(_scriptContent);
    }

    /// <summary>
    /// The two single-frame invocations for <paramref name="frame"/> (source.avs, then preview.avs),
    /// built with the same arguments as the render pass so the shown command matches the frame on screen.
    /// </summary>
    public override string? GetCommandLinePreview(int frame)
    {
        bool isAvs2pipemod = _toolName.Equals("avs2pipemod", StringComparison.OrdinalIgnoreCase);

        string BuildArgs(string scriptPath) => isAvs2pipemod
            ? string.Join(' ', FrameServerPipeline.BuildAvs2pipemodY4mArgs(scriptPath, frame).Select(FFmpegFrameServerRunner.QuoteArgument))
            : string.Join(' ', FrameServerPipeline.BuildAvs2yuvY4mArgs(scriptPath, frame).Select(FFmpegFrameServerRunner.QuoteArgument));

        string sourceScript = Path.Combine(_workDirectory, "source.avs");
        string previewScript = Path.Combine(_workDirectory, "preview.avs");

        return string.Join(Environment.NewLine,
            $"{FFmpegFrameServerRunner.QuoteArgument(toolPath)} {BuildArgs(sourceScript)}",
            $"{FFmpegFrameServerRunner.QuoteArgument(toolPath)} {BuildArgs(previewScript)}");
    }

    public override void Dispose()
    {
        base.Dispose();
        FrameServerPipeline.DeleteDirectoryQuietly(_workDirectory);
    }

    private static ImageSource? LoadFrame(string path) =>
        File.Exists(path) ? Y4mFrameReader.LoadFirstFrame(path) : null;
}

/// <summary>
/// FFmpeg preview: ffmpeg pipes one png frame to stdout, twice, with and without the filter chain.
/// No frame server script is involved, only a concat file list when previewing concatenated sources.
/// </summary>
public sealed class FFmpegFrameServerRunner(
    string ffmpegPath,
    Func<string?> getFilterArgs,
    string? sourceFfprobeJson = null,
    string[]? concatFilePaths = null,
    bool histogramEnabled = false,
    bool histogramRgbEnabled = false) : IFrameServerPreviewRunner
{
    private readonly FFProbeSrcStats _sourceStats = FFProbeSourceStatsReader.Read(sourceFfprobeJson ?? string.Empty);
    private readonly string? _sourceFormat = FFProbeSrcVal.ReadPixelFormatName(sourceFfprobeJson);

    /// <summary>Segments to feed through the concat demuxer, empty when the preview has one source.</summary>
    private readonly string[] _concatFilePaths = concatFilePaths ?? [];

    private string? _workDirectory;
    private string? _sourcePath;
    private bool _isConcatInput;

    public FrameServerKind Kind => FrameServerKind.FFmpeg;
    public int FrameWidth => _sourceStats.Width;
    public int FrameHeight => _sourceStats.Height;
    public string WindowTitle => FrameServerTitles.FFmpeg;

    public string? Validate() =>
        string.IsNullOrWhiteSpace(ffmpegPath) || !File.Exists(ffmpegPath)
            ? "!ffmpeg.exe"
            : string.IsNullOrWhiteSpace(_sourcePath) || !File.Exists(_sourcePath)
                ? "!source"
                : null;

    public void RefreshScripts(string sourcePath)
    {
        if (_concatFilePaths.Length < 2)
        {
            _isConcatInput = false;
            _sourcePath = sourcePath;
            return;
        }

        // The frame index of concat mode addresses the spliced timeline, so ffmpeg has to read the
        // same timeline through its concat demuxer instead of only the first segment.
        _workDirectory ??= FrameServerPipeline.CreateWorkDirectory("1cenc-fs-preview-ffm-");
        _sourcePath = ConcatFileListGenerator.GenerateFileList(
            _concatFilePaths,
            Path.Combine(_workDirectory, "concat.txt"));
        _isConcatInput = true;
    }

    public async Task<FrameServerPreviewResult> RenderAsync(int frame, Action<string> logSink, CancellationToken token)
    {
        string? sourcePath = _sourcePath;
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new InvalidOperationException("!source");

        double frameRate = Math.Max(1d, _sourceStats.FrameRate);
        TimeSpan position = TimeSpan.FromSeconds(frame / frameRate);

        string? filter = FrameServerPipeline.TryExtractVideoFilter(getFilterArgs(), out string globalArgs, out string chain)
            ? chain
            : null;

        string[]? concatInputArgs = _isConcatInput ? ["-f", "concat", "-safe", "0"] : null;

        ImageSource sourceImage = await RunAsync(sourcePath, position, null, null, concatInputArgs, token);
        ImageSource encodedImage = await RunAsync(sourcePath, position, filter, globalArgs, concatInputArgs, token);

        return new FrameServerPreviewResult(sourceImage, encodedImage);
    }

    private async Task<ImageSource> RunAsync(
        string sourcePath,
        TimeSpan position,
        string? filter,
        string? globalArgs,
        string[]? concatInputArgs,
        CancellationToken token)
    {
        string[] args = FrameServerPipeline.BuildFFmpegBitmapPipeArgs(
            sourcePath, position, filter, globalArgs, concatInputArgs, histogramEnabled, histogramRgbEnabled,
            _sourceStats.Width, _sourceStats.Height, _sourceFormat);
        FFmpegProcessResultWithOutput result = await FFmpegProcessRunner
            .RunAsyncWithOutput(ffmpegPath, args, TimeSpan.FromMinutes(1), token)
            .ConfigureAwait(false);
        using MemoryStream output = result.Output;

        if (result.ExitCode != 0)
            throw new InvalidOperationException(
                $"ffmpeg exit code {result.ExitCode}: {FrameServerPipeline.TrimProcessMessage(result.Stderr)}");

        if (output.Length == 0)
            throw new InvalidOperationException("!preview frame");

        return FrameServerPipeline.LoadBitmap(output);
    }

    public void KillActiveProcess()
    {
        // FFmpegProcessRunner owns its process and kills it through the cancellation token.
    }

    public void AppendDebugInfo(StringBuilder builder)
    {
        FrameServerPreviewerLangProvider lang = FrameServerPreviewerLangProvider.Current;
        builder.AppendLine(string.Format(CultureInfo.CurrentCulture, lang.DebugFfmpegPath, ffmpegPath));
        if (_concatFilePaths.Length >= 2)
        {
            builder.AppendLine(string.Format(CultureInfo.CurrentCulture, lang.DebugConcatSources, _concatFilePaths.Length));
            foreach (string path in _concatFilePaths)
                builder.AppendLine($"  {path}");
        }
        builder.AppendLine();
        builder.AppendLine(lang.DebugFilterArgs);
        // No args must not look like a broken empty panel: say so instead.
        string? rawArgs = getFilterArgs();
        builder.AppendLine(string.IsNullOrWhiteSpace(rawArgs) ? $"({FilterScribeModalLangProvider.Current.EmptyText})" : rawArgs);
    }

    /// <summary>The filtered single frame invocation for <paramref name="frame"/>, grouped into a few logical lines.</summary>
    public string? GetCommandLinePreview(int frame)
    {
        if (string.IsNullOrWhiteSpace(_sourcePath)) return null;

        // Same position math as RenderAsync, so the shown command matches the frame on screen.
        double frameRate = Math.Max(1d, _sourceStats.FrameRate);
        TimeSpan position = TimeSpan.FromSeconds(frame / frameRate);

        string? rawArgs = getFilterArgs();
        string? filter = FrameServerPipeline.TryExtractVideoFilter(rawArgs, out string globalArgs, out string chain)
            ? chain
            : null;
        string[]? concatInputArgs = _isConcatInput ? ["-f", "concat", "-safe", "0"] : null;

        string[] args = FrameServerPipeline.BuildFFmpegBitmapPipeArgs(
            _sourcePath, position, filter, globalArgs, concatInputArgs, histogramEnabled, histogramRgbEnabled,
            _sourceStats.Width, _sourceStats.Height, _sourceFormat);

        // Show the video filter as FilterScribe wrote it (-filter:v / -filter_complex), not the internal -vf,
        // and keep its value quoted. With the histogram overlay the graph itself is shown as run.
        string filterOption = rawArgs != null && rawArgs.TrimStart().StartsWith("-filter_complex", StringComparison.OrdinalIgnoreCase)
            ? "-filter_complex"
            : "-filter:v";
        int filterIndex = -1;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is not ("-vf" or "-filter_complex")) continue;
            filterIndex = i;
            if (args[i] == "-vf")
            {
                args[i] = filterOption;
                if (i + 1 < args.Length) args[i + 1] = $"\"{args[i + 1]}\"";
            }
            break;
        }

        // A few logical lines only, each short enough for the debug modal so nothing soft wraps mid token:
        // exe + -hide_banner / rest of the pre input options / -i / filter / output options.
        List<string> lines = [];
        StringBuilder current = new();
        void Flush()
        {
            if (current.Length == 0) return;
            lines.Add(current.ToString());
            current.Clear();
        }
        void Append(string token)
        {
            if (current.Length > 0) current.Append(' ');
            current.Append(QuoteArgument(token));
        }

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (i == 1 || arg == "-i" || i == filterIndex || (filterIndex >= 0 && i == filterIndex + 2))
                Flush();
            if (i == 0)
            {
                Append(ffmpegPath);
                Append(arg);
                continue;
            }
            Append(arg);
        }
        Flush();

        return string.Join(Environment.NewLine, lines);
    }

    internal static string QuoteArgument(string value) =>
        value.Contains(' ') && !(value.StartsWith('"') && value.EndsWith('"'))
            ? $"\"{value}\""
            : value;

    public void Dispose()
    {
        if (_workDirectory != null)
            FrameServerPipeline.DeleteDirectoryQuietly(_workDirectory);
        GC.SuppressFinalize(this);
    }
}
