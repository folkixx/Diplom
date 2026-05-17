using System.Text.Json;
using Diplom.DTO;
using Diplom.Entities;

namespace Diplom.API.Middleware;

/// <summary>
/// Middleware проверки роли по префиксу пути. Для путей, начинающихся с /api/admin/, требуется роль Admin.
/// Ответы в формате ApiResult для согласованности с остальным API.
/// </summary>
public class RoleCheckingMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly PathString AdminPathPrefix = new("/api/admin");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public RoleCheckingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(AdminPathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            var unauth = ApiResult.Fail("UNAUTHORIZED", "Unauthorized");
            await context.Response.WriteAsync(JsonSerializer.Serialize(unauth, JsonOptions));
            return;
        }

        if (!context.User.IsInRole(RoleConstants.Admin))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            var forbidden = ApiResult.Fail("FORBIDDEN", "Admin role required.");
            await context.Response.WriteAsync(JsonSerializer.Serialize(forbidden, JsonOptions));
            return;
        }

        await _next(context);
    }
}

public static class RoleCheckingMiddlewareExtensions
{
    public static IApplicationBuilder UseRoleChecking(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RoleCheckingMiddleware>();
    }
}
