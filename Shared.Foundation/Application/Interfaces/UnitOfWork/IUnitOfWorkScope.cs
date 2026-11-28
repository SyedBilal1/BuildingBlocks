namespace Shared.Foundation.Application.Interfaces.UnitOfWork;

/// <summary>
/// Represents an isolated Unit of Work scope.
/// Disposing the scope will dispose the underlying Unit of Work and its dependencies.
/// </summary>
public interface IUnitOfWorkScope : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the Unit of Work instance created for this scope.
    /// </summary>
    IUnitOfWork UnitOfWork { get; }
}