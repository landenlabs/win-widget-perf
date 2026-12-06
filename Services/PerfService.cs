// Copyright (c) 2026 LanDen Labs - Dennis Lang
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace WinWidgetPerf.Services;

/// <summary>
/// Collects live CPU load and per-drive disk active-time percentage using Windows
/// performance counters. The CPU counter is shared; disk activity for every drive
/// comes from one LogicalDisk category snapshot per sample. All access is guarded —
/// a missing or failing counter simply yields 0 rather than throwing.
/// </summary>
public sealed class PerfService : IDisposable
{
    private readonly object _gate = new();
    private PerformanceCounter? _cpuCounter;
    private PerformanceCounterCategory? _diskCategory;
    private readonly Dictionary<string, CounterSample> _prevIdleSamples =
        new(StringComparer.OrdinalIgnoreCase);

    public PerfService()
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _cpuCounter.NextValue(); // prime — first read is always 0
        }
        catch
        {
            _cpuCounter = null;
        }
        GetAllDiskActivePercent(); // prime per-drive baselines
    }

    /// <summary>Instantaneous total CPU load, clamped to 0..100.</summary>
    public double GetCpuLoad()
    {
        lock (_gate)
        {
            if (_cpuCounter == null) return 0;
            try { return Math.Clamp(_cpuCounter.NextValue(), 0, 100); }
            catch { return 0; }
        }
    }

    /// <summary>
    /// Percent of time each drive was active/busy (0–100), keyed by upper-case drive
    /// letter (e.g. "C"), matching Task Manager's disk "% Utilization" semantics.
    /// All drives are read in a single snapshot of the LogicalDisk category, so the
    /// cost is the same as reading one drive. Each call measures the interval since
    /// the previous call; drives seen for the first time (and the very first call)
    /// are omitted until a second sample exists. Returns an empty map on failure.
    /// </summary>
    public Dictionary<string, double> GetAllDiskActivePercent()
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        lock (_gate)
        {
            try
            {
                _diskCategory ??= new PerformanceCounterCategory("LogicalDisk");
                var idle = _diskCategory.ReadCategory()["% Idle Time"];
                if (idle == null) return result;

                foreach (InstanceData inst in idle.Values)
                {
                    // Only drive-letter instances ("C:"); skip "_Total" and "HarddiskVolumeN".
                    string name = inst.InstanceName;
                    if (name.Length != 2 || name[1] != ':' || !char.IsLetter(name[0])) continue;

                    string letter = char.ToUpperInvariant(name[0]).ToString();
                    var current = inst.Sample;
                    if (_prevIdleSamples.TryGetValue(letter, out var previous))
                        result[letter] = Math.Clamp(100 - CounterSample.Calculate(previous, current), 0, 100);
                    _prevIdleSamples[letter] = current;
                }
            }
            catch { /* counter unavailable — return what we have */ }
        }
        return result;
    }

    /// <summary>Percent of disk space used on the given drive (0–100). Returns 0 if unavailable.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    /// <summary>
    /// Physical memory in use (total minus available, so cached/standby pages count as free),
    /// as a percentage, plus used and total bytes. Returns zeros on failure.
    /// </summary>
    public static (double Percent, ulong UsedBytes, ulong TotalBytes) GetMemoryUsage()
    {
        try
        {
            var status = new MemoryStatusEx { dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>() };
            if (!GlobalMemoryStatusEx(ref status) || status.ullTotalPhys == 0) return (0, 0, 0);
            ulong used = status.ullTotalPhys - status.ullAvailPhys;
            return (status.dwMemoryLoad, used, status.ullTotalPhys);
        }
        catch { return (0, 0, 0); }
    }

    public static double GetDiskUsagePercent(string driveLetter)
    {
        try
        {
            string root = $"{char.ToUpperInvariant((driveLetter.Trim() + "C")[0])}:\\";
            var info = new DriveInfo(root);
            if (!info.IsReady || info.TotalSize == 0) return 0;
            return (1.0 - (double)info.AvailableFreeSpace / info.TotalSize) * 100.0;
        }
        catch { return 0; }
    }

    /// <summary>Fixed-drive letters available on this machine, e.g. ["C","D"].</summary>
    public static List<string> GetFixedDrives()
    {
        var list = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (d.DriveType == DriveType.Fixed && d.Name.Length >= 1)
                {
                    string letter = char.ToUpperInvariant(d.Name[0]).ToString();
                    if (!list.Contains(letter))
                        list.Add(letter);
                }
            }
        }
        catch { /* fall through to default */ }

        if (list.Count == 0) list.Add("C");
        return list;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _cpuCounter?.Dispose();
            _cpuCounter = null;
            _diskCategory = null;
            _prevIdleSamples.Clear();
        }
    }
}
