using Diplom.Entities;

namespace Diplom.Repositories;

public interface ITaskAttachmentRepository
{
    Task<TaskAttachment?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(int taskId, CancellationToken ct = default);
    Task<TaskAttachment> AddAsync(TaskAttachment attachment, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    /// <summary>Удаляет все вложения задачи (записи в БД). Файлы с диска/S3 удаляет вызывающий код.</summary>
    Task<int> DeleteByTaskIdAsync(int taskId, CancellationToken ct = default);
}
