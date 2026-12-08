using System.Text.Json.Serialization;

namespace ForeLess.Models;

/// <summary>A golf course found in OpenStreetMap.</summary>
public sealed class Course
{
    public required string Id { get; init; }          // e.g. "way/123456"
    public required string Name { get; init; }
    public double Lat { get; init; }
    public double Lon { get; init; }
    public double? DistanceMiles { get; set; }
    public string? Website { get; init; }
    public string? Phone { get; init; }
    public string? Holes { get; init; }
    public string? Access { get; init; }
    public string? Street { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? Postcode { get; init; }
    public string? Operator { get; init; }

    /// <summary>True when OSM marks the course as open to the public.</summary>
    public bool IsMarkedPublic => Access is "yes" or "public" or "permissive" or "customers";

    public string AccessLabel => IsMarkedPublic ? "Public" : "Call to confirm public play";

    public string Locality
    {
        get
        {
            var parts = new[] { City, State }.Where(p => !string.IsNullOrWhiteSpace(p));
            var text = string.Join(", ", parts);
            return string.IsNullOrEmpty(text) ? "Address not listed" : text;
        }
    }
}

/// <summary>A deal program or booking site shown on the Pro Shop Deals page.</summary>
public sealed class Deal
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Summary { get; set; } = "";
    public string HowToSave { get; set; } = "";
    public string Fees { get; set; } = "";
    public string Url { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string LastVerified { get; set; } = "";
    public List<string> Tags { get; set; } = [];
}

/// <summary>A rate the golfer saw and logged on their own device.</summary>
public sealed class RateEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? CourseId { get; set; }
    public string CourseName { get; set; } = "";
    public string? Zip { get; set; }
    public DateOnly PlayDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public TimeOnly? TeeTime { get; set; }
    public decimal PricePerPlayer { get; set; }
    public int Holes { get; set; } = 18;
    public bool CartIncluded { get; set; }
    public string Source { get; set; } = "Course website";
    public string? Notes { get; set; }
    public DateTime LoggedOn { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public decimal PricePerHole => Holes > 0 ? Math.Round(PricePerPlayer / Holes, 2) : PricePerPlayer;
}

/// <summary>One live tee time returned by an optional rates back end (see README).</summary>
public sealed class TeeTimeOffer
{
    public string CourseName { get; set; } = "";
    public DateTime TeeTime { get; set; }
    public decimal PricePerPlayer { get; set; }
    public int Holes { get; set; } = 18;
    public int MaxPlayers { get; set; } = 4;
    public bool IsDeal { get; set; }
    public string Provider { get; set; } = "";
    public string BookingUrl { get; set; } = "";
}

/// <summary>Formatting helpers. The app runs with invariant culture, so currency is formatted by hand.</summary>
public static class Fmt
{
    public static string Money(decimal value) =>
        "$" + value.ToString("#,##0.00", System.Globalization.CultureInfo.InvariantCulture);

    public static string Miles(double value) =>
        value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " mi";
}

public sealed record ZipPlace(string Zip, string City, string StateCode, string StateName, double Lat, double Lon);

public sealed record UsState(string Code, string Name);

public static class UsStates
{
    public static readonly IReadOnlyList<UsState> All =
    [
        new("AL", "Alabama"), new("AK", "Alaska"), new("AZ", "Arizona"), new("AR", "Arkansas"),
        new("CA", "California"), new("CO", "Colorado"), new("CT", "Connecticut"), new("DE", "Delaware"),
        new("DC", "District of Columbia"), new("FL", "Florida"), new("GA", "Georgia"), new("HI", "Hawaii"),
        new("ID", "Idaho"), new("IL", "Illinois"), new("IN", "Indiana"), new("IA", "Iowa"),
        new("KS", "Kansas"), new("KY", "Kentucky"), new("LA", "Louisiana"), new("ME", "Maine"),
        new("MD", "Maryland"), new("MA", "Massachusetts"), new("MI", "Michigan"), new("MN", "Minnesota"),
        new("MS", "Mississippi"), new("MO", "Missouri"), new("MT", "Montana"), new("NE", "Nebraska"),
        new("NV", "Nevada"), new("NH", "New Hampshire"), new("NJ", "New Jersey"), new("NM", "New Mexico"),
        new("NY", "New York"), new("NC", "North Carolina"), new("ND", "North Dakota"), new("OH", "Ohio"),
        new("OK", "Oklahoma"), new("OR", "Oregon"), new("PA", "Pennsylvania"), new("RI", "Rhode Island"),
        new("SC", "South Carolina"), new("SD", "South Dakota"), new("TN", "Tennessee"), new("TX", "Texas"),
        new("UT", "Utah"), new("VT", "Vermont"), new("VA", "Virginia"), new("WA", "Washington"),
        new("WV", "West Virginia"), new("WI", "Wisconsin"), new("WY", "Wyoming")
    ];

    public static string NameFor(string? code) =>
        All.FirstOrDefault(s => string.Equals(s.Code, code, StringComparison.OrdinalIgnoreCase))?.Name ?? code ?? "";
}
