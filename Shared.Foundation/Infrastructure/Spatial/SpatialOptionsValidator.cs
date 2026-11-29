using ProjNet.CoordinateSystems;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// Fails startup when the default SRID is unknown or a configured coordinate system cannot be parsed.
/// </summary>
internal sealed class SpatialOptionsValidator : IValidateOptions<SpatialOptions>
{
    public ValidateOptionsResult Validate(string? name, SpatialOptions options)
    {
        List<string> failures = [];
        var factory = new CoordinateSystemFactory();

        foreach (var (srid, wkt) in options.CoordinateSystems)
        {
            if (srid <= 0)
            {
                failures.Add($"{SpatialOptions.SectionName}:CoordinateSystems key {srid} must be a positive SRID.");
            }

            try
            {
                factory.CreateFromWkt(wkt);
            }
            catch (Exception exception)
            {
                failures.Add($"{SpatialOptions.SectionName}:CoordinateSystems:{srid} is not a valid WKT coordinate system: {exception.Message}");
            }
        }

        if (!CoordinateTransformationProvider.IsBuiltIn(options.DefaultSrid)
            && !options.CoordinateSystems.ContainsKey(options.DefaultSrid))
        {
            failures.Add($"{SpatialOptions.SectionName}:DefaultSrid {options.DefaultSrid} is not a registered coordinate system.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
