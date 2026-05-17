namespace Diplom.DTO;

public record TaskDto(
    int Id,
    string Title,
    string? Description,
    string Priority,
    DateTime? Deadline,
    int ColumnId,
    int OrderIndex,
    int ProjectId,
    int CreatedBy,
    DateTime CreatedAt,
    bool IsCompleted,
    IReadOnlyList<TaskAssigneeDto> Assignees);

/// <summary>Перемещение задачи в колонку с опциональным порядком (индекс в колонке).</summary>
public record MoveTaskDto(int ColumnId, int? OrderIndex);

public record TaskCommentDto(int Id, int TaskId, int UserId, string AuthorEmail, string Content, DateTime CreatedAt);

public record CreateTaskCommentDto(string Content);

public record TaskActivityLogDto(int Id, int TaskId, int UserId, string UserEmail, DateTime CreatedAt, string ActivityType, string? Description, string? JsonData);

public record NotificationDto(int Id, int TaskId, int ProjectId, string Type, string Message, bool IsRead, DateTime CreatedAt);

public record TaskAssigneeDto(int UserId, string Email);

public record CreateTaskDto(string Title, string? Description, string? Priority, DateTime? Deadline, int ColumnId);

public record UpdateTaskDto(string? Title, string? Description, string? Priority, DateTime? Deadline, int? ColumnId, bool? IsCompleted);

/// <summary>Метаданные вложения задачи (файла).</summary>
public record TaskAttachmentDto(int Id, int TaskId, int ProjectId, string FileName, string ContentType, long SizeBytes, int UploadedBy, string UploadedByEmail, DateTime CreatedAt);
