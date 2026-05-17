namespace Diplom.Entities;

/// <summary>Сообщение в чате проекта. Доступ только у участников проекта.</summary>
public class ProjectChatMessage
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
