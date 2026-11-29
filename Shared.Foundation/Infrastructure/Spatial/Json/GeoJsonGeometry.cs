using NetTopologySuite.Geometries;

namespace Shared.Foundation.Infrastructure.Spatial.Json;

/// <summary>
/// Shared GeoJSON geometry read/write used by the value-object converters.
/// </summary>
internal static class GeoJsonGeometry
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { SpatialJsonSerializerOptionsExtensions.CreateGeoJsonConverterFactory() },
    };

    public static TGeometry Read<TGeometry>(ref Utf8JsonReader reader, string geoJsonType) where TGeometry : Geometry
    {
        Geometry? geometry;
        try
        {
            geometry = JsonSerializer.Deserialize<Geometry>(ref reader, Options);
        }
        catch (ArgumentException exception)
        {
            // NetTopologySuite reports unknown "type" values as ArgumentException.
            throw new JsonException(exception.Message, exception);
        }

        return geometry as TGeometry ?? throw new JsonException($"Expected a GeoJSON {geoJsonType} geometry.");
    }

    public static void Write(Utf8JsonWriter writer, Geometry geometry) =>
        JsonSerializer.Serialize(writer, geometry, Options);

    /// <summary>
    /// Surfaces domain validation failures as <see cref="JsonException"/> so model binding reports a 400.
    /// </summary>
    public static TResult Convert<TResult>(Func<TResult> create)
    {
        try
        {
            return create();
        }
        catch (ValidationException exception)
        {
            throw new JsonException(string.Join(" ", exception.Errors.SelectMany(error => error.Value)), exception);
        }
    }
}
