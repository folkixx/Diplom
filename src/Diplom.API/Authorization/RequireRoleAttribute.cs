using Microsoft.AspNetCore.Authorization;

namespace Diplom.API.Authorization;

/// <summary>
/// Атрибут проверки роли пользователя. Доступ разрешён только пользователям с указанной ролью.
/// </summary>
public sealed class RequireRoleAttribute : AuthorizeAttribute
{
    public RequireRoleAttribute(string role)
        : base()
    {
        Roles = role;
    }

    /// <summary>
    /// Несколько ролей через запятую — достаточно одной (например, "Admin,Member").
    /// </summary>
    public RequireRoleAttribute(params string[] roles)
        : base()
    {
        Roles = string.Join(",", roles);
    }
}
