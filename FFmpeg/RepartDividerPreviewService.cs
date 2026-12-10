using System.IO;
using System.Windows.Media.Imaging;

namespace OneColumnEncoder.FFmpeg;

/// <summary>
/// Builds repart divider preview frames through ffprobe and ffmpeg.
/// </summary>
/// <remarks>
/// Requests are serialized by a render gate, and the keyframe index cache lives
/// for the lifetime of the service.
/// </remarks>
/// <param name="ffmpegPath">Path to ffmpeg.</param>
/// <param name="ffprobePath">Path to ffprobe.</param>
public sealed class RepartDividerPreviewService(string? ffmpegPath, string? ffprobePath) : IDisposable
{
    private const double KeyframeIndexWindowMarginSeconds = 30d;
    private const double KeyframeIndexWindowLeadSeconds = 0.25d;
    private const double KeyframeIndexCacheReuseToleranceSeconds = 1d;

    private readonly string? _ffmpegPath = ffmpegPath;
    private readonly string? _ffprobePath = ffprobePath;
    private readonly SemaphoreSlim _renderGate = new(1, 1);
    private readonly Lock _keyframeIndexCacheSync = new();
    private readonly Dictionary<string, KeyframeIndex> _keyframeIndexCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly CancellationTokenSource _keyframeIndexLifetimeCts = new();
    private bool _disposed;

