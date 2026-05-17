namespace Diplom.Entities;

/// <summary>Метаданные файла, прикреплённого к задаче. Файл хранится на диске или в S3-совместимом хранилище.</summary>
public class TaskAttachment
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public ProjectTask Task { get; set; } = null!;
    /// <summary>Дублируем для быстрой проверки доступа по проекту без загрузки задачи.</summary>
    public int ProjectId { get; set; }
    /// <summary>Оригинальное имя файла от пользователя.</summary>
    public string FileName { get; set; } = string.Empty;
    /// <summary>Имя файла в хранилище (диск: относительный путь, S3: key).</summary>
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public int UploadedBy { get; set; }
    public User UploadedByUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
