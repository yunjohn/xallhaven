using System.Net.Http;
using System.Text.Json;
using Wallhaven.Desktop.Models;

namespace Wallhaven.Desktop.Services;

public sealed class WallhavenApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public WallhavenApiClient()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://wallhaven.cc/api/v1/")
        };
    }

    public async Task<WallpaperSearchResponse> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(options);
        var sorting = string.IsNullOrWhiteSpace(options.Sorting) ? "toplist" : options.Sorting.Trim();
        var category = BuildCategoryCode(options.Category);
        var purity = BuildPurityCode(options.Purity);
        var page = options.Page <= 0 ? 1 : options.Page;

        var parts = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"sorting={Uri.EscapeDataString(sorting)}",
            $"categories={category}",
            $"purity={purity}",
            $"page={page}"
        };

        if (IsResolution(options.AtLeastResolution))
        {
            parts.Add($"atleast={Uri.EscapeDataString(options.AtLeastResolution.Trim())}");
        }

        if (IsColor(options.Color))
        {
            parts.Add($"colors={Uri.EscapeDataString(options.Color.Trim().TrimStart('#'))}");
        }

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            parts.Add($"apikey={Uri.EscapeDataString(options.ApiKey)}");
        }

        using var response = await _httpClient.GetAsync($"search?{string.Join("&", parts)}", cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<WallpaperSearchResponse>(stream, JsonOptions, cancellationToken)
               ?? new WallpaperSearchResponse();
    }

    public async Task<bool> ValidateApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return false;
        }

        using var response = await _httpClient.GetAsync($"settings?apikey={Uri.EscapeDataString(apiKey)}", cancellationToken);
        return response.IsSuccessStatusCode;
    }

    private static string BuildCategoryCode(string category) =>
        category switch
        {
            "anime" => "010",
            "people" => "001",
            _ => "100"
        };

    private static string BuildPurityCode(string purity) =>
        purity switch
        {
            "sketchy" => "010",
            "nsfw" => "001",
            _ => "100"
        };

    private static string BuildQuery(SearchOptions options)
    {
        var terms = new List<string>();

        if (!string.IsNullOrWhiteSpace(options.Query))
        {
            terms.Add(options.Query.Trim());
        }

        foreach (var tag in SplitTags(options.IncludeTags))
        {
            terms.Add($"+{tag}");
        }

        foreach (var tag in SplitTags(options.ExcludeTags))
        {
            terms.Add($"-{tag}");
        }

        return terms.Count == 0 ? "landscape" : string.Join(' ', terms);
    }

    private static IEnumerable<string> SplitTags(string value)
    {
        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x));
    }

    private static bool IsResolution(string value)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(
            value ?? string.Empty,
            @"^\d{3,5}x\d{3,5}$");
    }

    private static bool IsColor(string value)
    {
        var normalized = (value ?? string.Empty).Trim().TrimStart('#');
        return System.Text.RegularExpressions.Regex.IsMatch(normalized, @"^[0-9a-fA-F]{6}$");
    }
}
