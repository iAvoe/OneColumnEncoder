using System.IO;

namespace OneColumnEncoder.ScriptGeneration;

/// <summary>
/// Resolves the .lwi index file names that L-SMASH Works writes inside a
/// cachedir. With cachedir set, the plugin encodes the full source path into
/// the index name (see create_lwi_path in L-SMASH-Works): ':' , '/' and '\'
/// become '_', and the name is shortened from the front when it exceeds the
/// plugin's conservative 254-byte file-name limit.
/// Encoding the full path is what keeps identically named sources apart, e.g.
/// 00014.m2ts on every Blu-ray disc maps to a different index file, and so do
/// DVD VIDEO_TS files such as VTS_06_2.VOB or VTS_54_1.VOB on different discs.
/// The encoding is extension-agnostic, so .vob files need no special casing.
/// </summary>
public static class LsmashIndexFileResolver
{
    public const string Extension = ".lwi";

    // L-SMASH-Works uses 254 as a conservative limit and counts UTF-8 bytes.
    private const int MaxFileNameBytes = 254;

    /// <summary>
    /// Index file name (without directory) the plugin uses for
    /// <paramref name="videoPath"/> when the scripts pass its cachedir.
    /// </summary>
    public static string BuildIndexFileName(string videoPath)
    {
        if (string.IsNullOrWhiteSpace(videoPath)) return string.Empty;

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(videoPath);
        }
        catch (Exception exception) when (exception is ArgumentException
            or NotSupportedException
            or PathTooLongException
            or IOException
            or UnauthorizedAccessException)
        {
            fullPath = videoPath;
        }

        StringBuilder builder = new(fullPath.Length + Extension.Length);
        foreach (char value in fullPath)
            builder.Append(value is ':' or '/' or '\\' ? '_' : value);

        // Mirror the plugin: drop whole characters from the front until the
        // name fits. Replacing ':' and separators is byte-for-byte, so the
        // flattened string measures the same as the source path.
        int maxSourceBytes = MaxFileNameBytes - Extension.Length;
        string flattened = builder.ToString();
        int start = 0;
        while (start < flattened.Length
            && Encoding.UTF8.GetByteCount(flattened.AsSpan(start)) > maxSourceBytes)
        {
            bool isSurrogatePair = char.IsHighSurrogate(flattened[start])
                && start + 1 < flattened.Length
                && char.IsLowSurrogate(flattened[start + 1]);
            start += isSurrogatePair ? 2 : 1;
        }

        return flattened[start..] + Extension;
    }

    /// <summary>
    /// Full path of the index file for <paramref name="videoPath"/> inside
    /// <paramref name="cacheDirectory"/>, or null when the arguments are unusable.
    /// </summary>
    public static string? BuildIndexPath(string cacheDirectory, string videoPath)
    {
        if (string.IsNullOrWhiteSpace(cacheDirectory)) return null;

        string fileName = BuildIndexFileName(videoPath);
        if (fileName.Length == 0) return null;

        try
        {
            return Path.Combine(cacheDirectory, fileName);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Returns the path of an existing index file for <paramref name="videoPath"/>
    /// inside <paramref name="cacheDirectory"/>, or null when it does not exist.
    /// Zero-byte files are ignored: L-SMASH leaves them behind when an index
    /// build is aborted, and they cannot be used.
    /// </summary>
    public static string? FindExistingIndex(string cacheDirectory, string videoPath)
    {
        string? path = BuildIndexPath(cacheDirectory, videoPath);
        return path != null && IsUsableIndex(path) ? path : null;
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
    /// True when the index the plugin would use for <paramref name="videoPath"/>
    /// already exists in the configured LSMASHCaches folder.
    /// </summary>
    public static bool HasIndexInCache(string videoPath)
    {
        string? cacheDirectory = LwiCacheDirectoryProvider.EnsureDirectory();
        return cacheDirectory != null && FindExistingIndex(cacheDirectory, videoPath) != null;
    }
}
