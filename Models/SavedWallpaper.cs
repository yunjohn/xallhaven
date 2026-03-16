namespace Wallhaven.Desktop.Models;

public sealed class SavedWallpaper
{
    public string Id { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string Resolution { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Purity { get; set; } = string.Empty;
    public int Favorites { get; set; }
    public int Views { get; set; }
    public string Source { get; set; } = string.Empty;
}
