using Diplom.Entities;

namespace Diplom.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default);
    Task<Product> AddAsync(Product entity, CancellationToken ct = default);
    Task<Product?> UpdateAsync(int id, Action<Product> update, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
