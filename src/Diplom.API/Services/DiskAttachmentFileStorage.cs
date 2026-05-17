using Diplom.Services;

namespace Diplom.API.Services;

/// <summary>Хранение файлов вложений на диске. Путь задаётся в конфиге FileStorage:BasePath (по умолчанию ./uploads).</summary>
public class DiskAttachmentFileStorage : IAttachmentFileStorage
{
    private readonly string _basePath;
    private readonly ILogger<DiskAttachmentFileStorage> _logger;

    public DiskAttachmentFileStorage(IConfiguration configuration, ILogger<DiskAttachmentFileStorage> logger)
    {
        _basePath = configuration["FileStorage:BasePath"]?.Trim() ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");
        _logger = logger;
        if (!Directory.Exists(_basePath))
            Directory.CreateDirectory(_basePath);
    }

    private string GetFullPath(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(_basePath, relativePath));
        if (!full.StartsWith(Path.GetFullPath(_basePath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Path escape not allowed.");
        return full;
    }

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        var full = GetFullPath(relativePath);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        await using var file = File.Create(full);
        await content.CopyToAsync(file, ct);
    }

    public Task DeleteAsync(string relativePath, CancellationToken ct = default)
    {
        try
        {
            var full = GetFullPath(relativePath);
            if (File.Exists(full))
                File.Delete(full);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not delete file {Path}", relativePath);
        }
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default)
    {
        var full = GetFullPath(relativePath);
        if (!File.Exists(full))
            return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read));
    }

    public Task<bool> ExistsAsync(string relativePath, CancellationToken ct = default)
    {
        var full = GetFullPath(relativePath);
        return Task.FromResult(File.Exists(full));
    }
}
