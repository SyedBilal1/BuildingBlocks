namespace Shared.Foundation.Application.Interfaces.UnitOfWork;

/// <summary>
/// Factory for creating isolated Unit of Work instances.
/// Each instance is created in its own DI scope to ensure isolated DbContext and transactions.
/// </summary>
public interface IUnitOfWorkFactory
{
    /// <summary>
    /// Creates a new <see cref="IUnitOfWork"/> within an isolated scope.
    /// The returned scope must be disposed when work is complete.
    /// </summary>
    IUnitOfWorkScope Create();
}