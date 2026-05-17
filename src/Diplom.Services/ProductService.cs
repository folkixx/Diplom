using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct);
        return entity == null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await _repository.GetAllAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken ct = default)
    {
        var entity = new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price
        };
        entity = await _repository.AddAsync(entity, ct);
        return ToDto(entity);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.UpdateAsync(id, e =>
        {
            if (dto.Name != null) e.Name = dto.Name;
            if (dto.Description != null) e.Description = dto.Description;
            if (dto.Price.HasValue) e.Price = dto.Price.Value;
        }, ct);
        return entity == null ? null : ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        return await _repository.DeleteAsync(id, ct);
    }

    private static ProductDto ToDto(Product e) =>
        new(e.Id, e.Name, e.Description, e.Price, e.CreatedAt);
}
