using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ForeLess.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;

namespace ForeLess.Services;

/// <summary>
/// Loads the hand-checked data files: third-party booking sites (wwwroot/data/vendors.json)
/// and specials published on course websites (wwwroot/data/course-specials.json).
/// </summary>
public sealed class GuideService(HttpClient http)
{
    private List<Vendor>? _vendors;
    private List<CourseSpecial>? _specials;
    private List<CourseRates>? _rates;

    public async Task<IReadOnlyList<CourseRates>> GetCourseRatesAsync()
    {
        _rates ??= await http.GetFromJsonAsync<List<CourseRates>>("data/course-rates.json") ?? [];
        return _rates;
    }

    /// <summary>Checked green fees and page links for a course, or null if we haven't checked it.</summary>
    public async Task<CourseRates?> FindRatesAsync(Course course, string? stateCode)
    {
        try
        {
            var all = await GetCourseRatesAsync();
            return all.FirstOrDefault(r => r.Matches(course, stateCode));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return null; // Rates are a bonus; never block the course list.
        }
    }

    public async Task<IReadOnlyList<Vendor>> GetVendorsAsync()
    {
        _vendors ??= await http.GetFromJsonAsync<List<Vendor>>("data/vendors.json") ?? [];
        return _vendors;
    }

    public async Task<IReadOnlyList<CourseSpecial>> GetCourseSpecialsAsync()
    {
        _specials ??= await http.GetFromJsonAsync<List<CourseSpecial>>("data/course-specials.json") ?? [];
        return _specials;
    }

    /// <summary>Course-site specials for a course, or null if none have been checked.</summary>
    public async Task<CourseSpecial?> FindSpecialsAsync(Course course, string? stateCode)
    {
        try
        {
            var all = await GetCourseSpecialsAsync();
            return all.FirstOrDefault(s => s.Matches(course, stateCode));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return null; // Specials are a bonus; never block the course list.
        }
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

/// <summary>Builds outbound links.</summary>
public static class LinkBuilder
{
    private static string Google(string query) => "https://www.google.com/search?q=" + Uri.EscapeDataString(query);

    private static string Where(Course course) =>
        string.Join(" ", new[] { course.City ?? course.NearPlace, course.State ?? course.StateHint }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    // DuckDuckGo's "\" prefix jumps straight to the top result, so "\site:example.com green fees"
    // opens the course's own rates page instead of a list of search results.
    // https://duckduckgo.com/duckduckgo-help-pages/results/syntax
    private static string FirstResult(string query) => "https://duckduckgo.com/?q=" + Uri.EscapeDataString("\\" + query);

    /// <summary>The course website's host without "www.", or null when the map lists no website.</summary>
    public static string? SiteHost(Course course) =>
        SafeWebsite(course.Website) is string site && Uri.TryCreate(site, UriKind.Absolute, out var uri)
            ? (uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host)
            : null;

    public static bool HasWebsite(Course course) => SiteHost(course) is not null;

    /// <summary>The rates or green fees page: a checked link, else the best match on the course's own site.</summary>
    public static string CourseRates(Course course, CourseRates? known = null) =>
        Pick(known?.RatesUrl) ?? OnSite(course, "green fees rates", "golf rates green fees");

    /// <summary>The tee time booking page.</summary>
    public static string TeeTimes(Course course, CourseRates? known = null) =>
        Pick(known?.TeeTimesUrl) ?? OnSite(course, "book tee times", "golf tee times");

    /// <summary>The membership, annual pass or resident card page.</summary>
    public static string Membership(Course course, CourseRates? known = null) =>
        Pick(known?.MembershipUrl) ?? OnSite(course, "membership annual pass", "golf membership");

    /// <summary>Specials, deals and twilight offers on the course's own site.</summary>
    public static string CourseSpecials(Course course, CourseRates? known = null) =>
        known is not null && Uri.TryCreate(known.RatesUrl, UriKind.Absolute, out var rates)
            // Operators that run several courses share one website, so name the course too.
            ? Google($"site:{rates.Host} \"{known.Name.Split(" (")[0]}\" specials OR deals OR twilight")
            : SiteHost(course) is string host
            ? Google($"site:{host} specials OR deals OR twilight OR promotions")
            : Google($"\"{course.Name}\" {Where(course)} golf specials deals".Replace("  ", " "));

    private static string OnSite(Course course, string onSiteWords, string offSiteWords) =>
        SiteHost(course) is string host
            ? FirstResult($"site:{host} {onSiteWords}")
            : Google($"\"{course.Name}\" {Where(course)} {offSiteWords}".Replace("  ", " "));

    private static string? Pick(string? url) => string.IsNullOrWhiteSpace(url) ? null : SafeWebsite(url);

    /// <summary>Search one booking site for a course by name.</summary>
    public static string SiteSearch(string site, string courseName, string? city) =>
        Google($"\"{courseName}\"{(string.IsNullOrWhiteSpace(city) ? "" : " " + city)} tee times site:{site}");

    public static string Directions(Course course) =>
        string.Create(CultureInfo.InvariantCulture,
            $"https://www.google.com/maps/dir/?api=1&destination={course.Lat:F6},{course.Lon:F6}");

    public static string OsmPage(Course course) => $"https://www.openstreetmap.org/{course.Id}";

    /// <summary>Only allow http(s) links that come from map data.</summary>
    public static string? SafeWebsite(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        url = url.Trim();
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : null;
    }
}
