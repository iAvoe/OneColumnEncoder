using System.IO;

namespace OneColumnEncoder.Analytics;

public static class Butteraugli
{
    private const string ToolDirName = "x86_64-ImazenButteraugli";

    // The bundled folder ships both builds side by side; pick the one
    // matching the current process bitness. The x86 build runs on 32-bit
    // processes too (slower and heavier, but functional).
    private static string ExeName =>
        Environment.Is64BitProcess ? "butteraugli_x64.exe" : "butteraugli_x86.exe";

    public static string? ToolDirPath => BundledToolPathResolver.ResolveFolder(ToolDirName);

    public static string? ToolExePath =>
        ToolDirPath != null ? Path.Combine(ToolDirPath, ExeName) : null;

    public static bool IsPresent =>
        ToolExePath != null && File.Exists(ToolExePath);

    public static async Task<(double? score, string? error)> RunScoreAsync(
        string srcPath, string distortedPath)
    {
        string? exe = ToolExePath;
        if (exe == null || !File.Exists(exe))
            return (null, "Tool not found.");

        ProcessStartInfo psi = new()
        {
            FileName = exe,
            WorkingDirectory = Path.GetDirectoryName(exe),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
            CreateNoWindow = true,
        };
        // -s: quiet mode, prints only the score number (parseable below).
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add(srcPath);
        psi.ArgumentList.Add(distortedPath);

        using Process process = new() { StartInfo = psi };
        process.Start();
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        string stdout = await stdoutTask;
        string stderr = await stderrTask;
        string output = string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;

        if (process.ExitCode == 0 && double.TryParse(
            output.Trim(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double score))
        {
            return (score, null);
        }

        return (null, output.Trim());
    }
}
