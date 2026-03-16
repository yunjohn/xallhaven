using System.Text.Json.Serialization;

namespace Wallhaven.Desktop.Models;

public sealed class WallpaperSearchResponse
{
    [JsonPropertyName("data")]
    public List<WallpaperSummary> Data { get; set; } = new();

    [JsonPropertyName("meta")]
    public SearchMeta Meta { get; set; } = new();
}

public sealed class SearchMeta
{
    [JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }

    [JsonPropertyName("last_page")]
    public int LastPage { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("query")]
    public string Query { get; set; } = string.Empty;
}

public sealed class WallpaperSummary
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("short_url")]
    public string ShortUrl { get; set; } = string.Empty;

    [JsonPropertyName("purity")]
    public string Purity { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("resolution")]
    public string Resolution { get; set; } = string.Empty;

    [JsonPropertyName("favorites")]
    public int Favorites { get; set; }

    [JsonPropertyName("views")]
    public int Views { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;

    [JsonPropertyName("thumbs")]
    public WallpaperThumbs Thumbs { get; set; } = new();
}

public sealed class WallpaperThumbs
{
    [JsonPropertyName("large")]
    public string Large { get; set; } = string.Empty;

    [JsonPropertyName("original")]
    public string Original { get; set; } = string.Empty;

    [JsonPropertyName("small")]
    public string Small { get; set; } = string.Empty;
}
