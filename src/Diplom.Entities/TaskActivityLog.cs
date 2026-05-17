namespace Diplom.Entities;

public class TaskActivityLog
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public ProjectTask Task { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>ColumnChanged, AssigneeAdded, AssigneeRemoved</summary>
    public string ActivityType { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>Optional JSON: OldColumnId, NewColumnId, AffectedUserId, etc.</summary>
    public string? JsonData { get; set; }
}
