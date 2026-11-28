namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Marker interface for commands that don't return a value (void operations).
/// Commands represent write operations that change system state.
/// </summary>
/// <example>
/// <code>
/// public class CreateUserCommand : ICommand
/// {
///     public string Email { get; set; }
///     public string Password { get; set; }
/// }
/// </code>
/// </example>
public interface ICommand : IRequest<Unit>
{
}
