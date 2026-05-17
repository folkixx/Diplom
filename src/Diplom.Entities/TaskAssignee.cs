namespace Diplom.Entities;

public class TaskAssignee
{
    public int TaskId { get; set; }
    public ProjectTask Task { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
