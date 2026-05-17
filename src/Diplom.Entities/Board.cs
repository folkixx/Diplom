namespace Diplom.Entities;

public class Board
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Name { get; set; } = "Канбан";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<BoardColumn> Columns { get; set; } = new List<BoardColumn>();
}
