using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ForeLess.Models;

namespace ForeLess.Services;

/// <summary>Turns a US ZIP code into a place and coordinates using the free Zippopotam.us API.</summary>
public sealed partial class GeoService(HttpClient http)
{
    private const string ZipApi = "https://api.zippopotam.us/us/";

    [GeneratedRegex(@"^\d{5}$")]
    private static partial Regex ZipPattern();

    public static bool IsValidZip(string? zip) => zip is not null && ZipPattern().IsMatch(zip.Trim());

    /// <summary>Returns null when the ZIP code does not exist.</summary>
    public async Task<ZipPlace?> LookupZipAsync(string zip, CancellationToken ct = default)
    {
        zip = zip.Trim();
        if (!IsValidZip(zip)) return null;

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
