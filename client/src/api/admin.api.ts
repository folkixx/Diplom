import apiClient from './client'
import type { ApiResult, UserDto, CreateUserRequest } from './types'

const ADMIN = '/admin/users'

export const adminApi = {
  getUsers: () =>
    apiClient.get<ApiResult<UserDto[]>>(ADMIN),

  createUser: (data: CreateUserRequest) =>
    apiClient.post<ApiResult<UserDto>>(ADMIN, data),

  deleteUser: (id: number) =>
    apiClient.delete<ApiResult>(ADMIN + '/' + id),
}
