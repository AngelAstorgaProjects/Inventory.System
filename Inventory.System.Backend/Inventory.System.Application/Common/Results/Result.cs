namespace Inventory.System.Application.Common.Results;

// For operations that succeed without returning a value (update, change status)
public class Result
{
    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    private Result(Error? error) => Error = error;

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);
}

public class Result<T>
{
    public T? Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    private Result(T value) => Value = value;
    private Result(Error error) => Error = error;

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);
}
