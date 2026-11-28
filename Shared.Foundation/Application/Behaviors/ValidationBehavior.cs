namespace Shared.Foundation.Application.Behaviors;

/// <summary>
/// Pipeline behavior that validates requests using FluentValidation validators.
/// Throws ValidationException with all validation errors if validation fails.
/// </summary>
/// <typeparam name="TRequest">The type of the request.</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
/// <remarks>
/// This behavior automatically runs all registered validators for a request type.
/// If any validation fails, it throws a ValidationException with detailed error information.
/// Requires FluentValidation package and registered validators in DI container.
/// </remarks>
/// <example>
/// <code>
/// // Define a validator:
/// public class CreateUserCommandValidator : AbstractValidator&lt;CreateUserCommand&gt;
/// {
///     public CreateUserCommandValidator()
///     {
///         RuleFor(x => x.Email).NotEmpty().EmailAddress();
///         RuleFor(x => x.Password).MinimumLength(8);
///     }
/// }
/// 
/// // Register in Startup:
/// services.AddValidatorsFromAssemblyContaining&lt;CreateUserCommandValidator&gt;();
/// 
/// // Automatically validated before handler executes
/// </code>
/// </example>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;
    private readonly IApplicationLogger<ValidationBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="validators">The collection of validators for this request type.</param>
    /// <param name="logger">The logger instance.</param>
    public ValidationBehavior(
        IEnumerable<IValidator<TRequest>> validators,
        IApplicationLogger<ValidationBehavior<TRequest, TResponse>> logger)
    {
        _validators = validators;
        _logger = logger;
    }

    /// <summary>
    /// Handles the request by validating it before proceeding to the handler.
    /// </summary>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(r => r.Errors.Any())
            .SelectMany(r => r.Errors)
            .ToList();

        if (failures.Any())
        {
            var requestName = typeof(TRequest).Name;
            var errorCount = failures.Count;

            _logger.LogWarning(
                "Validation failed for {RequestName} with {ErrorCount} error(s): {Errors}",
                state: new Dictionary<string, object?>
                {
                    ["RequestName"] = requestName,
                    ["ErrorCount"] = errorCount
                },
                requestName,
                errorCount,
                string.Join("; ", failures.Select(f => f.ErrorMessage)));

            var errors = failures
                .GroupBy(f => f.PropertyName ?? string.Empty)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(f => f.ErrorMessage).ToArray());

            throw new ValidationException(errors);
        }

        return await next();
    }
}
