namespace Diplom.DTO;

/// <summary>Единый формат ответа API: успех с данными или ошибка.</summary>
public class ApiResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public ApiError? Error { get; init; }

    public static ApiResult<T> Ok(T data) => new()
    {
        Success = true,
        Data = data
    };

    public static ApiResult<T> Fail(string code, string message, object? details = null) => new()
    {
        Success = false,
        Error = new ApiError(code, message, details)
    };
}

/// <summary>Ошибка в едином формате.</summary>
public record ApiError(string Code, string Message, object? Details = null);

/// <summary>Ответ без данных (204 и т.д.) — тело пустое или минимальное.</summary>
public class ApiResult
{
    public bool Success { get; init; }
    public ApiError? Error { get; init; }

    public static ApiResult Ok() => new() { Success = true };
    public static ApiResult Fail(string code, string message, object? details = null) => new()
    {
        Success = false,
        Error = new ApiError(code, message, details)
    };
}
