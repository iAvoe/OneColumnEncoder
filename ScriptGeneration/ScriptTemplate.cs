namespace OneColumnEncoder.ScriptGeneration;

public static class ScriptTemplate
{
    private static string? BuildAvsCacheDirArgument()
    {
        string? cacheDirectory = LwiCacheDirectoryProvider.EnsureDirectory();
        return cacheDirectory is null
            ? null
            : $", cachedir=\"{cacheDirectory.Replace("\"", "\"\"")}\"";
    }

    private static string? BuildVpyCacheDirArgument()
    {
        string? cacheDirectory = LwiCacheDirectoryProvider.EnsureDirectory();
        return cacheDirectory is null
            ? null
            : $", cachedir=r\"{cacheDirectory}\"";
    }

    public static string BuildAvsSourceLine(string srcPath, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        string arguments = $"\"{srcPath}\"{BuildAvsCacheDirArgument()}";
        if (fpsnum > 0 && fpsden > 0)
            arguments += $", fpsnum={fpsnum}, fpsden={fpsden}";
        if (!string.IsNullOrWhiteSpace(sourceFormat))
            arguments += $", format=\"{sourceFormat}\"";
        return LsmashPluginPathProvider.WithAvsLoadPlugin($"LWLibavVideoSource({arguments})");
    }

    public static string BuildVpySourceHeader(string srcPath, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        string arguments = $"source=r\"{srcPath}\"{BuildVpyCacheDirArgument()}";
        if (fpsnum > 0 && fpsden > 0)
            arguments += $", fpsnum={fpsnum}, fpsden={fpsden}";
        if (!string.IsNullOrWhiteSpace(sourceFormat))
            arguments += $", format=\"{sourceFormat}\"";
        return $"import vapoursynth as vs\r\ncore = vs.core\r\n{LsmashPluginPathProvider.BuildVpyLoadPluginSection()}src = core.lsmas.LWLibavSource({arguments})";
    }

    public static string BuildAvsExportScript(string srcPath, string avsPrefix2, string avsSuffix, string userInput = "", int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        string content = string.IsNullOrEmpty(userInput)
            ? $"{avsPrefix2}\r\n\r\n{avsSuffix}"
            : $"{avsPrefix2}\r\n{userInput}\r\n{avsSuffix}";
        return $"{BuildAvsSourceLine(srcPath, fpsnum, fpsden, sourceFormat)}\r\n{content}";
    }

    public static string BuildVpyExportScript(string srcPath, string vpyPrefix2, string vpySuffix, string userInput = "", int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        string content = string.IsNullOrEmpty(userInput)
            ? $"\r\n{vpyPrefix2}\r\n\r\n{vpySuffix}"
            : $"\r\n{vpyPrefix2}\r\n{userInput}\r\n{vpySuffix}";
        return $"{BuildVpySourceHeader(srcPath, fpsnum, fpsden, sourceFormat)}{content}";
    }

    public static string BuildAvsInOutSection(string srcPath, string avsPrefix2, string avsSuffix, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
        => $"{BuildAvsSourceLine(srcPath, fpsnum, fpsden, sourceFormat)}\r\n{avsPrefix2}\r\n\r\n{avsSuffix}";

    public static string BuildVpyInOutSection(string srcPath, string vpyPrefix2, string vpySuffix, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
        => $"{BuildVpySourceHeader(srcPath, fpsnum, fpsden, sourceFormat)}\r\n{vpyPrefix2}\r\n\r\n{vpySuffix}";

    public static string BuildAvsEditorScript(string srcPath, string avsPrefix2, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
        => $"{BuildAvsSourceLine(srcPath, fpsnum, fpsden, sourceFormat)}\r\n{avsPrefix2}\r\n{userInput}";

    public static string BuildVpyEditorScript(string srcPath, string vpyPrefix2, string vpySuffix, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
        => $"{BuildVpySourceHeader(srcPath, fpsnum, fpsden, sourceFormat)}\r\n{vpyPrefix2}\r\n{userInput}\r\n{vpySuffix}";

    public static string BuildConcatAvsSourceHeader(string[] filePaths, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        if (filePaths.Length < 2)
            throw new ArgumentException("Concat script generation requires at least two source paths.", nameof(filePaths));

        // Build an AviSynth header that assigns each concat segment to its own source variable.
        string BuildSource(string path)
        {
            string arguments = $"\"{path.Replace("\"", "\"\"")}\"{BuildAvsCacheDirArgument()}";
            if (fpsnum > 0 && fpsden > 0)
                arguments += $", fpsnum={fpsnum}, fpsden={fpsden}";
            if (!string.IsNullOrWhiteSpace(sourceFormat))
                arguments += $", format=\"{sourceFormat}\"";
            return $"LWLibavVideoSource({arguments})";
        }

        List<string> lines =
        [
            LsmashPluginPathProvider.BuildAvsLoadPluginLine(),
            $"v1 = {BuildSource(filePaths[0])}",
            $"v2 = {BuildSource(filePaths[1])}"
        ];

        for (int i = 2; i < filePaths.Length; i++)
            lines.Add($"v{i + 1} = {BuildSource(filePaths[i])}");

        // Stitch the individual segment variables into one concat source.
        // AVS doesn't have the "src = " prefix, do not add it
        lines.Add($"{string.Join(" ++ ", Enumerable.Range(1, filePaths.Length).Select(i => $"v{i}"))}");
        return string.Join("\r\n", lines);
    }

    public static string BuildConcatVpySourceHeader(string[] filePaths, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        if (filePaths.Length < 2)
            throw new ArgumentException("Concat script generation requires at least two source paths.", nameof(filePaths));

        List<string> lines =
        [
            "import vapoursynth as vs",
            "core = vs.core"
        ];

        if (!LsmashPluginPathProvider.VapourSynthHasLsmashPlugin)
            lines.Add(LsmashPluginPathProvider.BuildVpyLoadPluginLine());

        lines.Add("video_files = [");

        lines.Add($"    r\"{filePaths[0]}\",");
        lines.Add($"    r\"{filePaths[1]}\"{(filePaths.Length == 2 ? "]" : ",")}");

        for (int i = 2; i < filePaths.Length; i++)
            lines.Add($"    r\"{filePaths[i]}\"{(i == filePaths.Length - 1 ? "]" : ",")}");

        string lwlibavArguments = $"source=f{BuildVpyCacheDirArgument()}";
        if (fpsnum > 0 && fpsden > 0)
            lwlibavArguments += $", fpsnum={fpsnum}, fpsden={fpsden}";
        if (!string.IsNullOrWhiteSpace(sourceFormat))
            lwlibavArguments += $", format=\"{sourceFormat}\"";
        string lwlibavCall = $"core.lsmas.LWLibavSource({lwlibavArguments})";
        lines.Add($"clips = [{lwlibavCall} for f in video_files]");
        lines.Add("src = core.std.Splice(clips=clips)");
        return string.Join("\r\n", lines);
    }

    public static string BuildConcatFfmpegFileList(string[] filePaths) =>
        OneColumnEncoder.ConcatManagement.ConcatFileListGenerator.BuildFileListContent(filePaths);

    public static string BuildConcatAvsExportScript(string[] filePaths, string avsPrefix2, string avsSuffix, string userInput = "", int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        // Reuse the concat AviSynth source header, then append the user script body.
        string content = string.IsNullOrEmpty(userInput)
            ? $"{avsPrefix2}\r\n\r\n{avsSuffix}"
            : $"{avsPrefix2}\r\n{userInput}\r\n{avsSuffix}";
        return $"{BuildConcatAvsSourceHeader(filePaths, fpsnum, fpsden, sourceFormat)}\r\n{content}";
    }

    public static string BuildConcatVpyExportScript(string[] filePaths, string vpyPrefix2, string vpySuffix, string userInput = "", int fpsnum = 0, int fpsden = 0, string? sourceFormat = null)
    {
        string content = string.IsNullOrEmpty(userInput)
            ? $"\r\n{vpyPrefix2}\r\n\r\n{vpySuffix}"
            : $"\r\n{vpyPrefix2}\r\n{userInput}\r\n{vpySuffix}";
        return $"{BuildConcatVpySourceHeader(filePaths, fpsnum, fpsden, sourceFormat)}{content}";
    }

    public static string BuildVpyPreviewScript(string srcPath, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false)
        => BuildVpyPreviewScriptBody(BuildVpySourceHeader(srcPath, fpsnum, fpsden, sourceFormat), userInput, histogramEnabled);

    /// <summary>
    /// Concat preview counterpart of <see cref="BuildVpyPreviewScript"/>: the whole spliced clip is the
    /// preview source, so a frame index taken from the concat total frame count stays inside the clip
    /// instead of falling off the end of the first segment.
    /// </summary>
    public static string BuildConcatVpyPreviewScript(string[] filePaths, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false)
        => BuildVpyPreviewScriptBody(BuildConcatVpySourceHeader(filePaths, fpsnum, fpsden, sourceFormat), userInput, histogramEnabled);

    private static string BuildVpyPreviewScriptBody(string header, string userInput, bool histogramEnabled)
    {
        // With the histogram on, output 0 is set inside the overlay section so the source
        // frame gets its own histogram too (A/B bar moves compare the two histograms).
        string previewInsert = histogramEnabled
            ? "\r\nref = src"
            : "\r\nref = src\r\nsrc.set_output(0)";
        string suffix = "\r\n# ...force src as the B preview output, so A/B preview can display output 1...\r\nsrc.set_output(1)";
        string histogramSection = histogramEnabled
            ? $"\r\n{HistogramOverlayScriptProvider.BuildVpyHistogramScript()}"
            : string.Empty;

        string content = string.IsNullOrWhiteSpace(userInput)
            ? $"{previewInsert}\r\n# (no user filters){histogramSection}\r\n{suffix}"
            : $"{previewInsert}\r\n{userInput.Trim()}{histogramSection}\r\n{suffix}";

        return $"{header}{content}";
    }

    public static string BuildAvsPreviewScript(string srcPath, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false, bool histogramRgbEnabled = false)
        => BuildAvsPreviewScriptBody(BuildAvsSourceLine(srcPath, fpsnum, fpsden, sourceFormat), userInput, histogramEnabled, histogramRgbEnabled);

    /// <summary>
    /// Concat preview counterpart of <see cref="BuildAvsPreviewScript"/>, splicing every segment so the
    /// frame index of the concat timeline resolves.
    /// </summary>
    public static string BuildConcatAvsPreviewScript(string[] filePaths, string userInput, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false, bool histogramRgbEnabled = false)
        => BuildAvsPreviewScriptBody(BuildConcatAvsSourceHeader(filePaths, fpsnum, fpsden, sourceFormat), userInput, histogramEnabled, histogramRgbEnabled);

    private static string BuildAvsPreviewScriptBody(string source, string userInput, bool histogramEnabled, bool histogramRgbEnabled)
    {
        string body = string.IsNullOrWhiteSpace(userInput)
            ? $"{source}\r\n# (no user filters)"
            : $"{source}\r\n{userInput.Trim()}";
        return histogramEnabled
            ? HistogramOverlayScriptProvider.BuildAvsHistogramScript(body, histogramRgbEnabled)
            : body;
    }

    /// <summary>
    /// Source (A) side of the AviSynth preview: the unfiltered source clip, with the same optional
    /// histogram overlay so A/B compares the source and filtered histograms.
    /// </summary>
    public static string BuildAvsPreviewSourceScript(string srcPath, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false, bool histogramRgbEnabled = false)
        => BuildAvsPreviewSourceScriptBody(BuildAvsSourceLine(srcPath, fpsnum, fpsden, sourceFormat), histogramEnabled, histogramRgbEnabled);

    /// <summary>Concat counterpart of <see cref="BuildAvsPreviewSourceScript"/> for the spliced timeline.</summary>
    public static string BuildConcatAvsPreviewSourceScript(string[] filePaths, int fpsnum = 0, int fpsden = 0, string? sourceFormat = null, bool histogramEnabled = false, bool histogramRgbEnabled = false)
        => BuildAvsPreviewSourceScriptBody(BuildConcatAvsSourceHeader(filePaths, fpsnum, fpsden, sourceFormat), histogramEnabled, histogramRgbEnabled);

    private static string BuildAvsPreviewSourceScriptBody(string source, bool histogramEnabled, bool histogramRgbEnabled)
        => histogramEnabled
            ? HistogramOverlayScriptProvider.BuildAvsHistogramScript(source, histogramRgbEnabled)
            : source;
}
