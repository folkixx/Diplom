namespace Diplom.DTO;

public record ProjectChatMessageDto(int Id, int ProjectId, int UserId, string UserEmail, string Content, DateTime CreatedAt);

public record CreateProjectChatMessageDto(string Content);
