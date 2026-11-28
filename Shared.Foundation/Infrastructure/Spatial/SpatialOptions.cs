using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// Spatial configuration bound from the <c>Spatial</c> section.
/// </summary>
public sealed class SpatialOptions
{
    public const string SectionName = "Spatial";

    /// <summary>
    /// SRID applied when none is specified. Defaults to WGS 84 (4326).
    /// </summary>
    public int DefaultSrid { get; set; } = FoundationConstants.Spatial.Wgs84Srid;

    /// <summary>
    /// Additional coordinate systems keyed by SRID with OGC WKT definitions. WGS 84 (4326), Web Mercator (3857),
    /// and WGS 84 UTM zones (32601-32660, 32701-32760) are always available.
    /// </summary>
    public Dictionary<int, string> CoordinateSystems { get; set; } = [];

    /// <summary>
    /// Adds GeoJSON converters to ASP.NET Core minimal API and MVC JSON options.
    /// </summary>
    public bool ConfigureHttpJsonOptions { get; set; } = true;
}
