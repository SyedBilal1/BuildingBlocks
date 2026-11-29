using System.Text.Json.Serialization;

namespace Shared.Foundation.Infrastructure.Spatial.Json;

/// <summary>
/// Serializes <see cref="BoundingBox"/> as an RFC 7946 bbox array: <c>[minLongitude, minLatitude, maxLongitude, maxLatitude]</c>.
/// </summary>
public sealed class BoundingBoxJsonConverter : JsonConverter<BoundingBox>
{
    private const int ValueCount = 4;
    private const string FormatMessage =
        "A bounding box must be a JSON array of four numbers: [minLongitude, minLatitude, maxLongitude, maxLatitude].";

    public override BoundingBox Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException(FormatMessage);
        }

        Span<double> values = stackalloc double[ValueCount];
        var count = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.Number || count == ValueCount)
            {
                throw new JsonException(FormatMessage);
            }

            values[count++] = reader.GetDouble();
        }

        if (count != ValueCount)
        {
            throw new JsonException(FormatMessage);
        }

        var (minLongitude, minLatitude, maxLongitude, maxLatitude) = (values[0], values[1], values[2], values[3]);
        return GeoJsonGeometry.Convert(() => new BoundingBox(minLatitude, minLongitude, maxLatitude, maxLongitude));
    }

    public override void Write(Utf8JsonWriter writer, BoundingBox value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(value.MinLongitude);
        writer.WriteNumberValue(value.MinLatitude);
        writer.WriteNumberValue(value.MaxLongitude);
        writer.WriteNumberValue(value.MaxLatitude);
        writer.WriteEndArray();
    }
}
