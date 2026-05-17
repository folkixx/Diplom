import apiClient from './client'
import type { ApiResult, ProjectChatMessageDto, CreateProjectChatMessageDto } from './types'

function base(projectId: number) {
  return `/projects/${projectId}/chat`
}

export const chatApi = {
  getMessages: (projectId: number, limit = 100) =>
    apiClient.get<ApiResult<ProjectChatMessageDto[]>>(`${base(projectId)}/messages`, { params: { limit } }),

  sendMessage: (projectId: number, data: CreateProjectChatMessageDto) =>
    apiClient.post<ApiResult<ProjectChatMessageDto>>(`${base(projectId)}/messages`, data),
}
