using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class BoardRepository : IBoardRepository
{
    private readonly AppDbContext _db;

    public BoardRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Board?> GetByProjectIdAsync(int projectId, CancellationToken ct = default)
    {
        return await _db.Boards
            .Include(b => b.Columns.OrderBy(c => c.OrderIndex))
            .FirstOrDefaultAsync(b => b.ProjectId == projectId, ct);
    }

    public async Task<Board?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Boards.FindAsync([id], ct);
    }

    public async Task<Board?> GetByIdWithColumnsAsync(int id, CancellationToken ct = default)
    {
        return await _db.Boards
            .Include(b => b.Columns.OrderBy(c => c.OrderIndex))
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<Board> AddAsync(Board board, CancellationToken ct = default)
    {
        _db.Boards.Add(board);
        await _db.SaveChangesAsync(ct);
        return board;
    }

    public async Task<Board?> UpdateAsync(int id, Action<Board> update, CancellationToken ct = default)
    {
        var entity = await _db.Boards.FindAsync([id], ct);
        if (entity == null) return null;
        update(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Boards.FindAsync([id], ct);
        if (entity == null) return false;
        _db.Boards.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
