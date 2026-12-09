using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ForeLess.Models;

namespace ForeLess.Services;

/// <summary>
/// Finds golf courses in OpenStreetMap through the public Overpass API.
/// Courses tagged private or members-only, and stand-alone driving ranges, are left out.
/// </summary>
public sealed class CourseService(HttpClient http)
{
    // Public Overpass servers, tried in order: quick-failing servers first, the slower
    // but steady VK Maps server last. List: https://wiki.openstreetmap.org/wiki/Overpass_API
    private static readonly string[] Endpoints =
    [
        "https://overpass-api.de/api/interpreter",                 // FOSSGIS (main instance)
        "https://overpass.private.coffee/api/interpreter",         // Private.coffee (formerly kumi.systems)
        "https://overpass.openstreetmap.fr/api/interpreter",       // OpenStreetMap France
        "https://maps.mail.ru/osm/tools/overpass/api/interpreter"  // VK Maps
    ];

    // Give each server a fair chance without letting one slow server stall the search.
    private static readonly TimeSpan PerServerTimeout = TimeSpan.FromSeconds(30);

    private static readonly HashSet<string> ClosedAccess =
        new(StringComparer.OrdinalIgnoreCase) { "private", "members", "no", "military" };

    // Many mapped courses have no address tags. For those, also fetch the named towns and
    // neighborhoods within 5 miles so each course can be shown as "Near <town>".
    private const string NearbyPlaces =
        "nwr.g[!\"addr:city\"]->.n;" +
        "node(around.n:8000)[\"place\"~\"^(city|town|village|suburb|hamlet)$\"][\"name\"];out body qt;";

    private static readonly Dictionary<string, double> PlaceWeight = new(StringComparer.OrdinalIgnoreCase)
    {
        ["city"] = 0.8, ["town"] = 0.9, ["village"] = 1.0, ["suburb"] = 1.0, ["hamlet"] = 1.5
    };

    public Task<IReadOnlyList<Course>> FindNearAsync(double lat, double lon, int radiusMiles, CancellationToken ct = default)
    {
        var meters = (int)Math.Round(radiusMiles * 1609.344);
        var query = string.Create(CultureInfo.InvariantCulture,
            $"[out:json][timeout:25];nwr[\"leisure\"=\"golf_course\"](around:{meters},{lat},{lon})->.g;.g out tags center;{NearbyPlaces}");
        return RunAsync(query, ct);
    }

    public Task<IReadOnlyList<Course>> FindInStateAsync(string stateCode, CancellationToken ct = default)
    {
        var code = stateCode.Trim().ToUpperInvariant();
        var query =
            $"[out:json][timeout:60];area[\"ISO3166-2\"=\"US-{code}\"][\"admin_level\"=\"4\"]->.s;" +
            "nwr[\"leisure\"=\"golf_course\"](area.s)->.g;.g out tags center 500;" + NearbyPlaces;
        return RunAsync(query, ct);
    }

    private async Task<IReadOnlyList<Course>> RunAsync(string query, CancellationToken ct)
    {
        Exception? lastError = null;

        // Public Overpass servers are often busy for a few seconds at a time,
        // so try every server, wait briefly, and go round once more.
        for (var round = 0; round < 2; round++)
        {
            if (round > 0) await Task.Delay(TimeSpan.FromSeconds(3), ct);

            foreach (var endpoint in Endpoints)
            {
                using var perServer = CancellationTokenSource.CreateLinkedTokenSource(ct);
                perServer.CancelAfter(PerServerTimeout);
                try
                {
                    using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["data"] = query });
                    using var response = await http.PostAsync(endpoint, content, perServer.Token);
                    if (!response.IsSuccessStatusCode)
                    {
                        lastError = new HttpRequestException($"Overpass returned {(int)response.StatusCode}.");
                        continue; // 429 / 502 / 504 mean the server is busy; try the next one.
                    }

                    var mediaType = response.Content.Headers.ContentType?.MediaType ?? "";
                    if (!mediaType.Contains("json", StringComparison.OrdinalIgnoreCase))
                    {
                        lastError = new HttpRequestException($"Overpass server answered with {mediaType}, not data.");
                        continue; // A server with a database problem answers with an HTML error page.
                    }

                    var body = await response.Content.ReadFromJsonAsync<OverpassResponse>(cancellationToken: perServer.Token);

                    // Some servers answer 200 with an "error" (for example a block on the caller) or a
                    // "runtime error" remark and no results. Treat those as failures, not as zero courses.
                    if (body is null || body.Elements is null || !string.IsNullOrWhiteSpace(body.Error) ||
                        (body.Remark?.Contains("error", StringComparison.OrdinalIgnoreCase) ?? false))
                    {
                        lastError = new HttpRequestException($"Overpass server error: {body?.Error ?? body?.Remark ?? "no data"}");
                        continue;
                    }

                    return Map(body.Elements);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
                {
                    lastError = ex; // Includes this server's own timeout.
                }
            }
        }

