using System.Diagnostics;
using System.IO;
using System.Text;

namespace OneColumnEncoder.FileManagement;

/// <summary>Language used by the external editor for syntax highlighting.</summary>
public enum ScriptKind { AviSynth, VapourSynth, Cmd, PowerShell, Bash, Json }

/// <summary>
/// Opens configuration text in an external editor with a temporary file whose name (extension)
/// lets the editor choose the right syntax highlighting. Editors that support command-line
/// waiting are waited on automatically; for the rest the caller supplies a confirmation prompt.
/// </summary>
public static class ExternalEditor
{
    /// <summary>
    /// Writes <paramref name="text"/> to a uniquely named temporary file, opens it in
    /// <paramref name="editor"/>, waits for the edit to finish and returns the saved text.
    /// The temporary file is deleted afterwards, or kept on error so the user's edits are not lost.
    /// </summary>
    /// <param name="editor">Full path or PATH command name (e.g. "code", "notepad++").</param>
    /// <param name="waitForUser">
    /// Called for editors that cannot signal when the user is done (e.g. Notepad, JupyterLab).
    /// It should only complete after the user has saved and confirmed.
    /// </param>
    /// <param name="fileNameStem">Optional display stem for the temporary file, e.g. the source name.</param>
    public static async Task<string> EditAsync(
        string text,
        ScriptKind kind,
        string editor,
        Func<Task> waitForUser,
        string? fileNameStem = null)
    {
        string exe = Resolve(editor);
        string dir = CreateTempDirectory();
        string file = Path.Combine(dir, FileNameFor(kind, fileNameStem));
        bool finished = false;
        try
        {
            await File.WriteAllTextAsync(file, text, new UTF8Encoding(false));
            await LaunchAndWaitAsync(exe, kind, file, waitForUser);

            string result = await File.ReadAllTextAsync(file);
            finished = true;
            // Many editors append a line ending on save.
            return result.TrimEnd('\r', '\n');
        }
        finally
        {
            if (finished) TryDeleteDirectory(dir);
        }
    }

    /// <summary>
    /// Opens <paramref name="text"/> in the external editor without reading it back. After the
    /// editor closes, <paramref name="deleteWhenClosed"/> receives the temporary file path and
    /// decides whether to remove it. If false, the file and its directory are kept for the user.
    /// </summary>
    public static async Task OpenAsync(
        string text,
        ScriptKind kind,
        string editor,
        Func<Task> waitForUser,
        Func<string, Task<bool>> deleteWhenClosed,
        string? fileNameStem = null)
    {
        string exe = Resolve(editor);
        string dir = CreateTempDirectory();
        string file = Path.Combine(dir, FileNameFor(kind, fileNameStem));
        bool finished = false;
        bool deleteTemp = false;
        try
        {
            await File.WriteAllTextAsync(file, text, new UTF8Encoding(false));
            await LaunchAndWaitAsync(exe, kind, file, waitForUser);
            deleteTemp = await deleteWhenClosed(file);
            finished = true;
        }
        finally
        {
            if (finished && deleteTemp) TryDeleteDirectory(dir);
        }
    }

    // The language is communicated to the editor mainly through the file name. Git-derived
    // editors only receive a path, and shell temp files often have no extension, so the file
    // is named directly instead of relying on the editor's shell integration.
    public static string FileNameFor(ScriptKind kind) => FileNameFor(kind, null);