    /// <summary>
    /// Builds the preview frames for the selected divider.
    /// </summary>
    /// <param name="analysis">Active repart plan.</param>
    /// <param name="selectedFrame">Selected divider frame.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Rendered preview frames and status text.</returns>
    public async Task<RepartDividerPreviewResult> BuildAsync(
        RepartPlanM analysis,
        long selectedFrame,
        CancellationToken token)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(_ffmpegPath) || !File.Exists(_ffmpegPath))
            return new([], RepartLangProvider.Current["DividerPreviewFFmpegMissing"]);

        await _renderGate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await RenderRequestAsync(analysis, selectedFrame, token).ConfigureAwait(false);
        }
        finally { _renderGate.Release(); }
    }

    /// <summary>
    /// Renders a 7-frame preview strip around the selected divider frame.
    /// </summary>
    /// <param name="analysis">Active repart plan</param>
    /// <param name="selectedFrame">Selected divider frame</param>
    /// <param name="token">Cancel token</param>
    /// <returns>Rendered preview frames and status text</returns>
    /// <exception cref="InvalidOperationException"></exception>
    private async Task<RepartDividerPreviewResult> RenderRequestAsync(RepartPlanM analysis, long selectedFrame, CancellationToken token)
    {
        if (analysis.TotalFrames <= 0)
            throw new InvalidOperationException(RepartLangProvider.Current["DividerPreviewSourceDataMissing"]);

        // Initialize frame window
        long windowFirst = Math.Max(0, selectedFrame - 3);
        long windowLast = Math.Min(analysis.TotalFrames - 1, selectedFrame + 3);
        double frameRate = (double)analysis.FrameRateNumerator / analysis.FrameRateDenominator;
        double frameDuration = (double)analysis.FrameRateDenominator / analysis.FrameRateNumerator;

        // The 7 preview frames: L3, L2, L1, selected, R1, R2, R3
        List<RepartDividerPreviewFrame> frames = [];
        // Finder of the L3-R3 frames from src video
        List<RepartSourceM> overlapping = [.. analysis.Sources
            .Where(source => source.LastFrame >= windowFirst && source.FirstFrame <= windowLast)
            .OrderBy(source => source.FirstFrame)];

        foreach (RepartSourceM src in overlapping)
        {
            token.ThrowIfCancellationRequested();
            string sourcePath;
            try { sourcePath = Path.GetFullPath(src.FilePath); }
            catch (Exception) { continue; }

            if (!File.Exists(sourcePath)) continue;

            RepartSourceM normalizedSource = src with { FilePath = sourcePath };

            await AddSourceFramesAsync(
                normalizedSource,
                windowFirst,
                windowLast,
                frameRate,
                frameDuration,
                frames,
                token).ConfigureAwait(false);
        }

        if (frames.Count == 0)
            throw new InvalidOperationException(RepartLangProvider.Current["DividerPreviewFrameFileMissing"]);

        string sourceName = analysis.Sources
            .Where(source => selectedFrame >= source.FirstFrame && selectedFrame <= source.LastFrame)
            .Select(source => source.DisplayName)
            .FirstOrDefault() ?? "?";

        return new RepartDividerPreviewResult(
            frames,
            string.Format(
                RepartLangProvider.Current["DividerStatus"],
                sourceName,
                selectedFrame,
                frames.Count));
    }

    private async Task AddSourceFramesAsync(
        RepartSourceM src,
        long windowFirst,
        long windowLast,
        double frameRate,
        double frameDuration,
        List<RepartDividerPreviewFrame> frames,
        CancellationToken token)
    {
        long relFirst = Math.Max(0, Math.Max(windowFirst, src.FirstFrame) - src.FirstFrame);
        long relLast = Math.Max(relFirst, Math.Min(src.LastFrame, windowLast) - src.FirstFrame);

        double sourceStartTime = TryGetSourceStartTime(src.RawJson) ?? 0d;
        double targetTime = sourceStartTime + relFirst * frameDuration;

        KeyframeIndex? index = await BuildKeyframeIndexAsync(src, targetTime, frameRate, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();

        double keyframeTime = 0d;
        bool canSeek = index != null
            && index.TryFindNearestBefore(targetTime, out keyframeTime);
        long keyframeFrame = canSeek
            ? Math.Max(0, (long)Math.Round(
                (keyframeTime - sourceStartTime) / frameDuration,
                MidpointRounding.AwayFromZero))
            : 0;

        await AddSourceFramesFromPipeAsync(
            src,
            relFirst,
            relLast,
            windowFirst,
            windowLast,
            canSeek,
            keyframeTime,
            keyframeFrame,
            frames,
            token).ConfigureAwait(false);
    }

    private async Task AddSourceFramesFromPipeAsync(
        RepartSourceM src,
        long relFirst,
        long relLast,
        long windowFirst,
        long windowLast,
        bool canSeek,
        double keyframeTime,
        long keyframeFrame,
        List<RepartDividerPreviewFrame> frames,
        CancellationToken token)
    {
        string[] args = !canSeek
            ? BuildSourceFramePipeArgs(src.FilePath, relFirst, relLast)
            : BuildSourceFramePipeSeekArgs(
                src.FilePath,
                keyframeTime,
                relFirst - keyframeFrame,
                relLast - keyframeFrame);

        FFmpegProcessResultWithOutput result = await FFmpegProcessRunner
            .RunAsyncWithOutput(_ffmpegPath!, args, TimeSpan.FromMinutes(1), token)
            .ConfigureAwait(false);
        token.ThrowIfCancellationRequested();

        using MemoryStream output = result.Output;
        if (result.ExitCode != 0)
        {
            string detail = string.IsNullOrWhiteSpace(result.Stderr)
                ? $"ffmpeg exited with code {result.ExitCode}."
                : result.Stderr.Trim();
            throw new InvalidOperationException(detail);
        }

        List<byte[]> bmpFrames = SplitBmpFrames(output);
        if (bmpFrames.Count == 0)
        {
            string detail = string.IsNullOrWhiteSpace(result.Stderr)
                ? "ffmpeg produced no preview frames."
                : result.Stderr.Trim();
            throw new InvalidOperationException(detail);
        }
        for (int i = 0; i < bmpFrames.Count; i++)
        {
            long frameNumber = src.FirstFrame + relFirst + i;
            if (frameNumber < windowFirst || frameNumber > windowLast) continue;
            frames.Add(new RepartDividerPreviewFrame(
                frameNumber,
                DecodeBmpFrame(bmpFrames[i])));
        }
    }

    /// <summary>
    /// Releases cached preview state and temporary files.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _keyframeIndexLifetimeCts.Cancel();
        DisposeKeyframeIndexCache();
        _keyframeIndexLifetimeCts.Dispose();
        _renderGate.Dispose();
        // No GC.SuppressFinalize(this) here since there is no unmanaged resources
    }

    private async Task<KeyframeIndex?> BuildKeyframeIndexAsync(
        RepartSourceM source,
        double targetTime,
        double frameRate,
        CancellationToken token,
        bool widenWindow = false)
    {
        double margin = widenWindow ? KeyframeIndexWindowMarginSeconds * 2d : KeyframeIndexWindowMarginSeconds;
        double windowStart = Math.Max(0d, targetTime - margin);
        double windowEnd = targetTime + KeyframeIndexWindowLeadSeconds;

        KeyframeIndex? cached;
        lock (_keyframeIndexCacheSync)
            _keyframeIndexCache.TryGetValue(source.FilePath, out cached);

        if (cached != null && cached.CoversRange(windowStart, windowEnd, KeyframeIndexCacheReuseToleranceSeconds))
        {
            try
            {
                await cached.Completion.WaitAsync(token).ConfigureAwait(false);
                return cached.Count > 0 ? cached : null;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                if (RemoveCachedKeyframeIndex(source.FilePath, cached))
                    cached.Dispose();
                return null;
            }
        }

        if (string.IsNullOrWhiteSpace(_ffprobePath) || !File.Exists(_ffprobePath))
            return null;

        if (cached != null)
        {
            if (RemoveCachedKeyframeIndex(source.FilePath, cached))
                cached.Dispose();
        }

        KeyframeIndex index;
        try
        {
            await WarmSourceWindowCacheAsync(source, targetTime, margin, frameRate, token).ConfigureAwait(false);
            index = KeyframeIndex.Start(
                _ffprobePath,
                source.FilePath,
                _keyframeIndexLifetimeCts.Token,
                windowStart,
                windowEnd);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return null;
        }

        lock (_keyframeIndexCacheSync)
        {
            if (_keyframeIndexCache.TryGetValue(source.FilePath, out cached))
            {
                index.Dispose();
                index = cached;
            }
            else
            {
                _keyframeIndexCache[source.FilePath] = index;
            }
        }

        if (!ReferenceEquals(index, cached))
        {
            _ = index.Completion.ContinueWith(task =>
            {
                if (task.IsCanceled)
                {
                    RemoveCachedKeyframeIndex(source.FilePath, index);
                }
                else if (task.IsFaulted)
                {
                    if (RemoveCachedKeyframeIndex(source.FilePath, index))
                        index.Dispose();
                }
            }, TaskScheduler.Default);
        }

        try
        {
            await index.Completion.WaitAsync(token).ConfigureAwait(false);

            if (index.Count == 0)
            {
                if (RemoveCachedKeyframeIndex(source.FilePath, index))
                    index.Dispose();
                if (!widenWindow && windowStart > 0d)
                    return await BuildKeyframeIndexAsync(
                        source, targetTime, frameRate, token, widenWindow: true).ConfigureAwait(false);

                return null;
            }

            return index;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return index;
        }
        catch
        {
            if (RemoveCachedKeyframeIndex(source.FilePath, index))
                index.Dispose();
            return null;
        }
    }

    private void DisposeKeyframeIndexCache()
    {
        foreach (KeyframeIndex index in ClearKeyframeIndexCache())
            index.Dispose();
    }

    private KeyframeIndex[] ClearKeyframeIndexCache()
    {
        lock (_keyframeIndexCacheSync)
        {
            KeyframeIndex[] indexes = [.. _keyframeIndexCache.Values];
            _keyframeIndexCache.Clear();
            return indexes;
        }
    }

    private bool RemoveCachedKeyframeIndex(string filePath, KeyframeIndex index)
    {
        lock (_keyframeIndexCacheSync)
        {
            if (!_keyframeIndexCache.TryGetValue(filePath, out KeyframeIndex? cached)
                || !ReferenceEquals(cached, index))
                return false;

            _keyframeIndexCache.Remove(filePath);
            return true;
        }
    }

    private static async Task WarmSourceWindowCacheAsync(
        RepartSourceM source,
        double targetTime,
        double margin,
        double frameRate,
        CancellationToken token)
    {
        try
        {
            long fileLength = source.FileLength;
            if (fileLength <= 0 || source.FrameCount <= 0) return;

            if (!(frameRate > 0d)) return;

            double duration = source.FrameCount / frameRate;
            if (!(duration > 0d)) return;

            double startSec = Math.Max(0d, targetTime - margin);
            double endSec = Math.Min(duration, targetTime + 1d);
            if (endSec <= startSec) return;

            long startByte = (long)(startSec / duration * fileLength);
            long endByte = Math.Min(fileLength, (long)(endSec / duration * fileLength));
            if (endByte <= startByte) return;

            using FileStream stream = new(
                source.FilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite,
                1 << 20,
                FileOptions.SequentialScan);
            if (startByte > 0) stream.Seek(startByte, SeekOrigin.Begin);

            long remaining = endByte - startByte;
            byte[] buffer = new byte[1 << 20];
            while (remaining > 0)
            {
                token.ThrowIfCancellationRequested();
                int read = await stream.ReadAsync(
                    buffer.AsMemory(0, (int)Math.Min(buffer.Length, remaining)),
                    token).ConfigureAwait(false);
                if (read <= 0) break;
                remaining -= read;
            }
        }
        catch { }
    }

    private static double? TryGetSourceStartTime(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return null;

        try
        {
            using JsonDocument document = JsonDocument.Parse(rawJson);
            if (document.RootElement.TryGetProperty("streams", out JsonElement streams)
                && streams.ValueKind == JsonValueKind.Array
                && streams.GetArrayLength() > 0)
            {
                double? streamStart = TryGetJsonDouble(streams[0], "start_time");
                if (streamStart != null) return streamStart;
            }

            if (document.RootElement.TryGetProperty("format", out JsonElement format))
                return TryGetJsonDouble(format, "start_time");
        }
        catch (JsonException) { }

        return null;
    }

    private static double? TryGetJsonDouble(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
            return number;
        if (value.ValueKind == JsonValueKind.String
            && double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double text))
            return text;
        return null;
    }

    private static string[] BuildSourceFramePipeArgs(
        string sourceVideoPath,
        long firstFrame,
        long lastFrame,
        int targetHeight = 480,
        string scaleFlags = "lanczos")
    {
        long safeFirstFrame = Math.Max(0, firstFrame);
        long safeLastFrame = Math.Max(safeFirstFrame, lastFrame);
        return
        [
            "-hide_banner",
            "-y",
            "-strict",
            "unofficial",
            "-i",
            sourceVideoPath,
            "-vf",
            $"select=between(n\\,{safeFirstFrame}\\,{safeLastFrame}),scale=-2:{Math.Max(1, targetHeight)}:flags={scaleFlags}",
            "-fps_mode",
            "passthrough",
            "-frames:v",
            (safeLastFrame - safeFirstFrame + 1).ToString(CultureInfo.InvariantCulture),
            "-f",
            "image2pipe",
            "-c:v",
            "bmp",
            "pipe:1"
        ];
    }

    private static string[] BuildSourceFramePipeSeekArgs(
        string sourceVideoPath,
        double keyframeTime,
        long firstOffsetFrame,
        long lastOffsetFrame,
        int targetHeight = 480,
        string scaleFlags = "lanczos")
    {
        long safeFirstOffset = Math.Max(0, firstOffsetFrame);
        long safeLastOffset = Math.Max(safeFirstOffset, lastOffsetFrame);
        long frameCount = safeLastOffset - safeFirstOffset + 1;
        string keyframeTimestamp = FormatSeekSeconds(keyframeTime);
        return
        [
            "-hide_banner",
            "-y",
            "-strict",
            "unofficial",
            "-ss",
            keyframeTimestamp,
            "-seek_timestamp",
            "1",
            "-i",
            sourceVideoPath,
            "-vf",
            $"select=between(n\\,{safeFirstOffset}\\,{safeLastOffset}),scale=-2:{Math.Max(1, targetHeight)}:flags={scaleFlags}",
            "-fps_mode",
            "passthrough",
            "-frames:v",
            frameCount.ToString(CultureInfo.InvariantCulture),
            "-f",
            "image2pipe",
            "-c:v",
            "bmp",
            "pipe:1"
        ];
    }

    private static string FormatSeekSeconds(double seconds) =>
        Math.Max(0d, seconds).ToString("0.######", CultureInfo.InvariantCulture);

    private static List<byte[]> SplitBmpFrames(MemoryStream stream)
    {
        byte[] buffer = stream.ToArray();
        List<byte[]> frames = [];
        int offset = 0;
        while (TryReadBmp(buffer, ref offset, out byte[] frame))
            frames.Add(frame);
        return frames;
    }

    private static bool TryReadBmp(byte[] buffer, ref int offset, out byte[] frame)
    {
        frame = [];
        if (offset + 6 > buffer.Length
            || buffer[offset] != (byte)'B'
            || buffer[offset + 1] != (byte)'M')
            return false;

        uint fileSize = ReadLittleEndianUInt32(buffer, offset + 2);
        if (fileSize < 54 || offset + fileSize > buffer.Length)
            return false;

        int cursor = offset + (int)fileSize;
        frame = buffer[offset..cursor];
        offset = cursor;
        return true;
    }

    private static uint ReadLittleEndianUInt32(byte[] buffer, int offset) =>
        (uint)(buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16) | (buffer[offset + 3] << 24));

    private static BitmapImage DecodeBmpFrame(byte[] frame)
    {
        using MemoryStream stream = new(frame);
        BitmapImage bitmap = new();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

}

/// <summary>
/// One frame in a repart divider preview strip.
/// </summary>
public sealed record RepartDividerPreviewFrame(
    long Frame,
    ImageSource FrameImage);

/// <summary>
/// Result produced by repart divider preview rendering.
/// </summary>
public sealed record RepartDividerPreviewResult(
    IReadOnlyList<RepartDividerPreviewFrame> Frames,
    string StatusText);
