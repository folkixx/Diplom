export interface ApiResult<T = unknown> {
  success: boolean
  data?: T
  error?: { code: string; message: string; details?: unknown }
}

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  accessTokenExpiresAt: string
}

export interface LoginRequest {
  username: string
  password: string
}

export interface ProjectDto {
  id: number
  name: string
  description: string | null
  isCompleted: boolean
  createdAt: string
}

export interface CreateProjectDto {
  name: string
  description?: string | null
}

export interface UpdateProjectDto {
  name?: string | null
  description?: string | null
  isCompleted?: boolean
}

export interface ProjectMemberDto {
  userId: number
  email: string
  role: string
  joinedAt: string
}

export interface AddProjectMemberDto {
  userId: number
  role: string
}

// Board
export interface BoardDto {
  id: number
  projectId: number
  name: string
  createdAt: string
}

export interface BoardColumnDto {
  id: number
  boardId: number
  title: string
  orderIndex: number
  createdAt: string
}

export interface CreateBoardDto {
  name: string
}

export interface CreateBoardColumnDto {
  title: string
  orderIndex?: number
}

export interface UpdateBoardColumnDto {
  title?: string | null
  orderIndex?: number | null
}

export interface ReorderColumnsDto {
  columnIds: number[]
}

// Task
export interface TaskAssigneeDto {
  userId: number
  email: string
}

export interface TaskDto {
  id: number
  title: string
  description: string | null
  priority: string
  deadline: string | null
  columnId: number
  orderIndex: number
  projectId: number
  createdBy: number
  createdAt: string
  isCompleted: boolean
  assignees: TaskAssigneeDto[]
}

export interface CreateTaskDto {
  title: string
  description?: string | null
  priority?: string | null
  deadline?: string | null
  columnId: number
}

export interface UpdateTaskDto {
  title?: string | null
  description?: string | null
  priority?: string | null
  deadline?: string | null
  columnId?: number | null
  isCompleted?: boolean | null
}

export interface MoveTaskDto {
  columnId: number
  orderIndex?: number | null
}

export interface TaskCommentDto {
  id: number
  taskId: number
  userId: number
  authorEmail: string
  content: string
  createdAt: string
}

export interface CreateTaskCommentDto {
  content: string
}

export interface TaskAttachmentDto {
  id: number
  taskId: number
  projectId: number
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedBy: number
  uploadedByEmail: string
  createdAt: string
}

export interface NotificationDto {
  id: number
  taskId: number
  projectId: number
  type: string
  message: string
  isRead: boolean
  createdAt: string
}

export interface ProjectChatMessageDto {
  id: number
  projectId: number
  userId: number
  userEmail: string
  content: string
  createdAt: string
}

export interface CreateProjectChatMessageDto {
  content: string
}

// Admin
export interface UserDto {
  id: number
  username: string
  email: string
  role: string
  createdAt: string
}

export interface CreateUserRequest {
  username: string
  password: string
  role: string
}
