using System.IO;

namespace OneColumnEncoder.Pipeline;

/// <summary>
/// Frame server flavour the preview panel renders from.
/// It only selects which <see cref="IFrameServerPreviewRunner"/> runs, the panel and view model are shared.
/// </summary>
public enum FrameServerKind
{
    VapourSynth,
    AviSynth,
    FFmpeg,
}

/// <summary>
/// Preview window titles, kept hardcoded in English on purpose, see the LangProviderBase guidelines.
/// </summary>
public static class FrameServerTitles
{
    public const string VapourSynth = "VapourSynth Preview";
    public const string AviSynth = "AviSynth Preview";
    public const string FFmpeg = "FFmpeg Filter Preview";

    public static string For(FrameServerKind kind) => kind switch
    {
        FrameServerKind.AviSynth => AviSynth,
        FrameServerKind.FFmpeg => FFmpeg,
        _ => VapourSynth,
    };
}

/// <summary>
/// A/B frames for one position. Null means the frame server produced no usable output for that stage.
/// </summary>
public sealed record FrameServerPreviewResult(ImageSource? SourceImage, ImageSource? EncodedImage);

/// <summary>
/// Thrown when a frame server process exits with a non zero code.
/// The message is kept language independent; the view model localizes it.
/// </summary>
public sealed class FrameServerProcessException(string toolName, int exitCode)
    : Exception($"{toolName} exit code {exitCode}")
{
    public string ToolName { get; } = toolName;
    public int ExitCode { get; } = exitCode;
}

/// <summary>
/// Everything the shared preview view model needs from vspipe, avs2yuv/avs2pipemod or ffmpeg.
/// </summary>
public interface IFrameServerPreviewRunner : IDisposable
{
    FrameServerKind Kind { get; }

    /// <summary>Frame size known before the first render, 0 when unknown.</summary>
    int FrameWidth { get; }

    /// <summary>Frame size known before the first render, 0 when unknown.</summary>
    int FrameHeight { get; }

    /// <summary>Window title, kept hardcoded in English on purpose, see LangProviderBase guidelines.</summary>
    string WindowTitle { get; }

    /// <summary>Null when everything needed is available, otherwise a short marker shown as the status text.</summary>
    string? Validate();

    /// <summary>Rebuilds the script files for a newly selected video source.</summary>
    void RefreshScripts(string sourcePath);

    /// <summary>Renders the A/B pair of <paramref name="frame"/>. Log output is pushed through <paramref name="logSink"/>.</summary>
    Task<FrameServerPreviewResult> RenderAsync(int frame, Action<string> logSink, CancellationToken token);

    /// <summary>Stops the running frame server process, if any.</summary>
    void KillActiveProcess();

    /// <summary>Frame server specific section of the frame data debug modal.</summary>
    void AppendDebugInfo(StringBuilder builder);

    /// <summary>
    /// Full command line of the frame server invocation for <paramref name="frame"/>, shown at the
    /// top of the frame data debug modal. Null when the runner does not run a copyable command.
    /// </summary>
    string? GetCommandLinePreview(int frame) => null;
}

/// <summary>
/// Shared process handling for the file/pipe based frame servers (vspipe, avs2yuv, avs2pipemod):
/// a single log buffer pushed as snapshots to the UI, and one stdout/stderr reader that understands
/// in-place progress updates written with a bare carriage return.
/// </summary>
public abstract class FrameServerProcessRunnerBase : IFrameServerPreviewRunner
{
    private readonly Lock _logLock = new();
    private readonly StringBuilder _logBuilder = new();
    private readonly SynchronizationContext? _uiContext = SynchronizationContext.Current;
    private Action<string> _logSink = static _ => { };
    private bool _logFlushPending;
    private Process? _activeProcess;

    public abstract FrameServerKind Kind { get; }
    public abstract int FrameWidth { get; }
    public abstract int FrameHeight { get; }
    public abstract string WindowTitle { get; }

    public virtual string? Validate() => null;

    public abstract void RefreshScripts(string sourcePath);

    public abstract void AppendDebugInfo(StringBuilder builder);

    /// <summary>
    /// Virtual so process-based runners can override: a matching public method in a derived class
    /// does not override a default interface member on its own.
    /// </summary>
    public virtual string? GetCommandLinePreview(int frame) => null;

    /// <summary>One render pass: the log buffer is scoped to it, every frame server starts from an empty log.</summary>
    public async Task<FrameServerPreviewResult> RenderAsync(int frame, Action<string> logSink, CancellationToken token)
    {
        _logSink = logSink;
        ResetLog();
        return await RenderFrameAsync(frame, token);
    }

    protected abstract Task<FrameServerPreviewResult> RenderFrameAsync(int frame, CancellationToken token);

    protected void ResetLog()
    {
        lock (_logLock)
        {
            _logBuilder.Clear();
            _logFlushPending = false;
        }

        PushLog();
    }

