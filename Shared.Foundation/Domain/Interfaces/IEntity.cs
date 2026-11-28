namespace Shared.Foundation.Domain.Interfaces;

/// <summary>
/// Marker interface for domain entities.
/// </summary>
public interface IEntity
{
    /// <summary>
    /// Gets or sets the unique identifier for the entity.
    /// </summary>
    int Id { get; set; }
}
