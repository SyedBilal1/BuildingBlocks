namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Interface for queries that return data without modifying system state.
/// Queries should be idempotent and side-effect free.
/// </summary>
/// <typeparam name="TResponse">The type of the response returned by the query.</typeparam>
/// <example>
/// <code>
/// public class GetUserByIdQuery : IQuery&lt;UserDto&gt;
/// {
///     public Guid UserId { get; set; }
/// }
/// </code>
/// </example>
public interface IQuery<out TResponse> : IRequest<TResponse>
{
}
