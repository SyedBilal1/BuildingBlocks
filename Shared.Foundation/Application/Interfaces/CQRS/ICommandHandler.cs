namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Interface for command handlers that process commands without returning a value.
/// </summary>
/// <typeparam name="TCommand">The type of command to handle.</typeparam>
/// <example>
/// <code>
/// public class CreateUserCommandHandler : ICommandHandler&lt;CreateUserCommand&gt;
/// {
///     public async Task&lt;Unit&gt; Handle(CreateUserCommand request, CancellationToken cancellationToken)
///     {
///         // Command handling logic
///         return Unit.Value;
///     }
/// }
/// </code>
/// </example>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Unit>
    where TCommand : ICommand
{
}
