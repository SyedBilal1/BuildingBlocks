using System.Text.Json.Serialization;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Extensions;

namespace Shared.Foundation.Infrastructure.Spatial.Json;

/// <summary>
/// Serializes <see cref="GeoPoint"/> as a GeoJSON <c>Point</c> geometry.
/// </summary>
public sealed class GeoPointJsonConverter : JsonConverter<GeoPoint>
{
    public override GeoPoint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var point = GeoJsonGeometry.Read<Point>(ref reader, "Point");
        return GeoJsonGeometry.Convert(point.ToGeoPoint);
    }

    public override void Write(Utf8JsonWriter writer, GeoPoint value, JsonSerializerOptions options) =>
        GeoJsonGeometry.Write(writer, value.ToPoint());
}
