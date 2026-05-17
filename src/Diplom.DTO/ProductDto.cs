namespace Diplom.DTO;

public record ProductDto(int Id, string Name, string? Description, decimal Price, DateTime CreatedAt);

public record CreateProductDto(string Name, string? Description, decimal Price);

public record UpdateProductDto(string? Name, string? Description, decimal? Price);
