namespace ShopIS.Common;

public sealed class ServiceResult<T>
{
    private ServiceResult(T? value, string? errorMessage, ServiceErrorType? errorType)
    {
        Value = value;
        ErrorMessage = errorMessage;
        ErrorType = errorType;
    }

    public bool IsSuccess => ErrorType is null;

    public T? Value { get; }

    public string? ErrorMessage { get; }

    public ServiceErrorType? ErrorType { get; }

    public static ServiceResult<T> Success(T value) => new(value, null, null);

    public static ServiceResult<T> Failure(ServiceErrorType errorType, string errorMessage) =>
        new(default, errorMessage, errorType);
}
