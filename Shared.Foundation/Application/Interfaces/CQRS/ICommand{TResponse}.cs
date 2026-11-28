namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Interface for commands that return a value.
/// Commands represent write operations that change system state and return a result.
/// </summary>
/// <typeparam name="TResponse">The type of the response returned by the command.</typeparam>
/// <example>
/// <code>
/// public class CreateUserCommand : ICommand&lt;Guid&gt;
/// {
///     public string Email { get; set; }
///     public string Password { get; set; }
/// }
/// </code>
/// </example>
public interface ICommand<out TResponse> : IRequest<TResponse>
{
}