    private static string FileNameFor(ScriptKind kind, string? fileNameStem) => kind switch
    {
        ScriptKind.AviSynth => SanitizeStem(fileNameStem, "script") + ".avs",
        // VS Code does not recognise .vpy by default; ending in .py gives Python highlighting.
        ScriptKind.VapourSynth => SanitizeStem(fileNameStem, "script") + ".vpy.py",
        ScriptKind.Cmd => SanitizeStem(fileNameStem, "ffmpeg") + ".cmd",
        ScriptKind.PowerShell => SanitizeStem(fileNameStem, "ffmpeg") + ".ps1",
        ScriptKind.Bash => SanitizeStem(fileNameStem, "ffmpeg") + ".sh",
        ScriptKind.Json => SanitizeStem(fileNameStem, "data") + ".json",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static string NppLanguage(ScriptKind kind) => kind switch
    {
        ScriptKind.AviSynth => "avs",
        ScriptKind.VapourSynth => "python",
        ScriptKind.Cmd => "batch",
        ScriptKind.PowerShell => "powershell",
        ScriptKind.Bash => "bash",
        ScriptKind.Json => "json",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static async Task LaunchAndWaitAsync(
        string exe,
        ScriptKind kind,
        string file,
        Func<Task> waitForUser)
    {
        string name = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
        string[] options;
        bool canWait = true;
        bool stopAfterwards = false;
        switch (name)
        {
            case "code":
            case "code-insiders":
            case "codium":
            case "cursor":
            case "zed":
                options = ["--wait"];
                break;
            case "idea":
            case "idea64":
            case "pycharm":
            case "pycharm64":
                // -e: LightEdit mode, do not create/open a project.
                options = ["-e", "--wait"];
                break;
            case "jupyter":
            case "jupyter-lab":
                // Starts a long-lived server instead of exiting when the file closes.
                options = name == "jupyter" ? ["lab"] : [];
                canWait = false;
                stopAfterwards = true;
                break;
            case "notepad++":
                // Force a separate instance so closing that window ends the process we track.
                options = ["-multiInst", "-nosession", "-notabbar", "-l" + NppLanguage(kind)];
                break;
            default:
                options = [];
                canWait = false;
                break;
        }

        using Process process = Process.Start(StartInfo(exe, options, file))
            ?? throw new InvalidOperationException("Unable to start editor: " + exe);

        if (canWait)
        {
            await process.WaitForExitAsync();
            return;
        }

        try
        {
            await waitForUser();
        }
        finally
        {
            if (stopAfterwards && !HasExited(process))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                try { await process.WaitForExitAsync(); } catch { }
            }
        }
    }

    private static bool HasExited(Process process)
    {
        try { return process.HasExited; }
        catch { return true; }
    }

    private static string CreateTempDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "1cenc-edit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TryDeleteDirectory(string dir)
    {
        try { Directory.Delete(dir, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string SanitizeStem(string? stem, string fallback)
    {
        if (string.IsNullOrWhiteSpace(stem)) return fallback;

        char[] invalid = Path.GetInvalidFileNameChars();
        string sanitized = new([.. stem.Trim().Select(c => invalid.Contains(c) ? '_' : c)]);
        sanitized = sanitized.TrimEnd('.', ' ');
        return string.IsNullOrWhiteSpace(sanitized) ? fallback : sanitized;
    }

    // On Windows, PATH entries for CLI tools such as VS Code are .cmd wrappers; Process.Start
    // cannot find "code" directly and shell execution would lose the wait/options.
    private static string Resolve(string editor)
    {
        string raw = Environment.ExpandEnvironmentVariables(editor.Trim().Trim('"'));
        if (string.IsNullOrWhiteSpace(raw))
            throw new ArgumentException("Editor path or command is empty.", nameof(editor));

        string path;
        if (raw.Contains('\\') || raw.Contains('/'))
        {
            string fullPath = Path.GetFullPath(raw);
            path = FindWithSuffixes(fullPath)
                ?? throw new FileNotFoundException("Editor not found: " + raw, raw);
        }
        else
        {
            path = FindOnPath(raw)
                ?? throw new FileNotFoundException("Editor not found in PATH: " + raw, raw);
        }

        path = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(path);
        if (directory is null || !OperatingSystem.IsWindows()) return path;

        // Selecting the GUI executable (Code.exe / Zed.exe) bypasses their CLI wrappers;
        // use the bundled command-line entry instead so --wait works.
        string fileName = Path.GetFileName(path);
        if (fileName.Equals("Code.exe", StringComparison.OrdinalIgnoreCase))
            return ExistingOr(path, Path.Combine(directory, "bin", "code.cmd"));
        if (fileName.Equals("Code - Insiders.exe", StringComparison.OrdinalIgnoreCase))
            return ExistingOr(path, Path.Combine(directory, "bin", "code-insiders.cmd"));
        if (fileName.Equals("VSCodium.exe", StringComparison.OrdinalIgnoreCase))
            return ExistingOr(path, Path.Combine(directory, "bin", "codium.cmd"));
        if (fileName.Equals("Cursor.exe", StringComparison.OrdinalIgnoreCase))
            return ExistingOr(path, Path.Combine(directory, "bin", "cursor.cmd"));
        if (fileName.Equals("Zed.exe", StringComparison.OrdinalIgnoreCase))
            return ExistingOr(path, Path.Combine(directory, "bin", "zed.exe"));
        return path;
    }

    private static string ExistingOr(string fallback, string candidate) =>
        File.Exists(candidate) ? candidate : fallback;

    private static string? FindOnPath(string command)
    {
        string? pathVariable = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathVariable)) return null;

        foreach (string entry in pathVariable.Split(
            Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string directory = entry.Trim().Trim('"');
            if (directory.Length == 0) continue;

            string? found = FindWithSuffixes(Path.Combine(directory, command));
            if (found is not null) return found;
        }
        return null;
    }

    private static string? FindWithSuffixes(string candidate)
    {
        foreach (string suffix in ExecutableSuffixes(candidate))
        {
            string file = candidate + suffix;
            if (File.Exists(file)) return file;
        }
        return null;
    }

    private static IEnumerable<string> ExecutableSuffixes(string command)
    {
        if (!OperatingSystem.IsWindows() || Path.HasExtension(command))
            return [string.Empty];

        string pathExt = Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD";
        string[] suffixes = [.. pathExt
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ext => ext.ToLowerInvariant())];
        return [string.Empty, .. suffixes];
    }

    private static ProcessStartInfo StartInfo(string exe, string[] options, string file)
    {
        var info = new ProcessStartInfo { UseShellExecute = false, CreateNoWindow = true };
        string ext = Path.GetExtension(exe).ToLowerInvariant();

        if (OperatingSystem.IsWindows() && (ext is ".cmd" or ".bat"))
        {
            info.FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
            string command = $"\"{exe}\""
                + (options.Length > 0 ? " " + string.Join(' ', options) : string.Empty)
                + $" \"{file}\"";
            info.Arguments = $"/d /s /c \"{command}\"";
        }
        else
        {
            info.FileName = exe;
            foreach (string option in options) info.ArgumentList.Add(option);
            info.ArgumentList.Add(file);
        }
        return info;
    }
}
