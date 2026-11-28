namespace Shared.Foundation.Application.Behaviors;

/// <summary>
/// Pipeline behavior that wraps command handlers in a database transaction.
/// Automatically commits on success or rolls back on exception.
/// Only applies to commands that implement ICommand or ICommand&lt;TResponse&gt;.
/// </summary>
/// <typeparam name="TRequest">The type of the request.</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
/// <remarks>
/// This behavior ensures that all database changes within a command handler
/// are executed within a single transaction, maintaining data consistency.
/// </remarks>
/// <example>
/// <code>
/// // Automatically wrapped in transaction:
/// public class CreateUserCommand : ICommand&lt;Guid&gt;
/// {
///     public string Email { get; set; }
/// }
/// 
/// public class CreateUserCommandHandler : ICommandHandler&lt;CreateUserCommand, Guid&gt;
/// {
///     private readonly IUnitOfWork _unitOfWork;
///     
///     public async Task&lt;Guid&gt; Handle(CreateUserCommand request, CancellationToken cancellationToken)
///     {
///         // This entire handler is wrapped in a transaction
///         var user = new User { Email = request.Email };
///         await _unitOfWork.Repository&lt;User&gt;().AddAsync(user, cancellationToken);
///         await _unitOfWork.SaveChangesAsync(cancellationToken);
///         return user.Id;
///     }
/// }
/// </code>
/// </example>
public class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IApplicationLogger<TransactionBehavior<TRequest, TResponse>> _logger;
    private readonly IUnitOfWork? _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransactionBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    /// <param name="unitOfWork">The unit of work instance (optional for queries).</param>
    public TransactionBehavior(
        IApplicationLogger<TransactionBehavior<TRequest, TResponse>> logger,
        IUnitOfWork? unitOfWork = null)
    {
        _logger = logger;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Handles the request by wrapping command handlers in a transaction.
    /// </summary>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var typeName = request.GetType().Name;

        // Only apply transaction to commands, not queries
        var requestType = typeof(TRequest);
        var isCommand = requestType.GetInterfaces()
            .Any(i => i == typeof(ICommand) ||
                      (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>)));

        if (request is ISkipTransaction)
        {
            _logger.LogDebug(
                "Skipping transaction for {CommandName} because it implements ISkipTransaction",
                state: new Dictionary<string, object?>
                {
                    ["CommandName"] = typeName
                },
                typeName);
            return await next();
        }

        if (!isCommand || _unitOfWork == null)
        {
            // Not a command or no UnitOfWork available - just execute
            return await next();
        }

        var response = await _unitOfWork.ExecuteInTransactionAsync(
            async operationCancellationToken =>
            {
                _logger.LogInformation(
                    "Beginning transaction for {CommandName}",
                    state: new Dictionary<string, object?>
                    {
                        ["CommandName"] = typeName
                    },
                    typeName);

                return await next();
            },
            cancellationToken);

        _logger.LogInformation(
            "Committed transaction for {CommandName}",
            state: new Dictionary<string, object?>
            {
                ["CommandName"] = typeName
            },
            typeName);

        return response;
    }
}
