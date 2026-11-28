using System.Reflection;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Makes a service's OpenAPI schemas follow its C# nullability: every non-nullable property, of a
/// reference type (<c>string Name</c>) or a value type (<c>int Count</c>, <c>DateTime AsOf</c>), is
/// listed in its schema's <c>required</c> and is not nullable, while a nullable one
/// (<c>string? Note</c>, <c>int? Limit</c>, <c>Child? OptionalChild</c>) stays optional and nullable.
/// Consumers that generate types from the document then see the same nullability as the producer.
/// </summary>
/// <remarks>
/// Unlike <see cref="ContractGateServiceExtensions"/>, this setup has no environment guard: the
/// services export their committed contract with <c>dotnet swagger tofile</c> under
/// <c>ASPNETCORE_ENVIRONMENT=Production</c>, and that export must be the strict document.
/// </remarks>
public static class NullableSchemaOpenApiExtensions
{
    /// <summary>Honours nullable reference types and nullable value types in every generated schema.</summary>
    /// <param name="options">The Swashbuckle generator options of the service.</param>
    /// <returns>The same options for chaining.</returns>
    public static SwaggerGenOptions AddSharedFoundationNullableSchemas(this SwaggerGenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.SupportNonNullableReferenceTypes();
        // Swashbuckle lists every non-nullable member in required with this option, value types included.
        options.NonNullableReferenceTypesAsRequired();
        options.SchemaFilter<NullableReferencePropertySchemaFilter>();
        return options;
    }

    /// <summary>
    /// OpenAPI 3.0 ignores <c>nullable</c> beside a bare <c>$ref</c>, so Swashbuckle writes a nullable
    /// property whose schema is a reference (<c>Child? OptionalChild</c>) exactly like a non-nullable
    /// one. This filter rewrites only those properties as <c>allOf: [$ref]</c> with
    /// <c>nullable: true</c>; non-nullable references stay bare <c>$ref</c>s.
    /// </summary>
    internal sealed class NullableReferencePropertySchemaFilter(ISerializerDataContractResolver dataContractResolver) : ISchemaFilter
    {
        private readonly NullabilityInfoContext _nullability = new();

        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is not OpenApiSchema { Properties.Count: > 0 } objectSchema)
            {
                return;
            }

            var dataContract = dataContractResolver.GetDataContractForType(context.Type);
            if (dataContract.DataType != DataType.Object || dataContract.ObjectProperties is null)
            {
                return;
            }

            var properties = objectSchema.Properties;
            foreach (var property in dataContract.ObjectProperties)
            {
                if (properties.TryGetValue(property.Name, out var propertySchema)
                    && propertySchema is OpenApiSchemaReference reference
                    && IsNullable(property))
                {
                    properties[property.Name] = new OpenApiSchema { AllOf = [reference], Type = JsonSchemaType.Null };
                }
            }
        }

        private bool IsNullable(DataProperty property)
        {
            if (property.MemberType.IsValueType)
            {
                return Nullable.GetUnderlyingType(property.MemberType) is not null;
            }

            var state = property.MemberInfo switch
            {
                PropertyInfo info => _nullability.Create(info).ReadState,
                FieldInfo info => _nullability.Create(info).ReadState,
                _ => NullabilityState.Unknown,
            };
            return state != NullabilityState.NotNull;
        }
    }
}
