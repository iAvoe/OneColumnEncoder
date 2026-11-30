using System.IO;

namespace OneColumnEncoder.ScriptGeneration;

/// <summary>
/// Predicts the .lwi index file names that L-SMASH Works may create for a video
/// inside a cachedir. The plugin's naming is not fixed: it may prefix the drive
/// letter ("G__") and may keep zero, one or two extensions of the source file
/// name, so one video maps to up to six possible index files.
/// </summary>
public static class LsmashIndexFileResolver
{
    public const string Extension = ".lwi";
    private const string DrivePrefixSeparator = "__";

    /// <summary>
    /// Candidate index file names for <paramref name="videoPath"/>, without the
    /// directory. Non-prefixed names come first, then the drive-letter-prefixed
    /// variants.
    /// </summary>
    public static IReadOnlyList<string> EnumerateCandidateNames(string videoPath)
    {
        IReadOnlyList<string> stems = EnumerateCandidateStems(videoPath);
        if (stems.Count == 0) return [];

        List<string> names = [];
        foreach (string stem in stems)
            AddName(names, stem + Extension);

        if (GetDriveLetter(videoPath) is char letter)
        {
            foreach (string stem in stems)
                AddName(names, $"{letter}{DrivePrefixSeparator}{stem}{Extension}");
        }

        return names;
    }

    /// <summary>
    /// Returns the path of an existing index file for <paramref name="videoPath"/>
    /// inside <paramref name="cacheDirectory"/>, or null when none of the known
    /// names exist. Zero-byte files are ignored: L-SMASH leaves them behind when
    /// an index build is aborted, and they cannot be used.
    /// </summary>
    public static string? FindExistingIndex(string cacheDirectory, string videoPath)
    {
        if (string.IsNullOrWhiteSpace(cacheDirectory)) return null;

        foreach (string candidate in EnumerateCandidateNames(videoPath))
        {
            string path = Path.Combine(cacheDirectory, candidate);
            if (IsUsableIndex(path)) return path;
        }

        return FindIndexByDirectoryScan(cacheDirectory, videoPath);
    }

    /// <summary>True when <paramref name="indexPath"/> exists and holds data.</summary>
    public static bool IsUsableIndex(string indexPath)
    {
        try
        {
            FileInfo info = new(indexPath);
            return info.Exists && info.Length > 0;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// True when an index for <paramref name="videoPath"/> already exists in the
    /// configured LSMASHCaches folder.
    /// </summary>
    public static bool HasIndexInCache(string videoPath)
    {
        string? cacheDirectory = LwiCacheDirectoryProvider.EnsureDirectory();
        return FindExistingIndex(cacheDirectory ?? string.Empty, videoPath) != null;
    }

    /// <summary>
    /// Index file name the prefetch writes when no index exists yet. Keeps the
    /// historical no-drive-prefix, single-extension-stripped naming.
    /// </summary>
    public static string BuildIndexFileName(string videoPath) =>
        Path.GetFileNameWithoutExtension(Path.GetFileName(videoPath)) + Extension;

    /// <summary>
    /// The source name without the directory, plus the same name with one or two
    /// extensions dropped. The container extension is kept as its own stem so
    /// "name.video.mkv.lwi" is covered too.
    /// </summary>
    private static IReadOnlyList<string> EnumerateCandidateStems(string videoPath)
    {
        if (string.IsNullOrWhiteSpace(videoPath)) return [];

        string fileName = Path.GetFileName(videoPath);
        if (string.IsNullOrEmpty(fileName)) return [];

        // "name.video.mkv" -> "name.video" (drop the container extension)
        //                  -> "name"       (drop every extension)
        string oneExtensionStripped = Path.GetFileNameWithoutExtension(fileName);
        string allExtensionsStripped = Path.GetFileNameWithoutExtension(oneExtensionStripped);

        List<string> stems = [oneExtensionStripped];
        AddStem(stems, fileName);
        AddStem(stems, allExtensionsStripped);
        return stems;

        static void AddStem(List<string> target, string stem)
        {
            if (string.IsNullOrEmpty(stem)) return;
            if (!target.Contains(stem, StringComparer.OrdinalIgnoreCase))
                target.Add(stem);
        }
    }

    /// <summary>
    /// Fallback for indexes whose drive-letter prefix differs from the current
    /// source drive, for example after moving the source to another disk.
    /// </summary>
    private static string? FindIndexByDirectoryScan(string cacheDirectory, string videoPath)
    {
        IReadOnlyList<string> stems = EnumerateCandidateStems(videoPath);
        if (stems.Count == 0) return null;

        int prefixLength = 1 + DrivePrefixSeparator.Length;
        try
        {
            foreach (string path in Directory.EnumerateFiles(cacheDirectory, "*" + Extension))
            {
                string fileName = Path.GetFileName(path);
                if (!fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                    continue;

                string stem = fileName[..^Extension.Length];
                if (stem.Length > prefixLength
                    && char.IsLetter(stem[0])
                    && stem[1] == '_'
                    && stem[2] == '_')
                    stem = stem[prefixLength..];

                if (!stems.Contains(stem, StringComparer.OrdinalIgnoreCase))
                    continue;
                if (IsUsableIndex(path)) return path;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        return null;
    }

    private static void AddName(List<string> target, string name)
    {
        if (!target.Contains(name, StringComparer.OrdinalIgnoreCase))
            target.Add(name);
    }

    private static char? GetDriveLetter(string videoPath)
    {
        try
        {
            string? root = Path.GetPathRoot(videoPath);
            if (root is { Length: >= 2 } && char.IsLetter(root[0]) && root[1] == ':')
                return char.ToUpperInvariant(root[0]);
        }
        catch (ArgumentException) { }

        return null;
    }
}
