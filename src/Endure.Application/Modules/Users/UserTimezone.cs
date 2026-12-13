namespace Endure.Application.Modules.Users;

internal static class UserTimezone
{
    internal static DateOnly Today(string timezone)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timezone);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

        return DateOnly.FromDateTime(localNow);
    }
}
