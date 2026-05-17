using Diplom.Entities;

namespace Diplom.Repositories;

public interface IBoardColumnRepository
{
    Task<BoardColumn?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<BoardColumn>> GetByBoardIdOrderedAsync(int boardId, CancellationToken ct = default);
    Task<BoardColumn> AddAsync(BoardColumn column, CancellationToken ct = default);
    Task<BoardColumn?> UpdateAsync(int id, Action<BoardColumn> update, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<int> GetNextOrderIndexAsync(int boardId, CancellationToken ct = default);
    /// <summary>Устанавливает порядок колонок по переданному списку id (индекс в списке = OrderIndex).</summary>
    Task<bool> ReorderAsync(int boardId, IReadOnlyList<int> columnIdsInOrder, CancellationToken ct = default);
}
