using Diplom.DTO;

namespace Diplom.Services;

public interface ITaskAttachmentService
{
    Task<ProjectResult<IReadOnlyList<TaskAttachmentDto>>> GetByTaskIdAsync(int projectId, int taskId, CancellationToken ct = default);
    Task<ProjectResult<TaskAttachmentDto>> UploadAsync(int projectId, int taskId, string fileName, string contentType, long sizeBytes, Stream content, CancellationToken ct = default);
    /// <summary>Скачивание: возвращает поток и метаданные; null если нет доступа или файл не найден.</summary>
    Task<(Stream? stream, TaskAttachmentDto? dto)?> GetDownloadAsync(int projectId, int taskId, int attachmentId, CancellationToken ct = default);
    Task<ProjectOperationResult> DeleteAsync(int projectId, int taskId, int attachmentId, CancellationToken ct = default);
    /// <summary>Удаляет все вложения задачи (файлы + записи). Вызывается при удалении задачи.</summary>
    Task<ProjectOperationResult> DeleteAllForTaskAsync(int projectId, int taskId, CancellationToken ct = default);
}