        throw new CourseLookupException("The course map servers are in a rain delay. Please try again in a minute.", lastError);
    }

    private static List<Course> Map(IEnumerable<OverpassElement> elements)
    {
        var courses = new List<Course>();
        var places = new List<(string Name, double Lat, double Lon, double Weight)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var e in elements)
        {
            var tags = e.Tags ?? new Dictionary<string, string>();
            if (!tags.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name)) continue;

            if (tags.TryGetValue("place", out var placeKind) && !tags.ContainsKey("leisure"))
            {
                if (e.Lat is double plat && e.Lon is double plon)
                {
                    places.Add((name.Trim(), plat, plon, PlaceWeight.GetValueOrDefault(placeKind, 1.2)));
                }
                continue;
            }
            if (!tags.TryGetValue("leisure", out var leisure) || leisure != "golf_course") continue;

            tags.TryGetValue("access", out var access);
            if (access is not null && ClosedAccess.Contains(access)) continue;

            tags.TryGetValue("golf:course", out var golfCourse);
            if (string.Equals(golfCourse, "driving_range", StringComparison.OrdinalIgnoreCase)) continue;

            var lat = e.Lat ?? e.Center?.Lat;
            var lon = e.Lon ?? e.Center?.Lon;
            if (lat is null || lon is null) continue;

            // The same course is sometimes mapped twice (an area and a point). Keep one.
            var key = string.Create(CultureInfo.InvariantCulture, $"{name.Trim()}|{lat.Value:F2}|{lon.Value:F2}");
            if (!seen.Add(key)) continue;

            courses.Add(new Course
            {
                Id = $"{e.Type}/{e.Id}",
                Name = name.Trim(),
                Lat = lat.Value,
                Lon = lon.Value,
                Website = FirstTag(tags, "website", "contact:website", "url"),
                Phone = FirstTag(tags, "phone", "contact:phone"),
                Holes = DescribeHoles(golfCourse, FirstTag(tags, "holes", "golf:holes")),
                Access = access?.ToLowerInvariant(),
                Street = JoinStreet(FirstTag(tags, "addr:housenumber"), FirstTag(tags, "addr:street")),
                City = FirstTag(tags, "addr:city"),
                State = FirstTag(tags, "addr:state"),
                Postcode = FirstTag(tags, "addr:postcode"),
                Operator = FirstTag(tags, "operator")
            });
        }

        // Courses without a mapped city get the nearest town or neighborhood (within 5 miles).
        if (places.Count > 0)
        {
            foreach (var c in courses.Where(c => string.IsNullOrWhiteSpace(c.City)))
            {
                var best = places
                    .Select(p => (p.Name, Miles: GeoService.DistanceMiles(c.Lat, c.Lon, p.Lat, p.Lon), Score: GeoService.DistanceMiles(c.Lat, c.Lon, p.Lat, p.Lon) * p.Weight))
                    .Where(p => p.Miles <= 5)
                    .OrderBy(p => p.Score)
                    .FirstOrDefault();
                if (best.Name is not null) c.NearPlace = best.Name;
            }
        }

        return courses;
    }

    private static string? FirstTag(Dictionary<string, string> tags, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (tags.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return null;
    }

    private static string? JoinStreet(string? number, string? street) =>
        street is null ? null : string.IsNullOrEmpty(number) ? street : $"{number} {street}";

    private static string? DescribeHoles(string? golfCourse, string? holes)
    {
        if (!string.IsNullOrWhiteSpace(holes) && int.TryParse(holes, out var n)) return $"{n} holes";
        return golfCourse?.ToLowerInvariant() switch
        {
            "9_hole" => "9 holes",
            "18_hole" => "18 holes",
            "27_hole" => "27 holes",
            "36_hole" => "36 holes",
            "pitch_and_putt" => "Pitch & putt",
            _ => null
        };
    }

    private sealed class OverpassResponse
    {
        [JsonPropertyName("elements")] public List<OverpassElement>? Elements { get; set; }
        [JsonPropertyName("remark")] public string? Remark { get; set; }
        [JsonPropertyName("error")] public string? Error { get; set; }
    }

    private sealed class OverpassElement
    {
        [JsonPropertyName("type")] public string Type { get; set; } = "";
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("lat")] public double? Lat { get; set; }
        [JsonPropertyName("lon")] public double? Lon { get; set; }
        [JsonPropertyName("center")] public OverpassCenter? Center { get; set; }
        [JsonPropertyName("tags")] public Dictionary<string, string>? Tags { get; set; }
    }

    private sealed class OverpassCenter
    {
        [JsonPropertyName("lat")] public double Lat { get; set; }
        [JsonPropertyName("lon")] public double Lon { get; set; }
    }
}

public sealed class CourseLookupException(string message, Exception? inner) : Exception(message, inner);
