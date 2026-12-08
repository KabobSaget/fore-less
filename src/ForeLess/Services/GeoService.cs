using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ForeLess.Models;

namespace ForeLess.Services;

/// <summary>Turns a US ZIP code into a place and coordinates (Zippopotam.us, with OpenStreetMap Nominatim as backup).</summary>
public sealed partial class GeoService(HttpClient http)
{
    private const string ZipApi = "https://api.zippopotam.us/us/";
    private const string NominatimApi = "https://nominatim.openstreetmap.org/search";

    [GeneratedRegex(@"^\d{5}$")]
    private static partial Regex ZipPattern();

    public static bool IsValidZip(string? zip) => zip is not null && ZipPattern().IsMatch(zip.Trim());

    /// <summary>
    /// Returns null when the ZIP code does not exist. Uses Zippopotam.us first and falls back to
    /// OpenStreetMap Nominatim (one request per search, within its usage policy) if that fails.
    /// </summary>
    public async Task<ZipPlace?> LookupZipAsync(string zip, CancellationToken ct = default)
    {
        zip = zip.Trim();
        if (!IsValidZip(zip)) return null;
        if (Cache.TryGetValue(zip, out var cached)) return cached;

        Exception? primaryError = null;
        try
        {
            var place = await FromZippopotamAsync(zip, ct);
            if (place is not null) return Cache[zip] = place;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (ct.IsCancellationRequested) throw;
            primaryError = ex;
        }

        try
        {
            var place = await FromNominatimAsync(zip, ct);
            if (place is not null) Cache[zip] = place;
            return place;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (ct.IsCancellationRequested) throw;
            // Both services failed. Report a connection problem only if the first one also failed.
            if (primaryError is not null) throw new HttpRequestException("ZIP lookup is unavailable.", ex);
            return null;
        }
    }

    private static readonly Dictionary<string, ZipPlace> Cache = new();

    private async Task<ZipPlace?> FromZippopotamAsync(string zip, CancellationToken ct)
    {
        using var response = await http.GetAsync(ZipApi + zip, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<ZipResponse>(cancellationToken: ct);
        var place = body?.Places?.FirstOrDefault();
        if (place is null) return null;

        if (!double.TryParse(place.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(place.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return null;
        }

        return new ZipPlace(zip, place.PlaceName ?? "", place.StateAbbreviation ?? "", place.State ?? "", lat, lon);
    }

    private async Task<ZipPlace?> FromNominatimAsync(string zip, CancellationToken ct)
    {
        var url = $"{NominatimApi}?postalcode={zip}&countrycodes=us&format=jsonv2&addressdetails=1&limit=1";
        using var doc = await http.GetFromJsonAsync<JsonDocument>(url, ct);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
        {
            return null;
        }

        var hit = doc.RootElement[0];
        if (!double.TryParse(hit.GetProperty("lat").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(hit.GetProperty("lon").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return null;
        }

        string? Field(JsonElement obj, params string[] names)
        {
            foreach (var n in names)
            {
                if (obj.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String) return v.GetString();
            }
            return null;
        }

        var address = hit.TryGetProperty("address", out var a) ? a : default;
        var iso = address.ValueKind == JsonValueKind.Object ? Field(address, "ISO3166-2-lvl4") : null; // e.g. "US-CA"
        var stateCode = iso is { Length: 5 } && iso.StartsWith("US-", StringComparison.Ordinal) ? iso[3..] : "";
        var stateName = address.ValueKind == JsonValueKind.Object ? Field(address, "state") ?? UsStates.NameFor(stateCode) : UsStates.NameFor(stateCode);
        var city = address.ValueKind == JsonValueKind.Object ? Field(address, "city", "town", "village", "hamlet", "suburb", "county") ?? "" : "";

        return new ZipPlace(zip, city, stateCode, stateName ?? "", lat, lon);
    }
    /// <summary>Great-circle distance in miles (haversine formula).</summary>
    public static double DistanceMiles(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusMiles = 3958.8;
        static double Rad(double deg) => deg * Math.PI / 180.0;

        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return earthRadiusMiles * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private sealed class ZipResponse
    {
        [JsonPropertyName("post code")] public string? PostCode { get; set; }
        [JsonPropertyName("places")] public List<ZipPlaceDto>? Places { get; set; }
    }

    private sealed class ZipPlaceDto
    {
        [JsonPropertyName("place name")] public string? PlaceName { get; set; }
        [JsonPropertyName("state")] public string? State { get; set; }
        [JsonPropertyName("state abbreviation")] public string? StateAbbreviation { get; set; }
        [JsonPropertyName("latitude")] public string? Latitude { get; set; }
        [JsonPropertyName("longitude")] public string? Longitude { get; set; }
    }
}
