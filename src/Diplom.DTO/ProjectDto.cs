namespace Diplom.DTO;

/// <summary>Результат операции с проектом: доступ разрешён, проект не найден, или доступ запрещён (не участник).</summary>
public enum ProjectAccessStatus { Ok, NotFound, Forbidden }

public record ProjectResult<T>(T? Value, ProjectAccessStatus Status);

/// <summary>Результат операции без возвращаемого значения (Delete, AddMember, RemoveMember).</summary>
public record ProjectOperationResult(ProjectAccessStatus Status);

public record ProjectDto(int Id, string Name, string? Description, bool IsCompleted, DateTime CreatedAt);

public record CreateProjectDto(string Name, string? Description);

public record UpdateProjectDto(string? Name, string? Description, bool? IsCompleted);

public record ProjectMemberDto(int UserId, string Email, string Role, DateTime JoinedAt);

public record AddProjectMemberDto(int UserId, string Role);
