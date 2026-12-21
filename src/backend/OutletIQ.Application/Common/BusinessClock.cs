using Microsoft.Extensions.Options;

namespace OutletIQ.Application.Common;

public sealed class BusinessOptions
{
    public const string SectionName = "Business";

    /// <summary>IANA time zone the outlets trade in. "Today" for reports and day close is based on it.</summary>
    public string TimeZone { get; set; } = "Asia/Kolkata";
}

/// <summary>
/// Gives the current business date in the outlets' time zone. Servers usually run in UTC,
/// and between 00:00 and 05:30 IST the UTC date is still "yesterday", so using DateTime.UtcNow
/// for business dates would put early-morning sales on the wrong day.
/// </summary>
public interface IBusinessClock
{
    DateOnly Today { get; }
}

internal sealed class BusinessClock(TimeProvider clock, IOptions<BusinessOptions> options) : IBusinessClock
{
    private readonly TimeZoneInfo _zone = ResolveZone(options.Value.TimeZone);

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), _zone).DateTime);

    private static TimeZoneInfo ResolveZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            // Minimal container images may ship without tzdata. IST has no daylight saving, so a fixed offset is exact.
            return TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(5.5), id, id);
        }
    }
}
