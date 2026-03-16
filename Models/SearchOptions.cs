namespace Wallhaven.Desktop.Models;

public sealed class SearchOptions
{
    public string Query { get; set; } = "landscape";
    public string IncludeTags { get; set; } = string.Empty;
    public string ExcludeTags { get; set; } = string.Empty;
    public string Sorting { get; set; } = "toplist";
    public string Category { get; set; } = "general";
    public string Purity { get; set; } = "sfw";
    public string AtLeastResolution { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int Page { get; set; } = 1;
    public string? ApiKey { get; set; }
}
