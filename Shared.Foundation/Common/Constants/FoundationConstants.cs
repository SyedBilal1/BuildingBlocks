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

    /// <summary>
    /// Spatial reference and geodesy constants.
    /// </summary>
    public static class Spatial
    {
        public const int Wgs84Srid = 4326;
        public const int WebMercatorSrid = 3857;
        public const double EarthMeanRadiusMeters = 6_371_008.8;
        public const double MinLatitude = -90;
        public const double MaxLatitude = 90;
        public const double MinLongitude = -180;
        public const double MaxLongitude = 180;
    }
}
