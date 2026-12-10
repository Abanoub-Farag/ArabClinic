namespace ArabClinic.Domain.Common;

/// <summary>
/// Centralizes clinic timezone conversions and current Cairo date/time lookups.
/// </summary>
public static class ClinicTime
{
    public static TimeZoneInfo CairoTimeZone { get; } = ResolveCairoTimeZone();

    public static DateTime UtcNow(TimeProvider? timeProvider = null) =>
        (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public static DateTime NowInCairo(TimeProvider? timeProvider = null) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(UtcNow(timeProvider), CairoTimeZone), DateTimeKind.Unspecified);

    public static DateOnly TodayInCairo(TimeProvider? timeProvider = null) =>
        DateOnly.FromDateTime(NowInCairo(timeProvider));

    public static DateTime UtcToCairoLocal(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, CairoTimeZone), DateTimeKind.Unspecified);
    }

    public static DateTime CairoLocalToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => TimeZoneInfo.ConvertTimeToUtc(value, CairoTimeZone)
    };

    public static DateTime CairoDateAndTimeToUtc(DateOnly date, TimeOnly time)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, CairoTimeZone);
    }

    private static TimeZoneInfo ResolveCairoTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
    }
}
