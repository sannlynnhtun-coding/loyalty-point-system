namespace LoyaltySystem.Api.Features.Shared;

public sealed record WorkflowError(string Code, string Message);

public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, WorkflowError? error)
    {
        _value = value;
        Error = error;
    }

    public WorkflowError? Error { get; }
    public T Value => Error is null ? _value! : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(string code, string message) => new(default, new WorkflowError(code, message));

    public static Result<T> Failure(WorkflowError error) => new(default, error);
}
