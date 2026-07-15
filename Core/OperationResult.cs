namespace NikanCRM.Core;

public class OperationResult
{
    public bool Succeeded { get; set; }
    public string? Message { get; set; }
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();

    public static OperationResult Success(string? message = null)
        => new() { Succeeded = true, Message = message };

    public static OperationResult Failure(string message)
        => new() { Succeeded = false, Message = message, Errors = new[] { message } };

    public static OperationResult Failure(IEnumerable<string> errors, string? message = null)
    {
        var list = errors.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        return new OperationResult
        {
            Succeeded = false,
            Message = message ?? list.FirstOrDefault() ?? "عملیات با خطا مواجه شد.",
            Errors = list
        };
    }
}

public class OperationResult<T> : OperationResult
{
    public T? Data { get; set; }

    public static OperationResult<T> Success(T data, string? message = null)
        => new() { Succeeded = true, Data = data, Message = message };

    public new static OperationResult<T> Failure(string message)
        => new() { Succeeded = false, Message = message, Errors = new[] { message } };

    public new static OperationResult<T> Failure(IEnumerable<string> errors, string? message = null)
    {
        var list = errors.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        return new OperationResult<T>
        {
            Succeeded = false,
            Message = message ?? list.FirstOrDefault() ?? "عملیات با خطا مواجه شد.",
            Errors = list
        };
    }
}
