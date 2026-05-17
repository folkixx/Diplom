import apiClient from './client'
import type { ApiResult, AuthResponse, LoginRequest } from './types'

const AUTH = '/auth'

export const authApi = {
  login: (data: LoginRequest) =>
    apiClient.post<ApiResult<AuthResponse>>(`${AUTH}/login`, data),

  refresh: (refreshToken: string) =>
    apiClient.post<ApiResult<AuthResponse>>(`${AUTH}/refresh`, { refreshToken }),
}
