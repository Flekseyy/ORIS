namespace MyHttpServer.Services;

public enum ServiceResultStatus
{
    Success,
    ValidationError,
    NotFound
}

/// <summary>
/// Результат прикладной операции. Не содержит HTTP-кодов и поэтому
/// не связывает сервисный слой с MVC-фреймворком.
/// </summary>
public sealed record ServiceResult<T>(
    ServiceResultStatus Status,
    T? Value = default,
    string? Error = null)
{
    public bool IsSuccess => Status == ServiceResultStatus.Success;
    public bool IsNotFound => Status == ServiceResultStatus.NotFound;

    public static ServiceResult<T> Success(T value)
        => new(ServiceResultStatus.Success, value);

    public static ServiceResult<T> ValidationFailure(string error)
        => new(ServiceResultStatus.ValidationError, default, error);

    public static ServiceResult<T> NotFound()
        => new(ServiceResultStatus.NotFound);
}
