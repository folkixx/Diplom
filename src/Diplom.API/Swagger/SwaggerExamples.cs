using Diplom.DTO;

namespace Diplom.API.Swagger;

/// <summary>Примеры DTO для Swagger UI.</summary>
public static class SwaggerExamples
{
    public static readonly LoginRequest LoginRequest = new("Boss", "Boss");
    public static readonly RefreshRequest RefreshRequest = new("your_refresh_token_here");

    public static readonly CreateProjectDto CreateProject = new("Мой проект", "Описание проекта");
    public static readonly UpdateProjectDto UpdateProject = new("Новое название", "Обновлённое описание", false);
    public static readonly AddProjectMemberDto AddProjectMember = new(2, "Member");

    public static readonly CreateBoardDto CreateBoard = new("Канбан");
    public static readonly CreateBoardColumnDto CreateBoardColumn = new("В работе", 1);
    public static readonly ReorderColumnsDto ReorderColumns = new(new[] { 2, 1, 3 });

    public static readonly CreateTaskDto CreateTask = new("Задача", "Описание", "High", DateTime.UtcNow.AddDays(7), 1);
    public static readonly UpdateTaskDto UpdateTask = new("Название", null, "Medium", null, null, null);
    public static readonly MoveTaskDto MoveTask = new(2, 0);
    public static readonly CreateTaskCommentDto CreateTaskComment = new("Текст комментария");
}
