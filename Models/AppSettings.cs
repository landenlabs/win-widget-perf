// Copyright (c) 2026 LanDen Labs - Dennis Lang
using System.Text.Json.Serialization;

namespace WinWidgetPerf.Models;

public class AppSettings
{
    public List<WidgetSettings> Widgets { get; set; } = [];
    public bool AutoStart { get; set; } = false;
}

public class WidgetSettings
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Last saved top-left, in screen physical pixels (fallback when the layout has no entry).</summary>
    public int X { get; set; } = 100;
    public int Y { get; set; } = 100;

    /// <summary>Widget size in device-independent pixels (resizable via the corner grip).</summary>
    public double Width { get; set; } = 340;
    public double Height { get; set; } = 160;

    /// <summary>Milliseconds between performance samples.</summary>
    public int UpdateInterval { get; set; } = 1000;

    /// <summary>Total span of data shown across the chart, in seconds (default 2 minutes).</summary>
    public int DurationSeconds { get; set; } = 120;

    /// <summary>Drive letter whose disk activity is charted (e.g. "C").</summary>
    public string DiskDrive { get; set; } = "C";

    public bool ShowTitle { get; set; } = true;
    public bool ShowLegend { get; set; } = true;
    public bool ShowGrid { get; set; } = true;

    /// <summary>Show the network-load series (learned peak-relative byte rate).</summary>
    public bool ShowNetwork { get; set; } = true;

    /// <summary>Show the busiest process (rolling CPU average) in the title bar.</summary>
    public bool ShowTopProcess { get; set; } = true;

    /// <summary>Show a row of drive-letter buttons below the chart for quick drive switching.</summary>
    public bool ShowDriveSelector { get; set; } = false;

    /// <summary>Show a narrow left-side bar indicating percent disk space used on the tracked drive.</summary>
    public bool ShowDiskSpaceBar { get; set; } = false;

    /// <summary>Show a narrow right-side bar indicating percent of physical memory in use.</summary>
    public bool ShowMemoryBar { get; set; } = false;

    /// <summary>Draw each series as a 50%-alpha filled area instead of a line (toggled by clicking the legend).</summary>
    public bool CpuFilled { get; set; } = false;
    public bool DiskFilled { get; set; } = false;
    public bool NetFilled { get; set; } = false;

    /// <summary>Show CPU/GPU temperatures at the left of the title bar.</summary>
    public bool ShowTemperature { get; set; } = false;

    /// <summary>
    /// Speak the value aloud when hovering the disk-space bar, memory bar, disk legend or a
    /// drive-selector button for 3 seconds. Tooltips are still shown either way.
    /// </summary>
    public bool SpeakOnHover { get; set; } = false;

    /// <summary>
    /// °F thresholds for the temperature labels: below Warm = white, Warm..Hot = yellow,
    /// at/above Hot = red. Defaults are conservative starting points — tune per machine.
    /// JSON keys carry an "F" suffix so older °C values saved under the original keys are ignored.
    /// </summary>
    [JsonPropertyName("CpuTempWarmF")] public int CpuTempWarm { get; set; } = 158;  // 70 °C
    [JsonPropertyName("CpuTempHotF")]  public int CpuTempHot  { get; set; } = 185;  // 85 °C
    [JsonPropertyName("GpuTempWarmF")] public int GpuTempWarm { get; set; } = 167;  // 75 °C
    [JsonPropertyName("GpuTempHotF")]  public int GpuTempHot  { get; set; } = 185;  // 85 °C

    public bool EmbedInWallpaper { get; set; } = true;

    public string BackgroundColor { get; set; } = "#1E1E2E";
    public double BackgroundOpacity { get; set; } = 0.80;
    public int FontScalePercent { get; set; } = 100;

    public string ChartBackgroundColor { get; set; } = "#0D0D1A";
    public string CpuColor { get; set; } = "#FF89B4FA";   // blue
    public string DiskColor { get; set; } = "#FFF9A825";  // amber
    public string NetworkColor { get; set; } = "#FFA6E3A1";  // green
    public string MemoryColor { get; set; } = "#FFCBA6F7";   // mauve

    /// <summary>
    /// Top-left position (screen pixels) per monitor layout.
    /// Key: <see cref="DisplayConfiguration.ConfigurationHash"/> (a "MON:" fingerprint).
    /// </summary>
    public Dictionary<string, DisplayPosition> DisplayPositions { get; set; } = [];
}
