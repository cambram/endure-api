namespace Endure.Application.Common.Exceptions;

public sealed class StravaRateLimitException : Exception
{
    public StravaRateLimitException(string message)
        : base(message)
    {
    }
}
