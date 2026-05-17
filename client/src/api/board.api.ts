import apiClient from './client'
import type {
  ApiResult,
  BoardDto,
  BoardColumnDto,
  CreateBoardDto,
  CreateBoardColumnDto,
  UpdateBoardColumnDto,
  ReorderColumnsDto,
} from './types'

function base(projectId: number) {
  return `/projects/${projectId}/board`
}

export const boardApi = {
  get: (projectId: number) =>
    apiClient.get<ApiResult<BoardDto>>(base(projectId)),

  create: (projectId: number, data: CreateBoardDto) =>
    apiClient.post<ApiResult<BoardDto>>(base(projectId), data),

  getColumns: (projectId: number) =>
    apiClient.get<ApiResult<BoardColumnDto[]>>(`${base(projectId)}/columns`),

  createColumn: (projectId: number, data: CreateBoardColumnDto) =>
    apiClient.post<ApiResult<BoardColumnDto>>(`${base(projectId)}/columns`, data),

  updateColumn: (projectId: number, columnId: number, data: UpdateBoardColumnDto) =>
    apiClient.put<ApiResult<BoardColumnDto>>(`${base(projectId)}/columns/${columnId}`, data),

  deleteColumn: (projectId: number, columnId: number) =>
    apiClient.delete<ApiResult<void>>(`${base(projectId)}/columns/${columnId}`),

  reorderColumns: (projectId: number, data: ReorderColumnsDto) =>
    apiClient.put<ApiResult<BoardColumnDto[]>>(`${base(projectId)}/columns/reorder`, data),
}
