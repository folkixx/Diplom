namespace Diplom.DTO;

public record BoardDto(int Id, int ProjectId, string Name, DateTime CreatedAt);

public record CreateBoardDto(string Name);

public record UpdateBoardDto(string? Name);

public record BoardColumnDto(int Id, int BoardId, string Title, int OrderIndex, DateTime CreatedAt);

public record CreateBoardColumnDto(string Title, int? OrderIndex);

public record UpdateBoardColumnDto(string? Title, int? OrderIndex);

/// <summary>Новый порядок колонок: список id колонок в нужном порядке (индекс в массиве = OrderIndex).</summary>
public record ReorderColumnsDto(IReadOnlyList<int> ColumnIds);
