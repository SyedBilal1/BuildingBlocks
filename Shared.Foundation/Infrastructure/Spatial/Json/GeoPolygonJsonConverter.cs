using System.Text.Json.Serialization;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Extensions;

namespace Shared.Foundation.Infrastructure.Spatial.Json;

/// <summary>
/// Serializes <see cref="GeoPolygon"/> as a GeoJSON <c>Polygon</c> geometry.
/// </summary>
public sealed class GeoPolygonJsonConverter : JsonConverter<GeoPolygon>
{
    public override GeoPolygon Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var polygon = GeoJsonGeometry.Read<Polygon>(ref reader, "Polygon");
        return GeoJsonGeometry.Convert(polygon.ToGeoPolygon);
    }

    public override void Write(Utf8JsonWriter writer, GeoPolygon value, JsonSerializerOptions options) =>
        GeoJsonGeometry.Write(writer, value.ToPolygon());
}
