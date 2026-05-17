using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class BoardColumnRepository : IBoardColumnRepository
{
    private readonly AppDbContext _db;

    public BoardColumnRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<BoardColumn?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.BoardColumns.FindAsync([id], ct);
    }

    public async Task<IReadOnlyList<BoardColumn>> GetByBoardIdOrderedAsync(int boardId, CancellationToken ct = default)
    {
        return await _db.BoardColumns
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.OrderIndex)
            .ToListAsync(ct);
    }

    public async Task<BoardColumn> AddAsync(BoardColumn column, CancellationToken ct = default)
    {
        _db.BoardColumns.Add(column);
        await _db.SaveChangesAsync(ct);
        return column;
    }

    public async Task<BoardColumn?> UpdateAsync(int id, Action<BoardColumn> update, CancellationToken ct = default)
    {
        var entity = await _db.BoardColumns.FindAsync([id], ct);
        if (entity == null) return null;
        update(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.BoardColumns.FindAsync([id], ct);
        if (entity == null) return false;
        _db.BoardColumns.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> GetNextOrderIndexAsync(int boardId, CancellationToken ct = default)
    {
        var max = await _db.BoardColumns
            .Where(c => c.BoardId == boardId)
            .MaxAsync(c => (int?)c.OrderIndex, ct);
        return (max ?? -1) + 1;
    }

    public async Task<bool> ReorderAsync(int boardId, IReadOnlyList<int> columnIdsInOrder, CancellationToken ct = default)
    {
        var columns = await _db.BoardColumns
            .Where(c => c.BoardId == boardId)
            .ToListAsync(ct);
        if (columns.Count != columnIdsInOrder.Count || columnIdsInOrder.Distinct().Count() != columnIdsInOrder.Count)
            return false;
        var idSet = columnIdsInOrder.ToHashSet();
        if (columns.Any(c => !idSet.Contains(c.Id)))
            return false;
        for (var i = 0; i < columnIdsInOrder.Count; i++)
        {
            var col = columns.First(c => c.Id == columnIdsInOrder[i]);
            col.OrderIndex = i;
        }
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
