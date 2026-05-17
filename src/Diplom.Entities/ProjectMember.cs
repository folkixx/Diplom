namespace Diplom.Entities;

public class ProjectMember
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Роль в проекте: Owner, Member.</summary>
    public string Role { get; set; } = ProjectMemberRoleConstants.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
