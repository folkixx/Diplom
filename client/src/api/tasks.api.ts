import apiClient from './client'
import type {
  ApiResult,
  TaskDto,
  CreateTaskDto,
  UpdateTaskDto,
  MoveTaskDto,
  TaskCommentDto,
  CreateTaskCommentDto,
  TaskAttachmentDto,
} from './types'

function base(projectId: number) {
  return `/projects/${projectId}/tasks`
}

export const tasksApi = {
  getAll: (projectId: number) =>
    apiClient.get<ApiResult<TaskDto[]>>(base(projectId)),

  get: (projectId: number, taskId: number) =>
    apiClient.get<ApiResult<TaskDto>>(`${base(projectId)}/${taskId}`),

  create: (projectId: number, data: CreateTaskDto) =>
    apiClient.post<ApiResult<TaskDto>>(base(projectId), data),

  update: (projectId: number, taskId: number, data: UpdateTaskDto) =>
    apiClient.put<ApiResult<TaskDto>>(`${base(projectId)}/${taskId}`, data),

  delete: (projectId: number, taskId: number) =>
    apiClient.delete<ApiResult<void>>(`${base(projectId)}/${taskId}`),

  move: (projectId: number, taskId: number, data: MoveTaskDto) =>
    apiClient.put<ApiResult<TaskDto>>(`${base(projectId)}/${taskId}/move`, data),

  getComments: (projectId: number, taskId: number) =>
    apiClient.get<ApiResult<TaskCommentDto[]>>(`${base(projectId)}/${taskId}/comments`),

  addComment: (projectId: number, taskId: number, data: CreateTaskCommentDto) =>
    apiClient.post<ApiResult<TaskCommentDto>>(`${base(projectId)}/${taskId}/comments`, data),

  getAttachments: (projectId: number, taskId: number) =>
    apiClient.get<ApiResult<TaskAttachmentDto[]>>(`${base(projectId)}/${taskId}/attachments`),

  uploadAttachment: (projectId: number, taskId: number, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return apiClient.post<ApiResult<TaskAttachmentDto>>(`${base(projectId)}/${taskId}/attachments`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },

  deleteAttachment: (projectId: number, taskId: number, attachmentId: number) =>
    apiClient.delete<ApiResult<void>>(`${base(projectId)}/${taskId}/attachments/${attachmentId}`),

  downloadAttachment: async (projectId: number, taskId: number, attachmentId: number, fileName: string) => {
    const res = await apiClient.get(`${base(projectId)}/${taskId}/attachments/${attachmentId}`, {
      responseType: 'blob',
    })
    const blob = res.data as Blob
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = fileName
    a.click()
    URL.revokeObjectURL(url)
  },

  assignAssignee: (projectId: number, taskId: number, userId: number) =>
    apiClient.post<ApiResult<void>>(`${base(projectId)}/${taskId}/assignees/${userId}`),

  removeAssignee: (projectId: number, taskId: number, userId: number) =>
    apiClient.delete<ApiResult<void>>(`${base(projectId)}/${taskId}/assignees/${userId}`),
}
