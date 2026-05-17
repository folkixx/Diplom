using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class TaskAttachmentService : ITaskAttachmentService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IProjectTaskRepository _taskRepository;
    private readonly ITaskAttachmentRepository _attachmentRepository;
    private readonly IAttachmentFileStorage _fileStorage;

    private const string AttachmentsPrefix = "attachments";

    public TaskAttachmentService(
        IProjectRepository projectRepository,
        ICurrentUserService currentUser,
        IProjectTaskRepository taskRepository,
        ITaskAttachmentRepository attachmentRepository,
        IAttachmentFileStorage fileStorage)
    {
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _taskRepository = taskRepository;
        _attachmentRepository = attachmentRepository;
        _fileStorage = fileStorage;
    }

    private async Task<ProjectAccessStatus> CheckProjectAccessAsync(int projectId, CancellationToken ct)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return ProjectAccessStatus.Forbidden;
        return await _projectRepository.IsMemberAsync(projectId, userId.Value, ct)
            ? ProjectAccessStatus.Ok
            : ProjectAccessStatus.Forbidden;
    }

    private static TaskAttachmentDto ToDto(TaskAttachment a)
    {
        return new TaskAttachmentDto(
            a.Id,
            a.TaskId,
            a.ProjectId,
            a.FileName,
            a.ContentType,
            a.SizeBytes,
            a.UploadedBy,
            a.UploadedByUser?.Email ?? "",
            a.CreatedAt);
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(name)) name = "file";
        var invalid = Path.GetInvalidFileNameChars();
        foreach (var c in invalid)
            name = name.Replace(c, '_');
        if (name.Length > 200) name = name.Substring(0, 200);
        return name;
    }

    public async Task<ProjectResult<IReadOnlyList<TaskAttachmentDto>>> GetByTaskIdAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<TaskAttachmentDto>>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<IReadOnlyList<TaskAttachmentDto>>(null, ProjectAccessStatus.NotFound);
        var list = await _attachmentRepository.GetByTaskIdAsync(taskId, ct);
        return new ProjectResult<IReadOnlyList<TaskAttachmentDto>>(list.Select(ToDto).ToList(), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<TaskAttachmentDto>> UploadAsync(int projectId, int taskId, string fileName, string contentType, long sizeBytes, Stream content, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskAttachmentDto>(null, access);
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<TaskAttachmentDto>(null, ProjectAccessStatus.Forbidden);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<TaskAttachmentDto>(null, ProjectAccessStatus.NotFound);

        var sanitized = SanitizeFileName(fileName);
        var storedFileName = $"{Guid.NewGuid():N}_{sanitized}";
        var relativePath = $"{AttachmentsPrefix}/{projectId}/{taskId}/{storedFileName}";

        await _fileStorage.SaveAsync(relativePath, content, ct);

        var attachment = new TaskAttachment
        {
            TaskId = taskId,
            ProjectId = projectId,
            FileName = fileName,
            StoredFileName = relativePath,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            SizeBytes = sizeBytes,
            UploadedBy = userId.Value,
            CreatedAt = DateTime.UtcNow
        };
        attachment = await _attachmentRepository.AddAsync(attachment, ct);
        // Reload with user for email
        var withUser = await _attachmentRepository.GetByIdAsync(attachment.Id, ct);
        return new ProjectResult<TaskAttachmentDto>(ToDto(withUser ?? attachment), ProjectAccessStatus.Ok);
    }

    public async Task<(Stream? stream, TaskAttachmentDto? dto)?> GetDownloadAsync(int projectId, int taskId, int attachmentId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok) return null;
        var attachment = await _attachmentRepository.GetByIdAsync(attachmentId, ct);
        if (attachment == null || attachment.TaskId != taskId || attachment.ProjectId != projectId)
            return null;
        var stream = await _fileStorage.OpenReadAsync(attachment.StoredFileName, ct);
        if (stream == null) return null;
        return (stream, ToDto(attachment));
    }

    public async Task<ProjectOperationResult> DeleteAsync(int projectId, int taskId, int attachmentId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var attachment = await _attachmentRepository.GetByIdAsync(attachmentId, ct);
        if (attachment == null || attachment.TaskId != taskId || attachment.ProjectId != projectId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        await _fileStorage.DeleteAsync(attachment.StoredFileName, ct);
        await _attachmentRepository.DeleteAsync(attachmentId, ct);
        return new ProjectOperationResult(ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> DeleteAllForTaskAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        var list = await _attachmentRepository.GetByTaskIdAsync(taskId, ct);
        foreach (var a in list)
            await _fileStorage.DeleteAsync(a.StoredFileName, ct);
        await _attachmentRepository.DeleteByTaskIdAsync(taskId, ct);
        return new ProjectOperationResult(ProjectAccessStatus.Ok);
    }
}
