using System.Runtime.InteropServices;

namespace OneColumnEncoder.Models;

/// <summary>
/// Opens every physical monitor once, remembers each monitor's original hardware brightness and
/// applies a temporary brightness value to all monitors that expose DDC/CI brightness control.
/// Disposing the session restores every monitor to the value it had when the session was opened.
/// </summary>
public sealed class ScreenBrightnessSession : IDisposable
{
    private sealed class BrightnessTarget(IntPtr handle, int minimum, int maximum, int original)
    {
        public IntPtr Handle { get; } = handle;
        public int Minimum { get; } = minimum;
        public int Maximum { get; } = maximum;
        public int Original { get; } = original;
    }

    private readonly List<BrightnessTarget> _targets;
    private readonly List<PHYSICAL_MONITOR[]> _openedGroups = [];
    private bool _hasApplied;
    private bool _isDisposed;

    public bool IsSupported => _targets.Count > 0;
    public int Minimum { get; }
    public int Maximum { get; }
    public int InitialBrightness { get; }

    private ScreenBrightnessSession(List<BrightnessTarget> targets)
    {
        _targets = targets;
        Minimum = targets.Min(target => target.Minimum);
        Maximum = targets.Max(target => target.Maximum);
        InitialBrightness = Math.Clamp(targets[0].Original, Minimum, Maximum);
    }

    /// <summary>
    /// Opens all physical monitors and reads their brightness capabilities. Returns null when no
    /// monitor supports hardware brightness control or when the monitor API is unavailable.
    /// </summary>
    public static ScreenBrightnessSession? TryOpen()
    {
        if (!OperatingSystem.IsWindows()) return null;

        List<BrightnessTarget> targets = [];
        List<PHYSICAL_MONITOR[]> openedGroups = [];
        HashSet<IntPtr> seenHandles = [];

        try
        {
            MonitorEnumProc callback = (hMonitor, _, _, _) =>
            {
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) || count == 0)
                    return true;

                PHYSICAL_MONITOR[] monitors = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, monitors))
                    return true;

                openedGroups.Add(monitors);
                foreach (PHYSICAL_MONITOR monitor in monitors)
                {
                    if (!seenHandles.Add(monitor.hPhysicalMonitor)) continue;
                    if (!GetMonitorBrightness(
                            monitor.hPhysicalMonitor,
                            out uint minimum,
                            out uint current,
                            out uint maximum))
                        continue;
                    if (maximum <= minimum || maximum > int.MaxValue) continue;

                    targets.Add(new BrightnessTarget(
                        monitor.hPhysicalMonitor,
                        (int)minimum,
                        (int)maximum,
                        (int)current));
                }

                return true;
            };

            if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero) || targets.Count == 0)
            {
                DestroyGroups(openedGroups);
                return null;
            }

            ScreenBrightnessSession session = new(targets);
            session._openedGroups.AddRange(openedGroups);
            return session;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            DestroyGroups(openedGroups);
            return null;
        }
    }

    /// <summary>
    /// Applies the value to every supported monitor, clamping to each monitor's own range.
    /// </summary>
    public bool Apply(int brightness)
    {
        if (_isDisposed) return false;

        bool appliedAny = false;
        foreach (BrightnessTarget target in _targets)
        {
            uint clamped = (uint)Math.Clamp(brightness, target.Minimum, target.Maximum);
            if (SetMonitorBrightness(target.Handle, clamped))
                appliedAny = true;
        }

        if (appliedAny)
            _hasApplied = true;
        return appliedAny;
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        if (_hasApplied)
        {
            foreach (BrightnessTarget target in _targets)
                SetMonitorBrightness(target.Handle, (uint)target.Original);
            _hasApplied = false;
        }

        DestroyGroups(_openedGroups);
        _openedGroups.Clear();
    }

    private static void DestroyGroups(List<PHYSICAL_MONITOR[]> groups)
    {
        foreach (PHYSICAL_MONITOR[] monitors in groups)
        {
            try
            {
                DestroyPhysicalMonitors((uint)monitors.Length, monitors);
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
            }
        }
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, IntPtr lprcMonitor, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr lprcClip,
        MonitorEnumProc lpfnEnum,
        IntPtr dwData);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor,
        out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor,
        uint dwPhysicalMonitorArraySize,
        [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyPhysicalMonitors(
        uint dwPhysicalMonitorArraySize,
        [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorBrightness(
        IntPtr hMonitor,
        out uint pdwMinimumBrightness,
        out uint pdwCurrentBrightness,
        out uint pdwMaximumBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetMonitorBrightness(
        IntPtr hMonitor,
        uint dwNewBrightness);
}