    /// <summary>
    /// Appends one line to the log and schedules a single UI update per burst of lines.
    /// </summary>
    /// <returns>true: the line reached the buffer; false: filtered out</returns>
    protected bool AppendLog(string? line, bool overwritePreviousLine = false)
    {
        if (string.IsNullOrWhiteSpace(line)) return false;

        string normalized = line.Replace("\0", string.Empty, StringComparison.Ordinal).TrimEnd();
        if (string.IsNullOrWhiteSpace(normalized) || !IsUsefulLogLine(normalized)) return false;

        bool scheduleFlush;
        lock (_logLock)
        {
            // In-place progress (e.g. "Creating lwi index file 12%") replaces the previous line.
            if (overwritePreviousLine && _logBuilder.Length > 0)
                RemoveLastLogLine();

            if (_logBuilder.Length > 0)
                _logBuilder.Append('\n');
            _logBuilder.Append(normalized);
            scheduleFlush = !_logFlushPending;
            _logFlushPending = true;
        }

        if (scheduleFlush)
            RunOnUi(PushLog);
        return true;
    }

    /// <summary>Drops tool chatter before it reaches the log panel.</summary>
    protected virtual bool IsUsefulLogLine(string line) => true;

    private void RemoveLastLogLine()
    {
        int lastLineBreak = _logBuilder.ToString().LastIndexOf('\n');
        _logBuilder.Length = lastLineBreak < 0 ? 0 : lastLineBreak;
    }

    private void PushLog()
    {
        string snapshot;
        lock (_logLock)
        {
            snapshot = _logBuilder.ToString();
            _logFlushPending = false;
        }

        _logSink(snapshot);
    }

    /// <summary>
    /// Runs one frame server invocation.
    /// </summary>
    /// <param name="pipeStdoutToFile">true when stdout carries the y4m stream, false when the tool only logs to it</param>
    protected async Task RunProcessAsync(
        ProcessStartInfo startInfo,
        string toolName,
        bool pipeStdoutToFile,
        string? outputPath,
        CancellationToken token)
    {
        using Process process = new() { StartInfo = startInfo, EnableRaisingEvents = true };
        _activeProcess = process;

        using CancellationTokenRegistration killRegistration = token.Register(() => FrameServerPipeline.TryKillProcess(process));
        try
        {
            process.Start();

            Task stdoutTask = pipeStdoutToFile
                ? CopyStdoutToFileAsync(process, outputPath!, token)
                : ReadStreamAsync(process.StandardOutput, token);
            Task stderrTask = ReadStreamAsync(process.StandardError, token);

            await process.WaitForExitAsync(token);
            await Task.WhenAll(stdoutTask, stderrTask);

            if (process.ExitCode != 0)
                throw new FrameServerProcessException(toolName, process.ExitCode);
        }
        catch (OperationCanceledException)
        {
            FrameServerPipeline.TryKillProcess(process);
            throw;
        }
        finally
        {
            _activeProcess = null;
        }
    }

    private static async Task CopyStdoutToFileAsync(Process process, string outputPath, CancellationToken token)
    {
        using FileStream output = File.Create(outputPath);
        await process.StandardOutput.BaseStream.CopyToAsync(output, token).ConfigureAwait(false);
    }

    /// <summary>
    /// Splits a log stream on \n, treating a bare \r as an in-place update of the previous line
    /// (avs2yuv writes its lwi progress that way, vspipe writes its frame progress that way).
    /// </summary>
    private async Task ReadStreamAsync(StreamReader reader, CancellationToken token)
    {
        try
        {
            char[] buffer = new char[4096];
            StringBuilder lineBuilder = new();
            string? pendingCarriageReturnLine = null;
            bool previousWasCarriageReturnUpdate = false;

            while (!token.IsCancellationRequested)
            {
                int charsRead = await reader.ReadAsync(buffer.AsMemory(0, buffer.Length), token).ConfigureAwait(false);
                if (charsRead == 0) break;

                for (int i = 0; i < charsRead; i++)
                {
                    char ch = buffer[i];
                    if (pendingCarriageReturnLine != null)
                    {
                        if (ch == '\n')
                        {
                            AppendLog(pendingCarriageReturnLine, overwritePreviousLine: false);
                            pendingCarriageReturnLine = null;
                            previousWasCarriageReturnUpdate = false;
                            continue;
                        }

                        if (AppendLog(pendingCarriageReturnLine, overwritePreviousLine: previousWasCarriageReturnUpdate))
                            previousWasCarriageReturnUpdate = true;
                        pendingCarriageReturnLine = null;
                    }

                    if (ch == '\r')
                    {
                        pendingCarriageReturnLine = lineBuilder.ToString();
                        lineBuilder.Clear();
                        continue;
                    }

                    if (ch == '\n')
                    {
                        AppendLog(lineBuilder.ToString(), overwritePreviousLine: false);
                        lineBuilder.Clear();
                        previousWasCarriageReturnUpdate = false;
                        continue;
                    }

                    lineBuilder.Append(ch);
                }
            }

            if (pendingCarriageReturnLine != null)
                AppendLog(pendingCarriageReturnLine, overwritePreviousLine: previousWasCarriageReturnUpdate);
            if (lineBuilder.Length > 0)
                AppendLog(lineBuilder.ToString(), overwritePreviousLine: false);
        }
        catch (OperationCanceledException) { }
        catch (IOException) { }
    }

    public void KillActiveProcess()
    {
        if (_activeProcess != null)
            FrameServerPipeline.TryKillProcess(_activeProcess);
    }

    protected void RunOnUi(Action action)
    {
        if (_uiContext == null || SynchronizationContext.Current == _uiContext)
        {
            action();
            return;
        }

        _uiContext.Post(static state => ((Action)state!).Invoke(), action);
    }

    public virtual void Dispose()
    {
        KillActiveProcess();
        GC.SuppressFinalize(this);
    }
}
