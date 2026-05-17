using Diplom.Entities;

namespace Diplom.Repositories;

public interface IBoardRepository
{
    Task<Board?> GetByProjectIdAsync(int projectId, CancellationToken ct = default);
    Task<Board?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Board?> GetByIdWithColumnsAsync(int id, CancellationToken ct = default);
    Task<Board> AddAsync(Board board, CancellationToken ct = default);
    Task<Board?> UpdateAsync(int id, Action<Board> update, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
