namespace Wallhaven.Desktop.Models;

public sealed class MonitorInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsAllDisplays { get; set; }

    public override string ToString() => Name;
}
