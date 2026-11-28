namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Interface for command handlers that process commands and return a value.
/// </summary>
/// <typeparam name="TCommand">The type of command to handle.</typeparam>
/// <typeparam name="TResponse">The type of response returned by the handler.</typeparam>
/// <example>
/// <code>
/// public class CreateUserCommandHandler : ICommandHandler&lt;CreateUserCommand, Guid&gt;
/// {
///     public async Task&lt;Guid&gt; Handle(CreateUserCommand request, CancellationToken cancellationToken)
///     {
///         // Command handling logic
///         return userId;
///     }
/// }
/// </code>
/// </example>
public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
}
