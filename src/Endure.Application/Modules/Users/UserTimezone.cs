namespace Endure.Application.Modules.Users;

internal static class UserTimezone
{
    internal static DateOnly Today(string timezone)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timezone);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

        return DateOnly.FromDateTime(localNow);
    }

    internal static DateTime LocalMidnightUtc(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        return TimeZoneInfo.ConvertTimeToUtc(localMidnight, timeZone);
    }
}
