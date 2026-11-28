namespace Shared.Foundation.Common.Results;

/// <summary>
/// Represents the result of an operation.
/// </summary>
public class Result
{
    public bool IsSuccess { get; protected set; }
    public bool IsFailure => !IsSuccess;
    public string? ErrorMessage { get; protected set; }
    public IEnumerable<string>? Errors { get; protected set; }

    protected Result(bool isSuccess, string? errorMessage = null, IEnumerable<string>? errors = null)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
        Errors = errors;
    }

    public static Result Success() => new Result(true);

    public static Result Failure(string errorMessage) => new Result(false, errorMessage);

    public static Result Failure(IEnumerable<string> errors) => new Result(false, null, errors);
}

/// <summary>
/// Represents the result of an operation with a return value.
/// </summary>
/// <typeparam name="T">The type of the return value.</typeparam>
public class Result<T> : Result
{
    public T? Value { get; private set; }

    private Result(bool isSuccess, T? value, string? errorMessage = null, IEnumerable<string>? errors = null)
        : base(isSuccess, errorMessage, errors)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new Result<T>(true, value);

    public static new Result<T> Failure(string errorMessage) => new Result<T>(false, default, errorMessage);

    public static new Result<T> Failure(IEnumerable<string> errors) => new Result<T>(false, default, null, errors);
}
