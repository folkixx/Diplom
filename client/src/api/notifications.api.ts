import apiClient from './client'
import type { ApiResult, NotificationDto } from './types'

export const notificationsApi = {
  getMy: () => apiClient.get<ApiResult<NotificationDto[]>>('/notifications'),

  markAsRead: (id: number) =>
    apiClient.patch<ApiResult<void>>(`/notifications/${id}/read`),
}
