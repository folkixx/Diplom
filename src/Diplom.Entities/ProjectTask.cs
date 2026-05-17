namespace Diplom.Entities;

public class ProjectTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = "Medium";
    public DateTime? Deadline { get; set; }
    public int ColumnId { get; set; }
    public BoardColumn Column { get; set; } = null!;
    public int OrderIndex { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public int CreatedBy { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsCompleted { get; set; }

    public ICollection<TaskAssignee> Assignees { get; set; } = new List<TaskAssignee>();
    public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();
    public ICollection<TaskActivityLog> ActivityLogs { get; set; } = new List<TaskActivityLog>();
    public ICollection<TaskAttachment> Attachments { get; set; } = new List<TaskAttachment>();
}
