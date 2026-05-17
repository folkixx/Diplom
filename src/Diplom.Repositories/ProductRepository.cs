using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Products.FindAsync([id], ct);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Products.OrderBy(p => p.Id).ToListAsync(ct);
    }

    public async Task<Product> AddAsync(Product entity, CancellationToken ct = default)
    {
        _db.Products.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<Product?> UpdateAsync(int id, Action<Product> update, CancellationToken ct = default)
    {
        var entity = await _db.Products.FindAsync([id], ct);
        if (entity == null) return null;
        update(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Products.FindAsync([id], ct);
        if (entity == null) return false;
        _db.Products.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
