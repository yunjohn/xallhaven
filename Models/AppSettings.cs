namespace Wallhaven.Desktop.Models;

public sealed class AppSettings
{
    public string ApiKeyEncrypted { get; set; } = string.Empty;
    public string LastQuery { get; set; } = "landscape";
    public string LastSorting { get; set; } = "toplist";
    public string LastCategory { get; set; } = "general";
    public string LastPurity { get; set; } = "sfw";
    public int LastPage { get; set; } = 1;
    public string LastIncludeTags { get; set; } = string.Empty;
    public string LastExcludeTags { get; set; } = string.Empty;
    public string LastAtLeastResolution { get; set; } = "1920x1080";
    public string LastColor { get; set; } = string.Empty;
    public bool AutoRotateEnabled { get; set; }
    public int AutoRotateMinutes { get; set; } = 30;
    public bool StartOnBoot { get; set; }
    public string TargetMonitorId { get; set; } = "all";
    public string RotationSource { get; set; } = "search";
    public string MultiMonitorMode { get; set; } = "single";
    public List<SavedWallpaper> Favorites { get; set; } = new();
    public List<SavedWallpaper> History { get; set; } = new();
}
