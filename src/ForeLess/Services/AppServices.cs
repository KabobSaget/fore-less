using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ForeLess.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;

namespace ForeLess.Services;

/// <summary>Loads the curated deal list from wwwroot/data/deals.json.</summary>
public sealed class DealService(HttpClient http)
{
    private List<Deal>? _deals;

    public async Task<IReadOnlyList<Deal>> GetAllAsync()
    {
        _deals ??= await http.GetFromJsonAsync<List<Deal>>("data/deals.json") ?? [];
        return _deals;
    }
}

/// <summary>
/// "My Scorecard": rates the golfer logs themselves, saved only in this browser (localStorage).
/// Nothing is sent to a server.
/// </summary>
public sealed class ScorecardService(IJSRuntime js)
{
    private const string StorageKey = "foreless.scorecard.v1";
    private List<RateEntry>? _entries;

    public async Task<IReadOnlyList<RateEntry>> GetAllAsync()
    {
        if (_entries is not null) return _entries;

        string? raw = null;
        try
        {
            raw = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            // Storage blocked (private mode, strict settings). Work in memory only.
        }

        try
        {
            _entries = string.IsNullOrWhiteSpace(raw) ? [] : JsonSerializer.Deserialize<List<RateEntry>>(raw) ?? [];
        }
        catch (JsonException)
        {
            _entries = []; // Damaged data: start a fresh card rather than crash.
        }

        return _entries;
    }

    public async Task AddAsync(RateEntry entry)
    {
        var list = (List<RateEntry>)await GetAllAsync();
        list.Add(entry);
        await SaveAsync();
    }

    public async Task RemoveAsync(Guid id)
    {
        var list = (List<RateEntry>)await GetAllAsync();
        list.RemoveAll(e => e.Id == id);
        await SaveAsync();
    }

    public async Task ClearAsync()
    {
        var list = (List<RateEntry>)await GetAllAsync();
        list.Clear();
        await SaveAsync();
    }

    /// <summary>Lowest logged price per player for a course, matched by OSM id or name.</summary>
    public async Task<RateEntry?> LowestForAsync(Course course)
    {
        var all = await GetAllAsync();
        return all
            .Where(e => (e.CourseId is not null && e.CourseId == course.Id) ||
                        string.Equals(e.CourseName, course.Name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.PricePerPlayer)
            .FirstOrDefault();
    }

    public async Task<string> ToCsvAsync()
    {
        var all = await GetAllAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Course,ZIP,Play date,Tee time,Price per player,Holes,Price per hole,Cart included,Source,Notes");
        foreach (var e in all.OrderBy(e => e.PricePerPlayer))
        {
            sb.AppendLine(string.Join(",",
                Csv(e.CourseName), Csv(e.Zip), e.PlayDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.TeeTime?.ToString("h:mm tt", CultureInfo.InvariantCulture) ?? "", e.PricePerPlayer.ToString("0.00", CultureInfo.InvariantCulture),
                e.Holes.ToString(CultureInfo.InvariantCulture),
                e.PricePerHole.ToString("0.00", CultureInfo.InvariantCulture),
                e.CartIncluded ? "Yes" : "No", Csv(e.Source), Csv(e.Notes)));
        }
        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Neutralize spreadsheet formulas and quote fields that need it.
        if ("=+-@".Contains(value[0])) value = "'" + value;
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    private async Task SaveAsync()
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(_entries ?? []));
        }
        catch (JSException)
        {
            // Storage unavailable; entries stay for this visit only.
        }
    }
}

/// <summary>
/// Optional live tee times from your own back end (for example a Cloudflare Worker that calls the
/// GolfNow Affiliate API with approved credentials). Off until LiveRates:Endpoint is set in
/// wwwroot/appsettings.json. API keys must never be placed in this static site.
/// </summary>
public sealed class LiveRatesService(HttpClient http, IConfiguration config)
{
    public string? Endpoint => config["LiveRates:Endpoint"] is { Length: > 0 } url ? url : null;

    public bool IsConfigured => Endpoint is not null;

    public async Task<IReadOnlyList<TeeTimeOffer>> GetAsync(double lat, double lon, int radiusMiles, DateOnly date, CancellationToken ct = default)
    {
        if (Endpoint is null) return [];

        var url = string.Create(CultureInfo.InvariantCulture,
            $"{Endpoint}?lat={lat:F5}&lon={lon:F5}&radiusMiles={radiusMiles}&date={date:yyyy-MM-dd}");
        return await http.GetFromJsonAsync<List<TeeTimeOffer>>(url, ct) ?? [];
    }
}

/// <summary>Keeps the last search so results survive moving between pages.</summary>
public sealed class SearchState
{
    public string StateCode { get; set; } = "";
    public string Zip { get; set; } = "";
    public int RadiusMiles { get; set; } = 25;
    public string SortBy { get; set; } = "distance";
    public ZipPlace? Place { get; set; }
    public List<Course> Results { get; set; } = [];
    public bool HasSearched { get; set; }
    public string? Notice { get; set; }
}

/// <summary>Builds outbound links. Searches are scoped to each booking site so golfers land on real listings.</summary>
public static class LinkBuilder
{
    public static string SiteSearch(string site, Course course)
    {
        var place = string.IsNullOrWhiteSpace(course.City) ? "" : $" {course.City}";
        var q = $"\"{course.Name}\"{place} tee times site:{site}";
        return "https://www.google.com/search?q=" + Uri.EscapeDataString(q);
    }

    public static string Directions(Course course) =>
        string.Create(CultureInfo.InvariantCulture,
            $"https://www.google.com/maps/dir/?api=1&destination={course.Lat:F6},{course.Lon:F6}");

    public static string OsmPage(Course course) => $"https://www.openstreetmap.org/{course.Id}";

    /// <summary>Only allow http(s) links that come from map data.</summary>
    public static string? SafeWebsite(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : null;
    }
}
