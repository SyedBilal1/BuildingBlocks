namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Interface for query handlers that process queries and return data.
/// Query handlers should not modify system state.
/// </summary>
/// <typeparam name="TQuery">The type of query to handle.</typeparam>
/// <typeparam name="TResponse">The type of response returned by the handler.</typeparam>
/// <example>
/// <code>
/// public class GetUserByIdQueryHandler : IQueryHandler&lt;GetUserByIdQuery, UserDto&gt;
/// {
///     public async Task&lt;UserDto&gt; Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
///     {
///         // Query handling logic
///         return userDto;
///     }
/// }
/// </code>
/// </example>
public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
}
