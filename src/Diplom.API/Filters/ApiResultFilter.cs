using System.Reflection;
using System.Text.Json;
using Diplom.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Diplom.API.Filters;

/// <summary>Оборачивает успешные ответы (2xx) в единый формат ApiResult. Ошибки (4xx/5xx) от действий тоже оборачиваются в ApiResult.</summary>
public class ApiResultFilter : IAlwaysRunResultFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Обязательно до записи тела ответа. В <see cref="OnResultExecuted"/> сериализация уже выполнена — смена Value там не влияет на JSON.</summary>
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult objectResult)
            return;

        var status = objectResult.StatusCode ?? 200;

        if (status is >= 200 and < 300)
        {
            var data = objectResult.Value;
            var wrapped = WrapSuccess(data);
            objectResult.Value = wrapped;
            objectResult.DeclaredType = wrapped?.GetType();
            return;
        }

        if (status >= 400)
        {
            var code = GetErrorCode(status);
            var message = dataToMessage(objectResult.Value);
            objectResult.Value = ApiResult.Fail(code, message);
            objectResult.DeclaredType = typeof(ApiResult);
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }

    private static object? WrapSuccess(object? data)
    {
        if (data == null)
            return ApiResult.Ok();
        var type = typeof(ApiResult<>).MakeGenericType(data.GetType());
        var method = type.GetMethod("Ok", BindingFlags.Public | BindingFlags.Static);
        return method?.Invoke(null, new[] { data });
    }

    private static string GetErrorCode(int status) => status switch
    {
        400 => "BAD_REQUEST",
        401 => "UNAUTHORIZED",
        403 => "FORBIDDEN",
        404 => "NOT_FOUND",
        409 => "CONFLICT",
        422 => "VALIDATION_ERROR",
        _ => "ERROR"
    };

    private static string dataToMessage(object? value)
    {
        if (value == null) return "Ошибка.";
        if (value is string s) return s;
        if (value is ProblemDetails pd) return pd.Title ?? pd.Detail ?? "Ошибка.";
        return value.ToString() ?? "Ошибка.";
    }
}
