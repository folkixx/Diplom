namespace Diplom.Services;

/// <summary>Абстракция хранения файлов вложений: диск или S3-совместимое хранилище. Реализация в API (DiskAttachmentFileStorage).</summary>
public interface IAttachmentFileStorage
{
    Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default);
    Task DeleteAsync(string relativePath, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default);
    Task<bool> ExistsAsync(string relativePath, CancellationToken ct = default);
}
