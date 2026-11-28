namespace Shared.Foundation.Common.Constants;

/// <summary>
/// Common constants used across the foundation library.
/// </summary>
public static class FoundationConstants
{
    /// <summary>
    /// Default pagination constants.
    /// </summary>
    public static class Pagination
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 100;
        public const int DefaultPageNumber = 1;
    }

    /// <summary>
    /// Date format constants.
    /// </summary>
    public static class DateFormats
    {
        public const string DefaultDateFormat = "yyyy-MM-dd";
        public const string DefaultDateTimeFormat = "yyyy-MM-dd HH:mm:ss";
        public const string Iso8601Format = "yyyy-MM-ddTHH:mm:ss.fffZ";
    }

    /// <summary>
    /// HTTP header constants.
    /// </summary>
    public static class HttpHeaders
    {
        public const string Authorization = "Authorization";
        public const string Bearer = "Bearer";
        public const string ContentType = "Content-Type";
        public const string Accept = "Accept";
    }
}
