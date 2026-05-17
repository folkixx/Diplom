namespace Diplom.Services;

/// <summary>
/// Текущий пользователь из JWT. Реализация в API (через HttpContext).
/// </summary>
public interface ICurrentUserService
{
    int? GetCurrentUserId();
    string? GetCurrentUserRole();
}
