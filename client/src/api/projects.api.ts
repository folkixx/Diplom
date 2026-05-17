import apiClient from './client'
import type {
  ApiResult,
  CreateProjectDto,
  ProjectDto,
  UpdateProjectDto,
  ProjectMemberDto,
  AddProjectMemberDto,
} from './types'

const PROJECTS = '/projects'

export const projectsApi = {
  getMy: () => apiClient.get<ApiResult<ProjectDto[]>>(PROJECTS),

  getById: (id: number) => apiClient.get<ApiResult<ProjectDto>>(`${PROJECTS}/${id}`),

  create: (data: CreateProjectDto) =>
    apiClient.post<ApiResult<ProjectDto>>(PROJECTS, data),

  update: (id: number, data: UpdateProjectDto) =>
    apiClient.put<ApiResult<ProjectDto>>(`${PROJECTS}/${id}`, data),

  delete: (id: number) => apiClient.delete<ApiResult<void>>(`${PROJECTS}/${id}`),

  getMembers: (id: number) =>
    apiClient.get<ApiResult<ProjectMemberDto[]>>(`${PROJECTS}/${id}/members`),

  addMember: (id: number, data: AddProjectMemberDto) =>
    apiClient.post<ApiResult<void>>(`${PROJECTS}/${id}/members`, data),

  removeMember: (id: number, userId: number) =>
    apiClient.delete<ApiResult<void>>(`${PROJECTS}/${id}/members/${userId}`),
}
