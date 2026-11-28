namespace Shared.Foundation.Application.DTOs;

/// <summary>
/// DTO with audit information.
/// </summary>
public abstract class AuditableDto : BaseDto
{
    /// <summary>
    /// Gets or sets the creation date.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the user who created the record.
    /// </summary>
    public string? CreatedBy { get; set; }

    /// <summary>
    /// Gets or sets the last modification date.
    /// </summary>
    public DateTime? ModifiedAt { get; set; }

    /// <summary>
    /// Gets or sets the user who last modified the record.
    /// </summary>
    public string? ModifiedBy { get; set; }
}
