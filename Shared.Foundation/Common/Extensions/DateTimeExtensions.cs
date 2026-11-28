namespace Shared.Foundation.Common.Extensions;

/// <summary>
/// Extension methods for DateTime.
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// Checks if a date is in the past.
    /// </summary>
    public static bool IsInPast(this DateTime date)
    {
        return date < DateTime.UtcNow;
    }

    /// <summary>
    /// Checks if a date is in the future.
    /// </summary>
    public static bool IsInFuture(this DateTime date)
    {
        return date > DateTime.UtcNow;
    }

    /// <summary>
    /// Converts a DateTime to Unix timestamp.
    /// </summary>
    public static long ToUnixTimestamp(this DateTime date)
    {
        return ((DateTimeOffset)date).ToUnixTimeSeconds();
    }

    /// <summary>
    /// Gets the start of the day for a DateTime.
    /// </summary>
    public static DateTime StartOfDay(this DateTime date)
    {
        return date.Date;
    }

    /// <summary>
    /// Gets the end of the day for a DateTime.
    /// </summary>
    public static DateTime EndOfDay(this DateTime date)
    {
        return date.Date.AddDays(1).AddTicks(-1);
    }
}
