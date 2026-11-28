namespace Shared.Foundation.Application.Mapping;

/// <summary>
/// Base AutoMapper profile for common mappings.
/// Consuming services should inherit from this to add their own mappings.
/// </summary>
public abstract class BaseAutoMapperProfile : Profile
{
    protected BaseAutoMapperProfile()
    {
        // Common mappings can be configured here
        // Consuming services extend this class to add domain-specific mappings
    }
}
