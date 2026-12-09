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

    /// <summary>Nearest mapped town or neighborhood, used when the course has no address tags.</summary>
    public string? NearPlace { get; set; }

    /// <summary>The state the search was in, used when the course has no state tag.</summary>
    public string? StateHint { get; set; }

    /// <summary>True when OSM marks the course as open to the public.</summary>
    public bool IsMarkedPublic => Access is "yes" or "public" or "permissive" or "customers";

    public string AccessLabel => IsMarkedPublic ? "Public" : "Call to confirm public play";

    public string Locality
    {
        get
        {
            var state = string.IsNullOrWhiteSpace(State) ? StateHint : State;
            if (!string.IsNullOrWhiteSpace(City))
            {
                return string.Join(", ", new[] { City, state }.Where(p => !string.IsNullOrWhiteSpace(p)));
            }
            if (!string.IsNullOrWhiteSpace(NearPlace))
            {
                return string.IsNullOrWhiteSpace(state) ? $"Near {NearPlace}" : $"Near {NearPlace}, {state}";
            }
            return string.IsNullOrWhiteSpace(state) ? "Town not listed on the map" : $"Town not listed, {state}";
        }
    }

    /// <summary>Street address line, when the map has one.</summary>
    public string? StreetLine =>
        string.IsNullOrWhiteSpace(Street) ? null
        : string.IsNullOrWhiteSpace(Postcode) ? Street : $"{Street} {Postcode}";
}

/// <summary>A third-party booking site listed on the Booking Sites tab (links only, no copied deals).</summary>
public sealed class Vendor
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Url { get; set; } = "";
    public string SearchDomain { get; set; } = "";
    public string PartnerUrl { get; set; } = "";
    public string LastVerified { get; set; } = "";
}

/// <summary>Specials a course or operator publishes on its own website, checked by hand.</summary>
public sealed class CourseSpecial
{
    public string Id { get; set; } = "";
    public string Operator { get; set; } = "";
    public string State { get; set; } = "";
    public List<string> CourseNames { get; set; } = [];
    public List<string> Specials { get; set; } = [];
    public string RatesUrl { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string LastVerified { get; set; } = "";

    public bool Matches(Course course, string? stateCode)
    {
        var courseState = course.State ?? stateCode;
        if (!string.IsNullOrEmpty(State) && !string.IsNullOrEmpty(courseState) &&
            !string.Equals(State, courseState, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(UsStates.NameFor(State), courseState, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return CourseNames.Any(n => course.Name.Contains(n, StringComparison.OrdinalIgnoreCase));
    }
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

    /// <summary>"$73" for whole dollars, "$39.50" otherwise.</summary>
    public static string Price(decimal value) =>
        value == decimal.Truncate(value)
            ? "$" + value.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture)
            : Money(value);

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

/// <summary>
/// Green fees copied by hand from a course's official rate sheet (data/course-rates.json),
/// plus direct links to its rates, tee time and membership pages.
/// </summary>
public sealed class CourseRates
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string State { get; set; } = "";
    /// <summary>Text that must appear in the mapped course name (any one of them).</summary>
    public List<string> Match { get; set; } = [];
    /// <summary>Text that rules a mapped course out, e.g. "Executive" for a sister 9-hole course.</summary>
    public List<string> Exclude { get; set; } = [];
    public string Operator { get; set; } = "";
    public string RatesUrl { get; set; } = "";
    public string? TeeTimesUrl { get; set; }
    public string? MembershipUrl { get; set; }
    public string MembershipLabel { get; set; } = "Memberships";
    public string SourceUrl { get; set; } = "";
    public string LastVerified { get; set; } = "";
    public List<RateSheet> Sheets { get; set; } = [];

    public bool Matches(Course course, string? stateCode)
    {
        var courseState = string.IsNullOrWhiteSpace(course.State) ? stateCode : course.State;
        if (!string.IsNullOrEmpty(State) && !string.IsNullOrEmpty(courseState) &&
            !string.Equals(State, courseState, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(UsStates.NameFor(State), courseState, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return Match.Any(m => course.Name.Contains(m, StringComparison.OrdinalIgnoreCase)) &&
               !Exclude.Any(x => course.Name.Contains(x, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The newest sheet already in effect on the given day (or the earliest one if none is yet).</summary>
    public RateSheet? CurrentSheet(DateOnly today) =>
        Sheets.Where(s => s.EffectiveDate <= today).MaxBy(s => s.EffectiveDate)
        ?? Sheets.MinBy(s => s.EffectiveDate);

    /// <summary>The next sheet that starts after the given day, if the course has published one.</summary>
    public RateSheet? UpcomingSheet(DateOnly today) =>
        Sheets.Where(s => s.EffectiveDate > today).MinBy(s => s.EffectiveDate);
}

public sealed class RateSheet
{
    public string Title { get; set; } = "";
    public string Effective { get; set; } = "";
    public string? PdfUrl { get; set; }
    public List<string> Columns { get; set; } = [];
    public List<RateRow> Rows { get; set; } = [];
    public List<string> Fees { get; set; } = [];
    public List<string> Notes { get; set; } = [];

    [JsonIgnore]
    public DateOnly EffectiveDate =>
        DateOnly.TryParseExact(Effective, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : DateOnly.MinValue;

    /// <summary>False when the course's page doesn't give an effective date.</summary>
    [JsonIgnore]
    public bool HasEffectiveDate => EffectiveDate != DateOnly.MinValue;

    [JsonIgnore]
    public string EffectiveLabel =>
        EffectiveDate == DateOnly.MinValue ? Effective
        : EffectiveDate.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The lowest listed price on the sheet, for the "from" badge.</summary>
    [JsonIgnore]
    public decimal? LowestPrice => Rows.SelectMany(r => r.Prices).Where(p => p is > 0).Min();
}

public sealed class RateRow
{
    public string Label { get; set; } = "";
    /// <summary>One price per column; null where the sheet says N/A.</summary>
    public List<decimal?> Prices { get; set; } = [];
}
