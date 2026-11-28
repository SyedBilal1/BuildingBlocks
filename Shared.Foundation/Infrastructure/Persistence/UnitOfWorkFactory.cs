using Microsoft.Extensions.DependencyInjection;
using Shared.Foundation.Application.Interfaces.UnitOfWork;

namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// Factory for creating isolated Unit of Work instances in their own DI scopes.
/// </summary>
public class UnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IServiceScopeFactory _scopeFactory;

    public UnitOfWorkFactory(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    /// <inheritdoc />
    public IUnitOfWorkScope Create()
    {
        var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        return new UnitOfWorkScope(scope, unitOfWork);
    }

    private sealed class UnitOfWorkScope : IUnitOfWorkScope
    {
        private readonly IServiceScope _scope;
        private bool _disposed;

        public UnitOfWorkScope(IServiceScope scope, IUnitOfWork unitOfWork)
        {
            _scope = scope ?? throw new ArgumentNullException(nameof(scope));
            UnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public IUnitOfWork UnitOfWork { get; }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _scope.Dispose();
            _disposed = true;
        }

        public ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return ValueTask.CompletedTask;
            }

            _disposed = true;

            if (_scope is IAsyncDisposable asyncDisposable)
            {
                return asyncDisposable.DisposeAsync();
            }

            _scope.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}