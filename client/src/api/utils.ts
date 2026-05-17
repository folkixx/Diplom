/** Извлекает сообщение об ошибке из тела ответа API (camelCase и PascalCase). */
export function extractErrorMessage(data: unknown): string | null {
  if (!data || typeof data !== 'object') return null
  const d = data as Record<string, unknown>
  const err = (d.error ?? d.Error) as Record<string, unknown> | null | undefined
  const msg =
    (err?.message as string) ??
    (err?.Message as string) ??
    (typeof d.message === 'string' ? d.message : null) ??
    (typeof d.error === 'string' ? d.error : null)
  return msg && typeof msg === 'string' ? String(msg).trim() || null : null
}

/** Извлекает data из ApiResult (поддержка camelCase и PascalCase). */
export function extractData<T = unknown>(data: unknown): T | null {
  if (!data || typeof data !== 'object') return null
  const d = data as Record<string, unknown>
  const success = d.success ?? d.Success
  if (!success) return null
  const inner = d.data ?? d.Data
  return (inner != null ? inner : null) as T | null
}

/** Проверяет успешность ответа ApiResult. */
export function isSuccessResponse(data: unknown): boolean {
  if (!data || typeof data !== 'object') return false
  const d = data as Record<string, unknown>
  return (d.success ?? d.Success) === true
}

/** Нормализует BoardColumnDto из ответа API (camelCase/PascalCase). */
export function toBoardColumn(data: unknown): { id: number; boardId: number; title: string; orderIndex: number; createdAt: string } | null {
  const inner = extractData<Record<string, unknown>>(data) ?? (data as Record<string, unknown>)
  if (!inner || typeof inner !== 'object') return null
  const id = inner.id ?? inner.Id
  const title = inner.title ?? inner.Title
  if (id == null || typeof title !== 'string') return null
  return {
    id: Number(id),
    boardId: Number(inner.boardId ?? inner.BoardId ?? 0),
    title: String(title),
    orderIndex: Number(inner.orderIndex ?? inner.OrderIndex ?? 0),
    createdAt: String(inner.createdAt ?? inner.CreatedAt ?? new Date().toISOString()),
  }
}

/** Нормализует массив BoardColumnDto. */
export function toBoardColumns(data: unknown): { id: number; boardId: number; title: string; orderIndex: number; createdAt: string }[] {
  let arr = extractData<unknown[]>(data)
  if (!arr && Array.isArray(data)) arr = data
  if (!arr && data && typeof data === 'object' && !Array.isArray(data)) {
    const d = data as Record<string, unknown>
    const inner = d.data ?? d.Data ?? d.value ?? d.Value
    if (Array.isArray(inner)) arr = inner
  }
  if (!arr || !Array.isArray(arr)) return []
  return arr.map((item) => toBoardColumn(item)).filter((c): c is NonNullable<typeof c> => c != null)
}

/** Нормализует проект из ответа API (обёртка ApiResult или прямой объект). */
export function toProject(data: unknown): { id: number; name: string; description: string | null; isCompleted: boolean; createdAt: string } | null {
  const inner = extractData<Record<string, unknown>>(data) ?? (data as Record<string, unknown>)
  if (!inner || typeof inner !== 'object') return null
  const id = inner.id ?? inner.Id
  const name = inner.name ?? inner.Name
  if (id == null || typeof name !== 'string') return null
  const desc = inner.description ?? inner.Description
  const isCompleted = Boolean(inner.isCompleted ?? inner.IsCompleted ?? false)
  return {
    id: Number(id),
    name: String(name),
    description: typeof desc === 'string' ? desc : null,
    isCompleted,
    createdAt: String(inner.createdAt ?? inner.CreatedAt ?? new Date().toISOString()),
  }
}

/** Нормализует массив проектов (обёртка ApiResult или сырой массив). */
export function toProjects(data: unknown): { id: number; name: string; description: string | null; isCompleted: boolean; createdAt: string }[] {
  let arr = extractData<unknown[]>(data)
  if (!arr && Array.isArray(data)) arr = data
  if (!arr || !Array.isArray(arr)) return []
  return arr.map((item) => toProject(item)).filter((p): p is NonNullable<typeof p> => p != null)
}

/** Нормализует TaskDto из ответа API (camelCase/PascalCase). */
function toTaskRaw(item: unknown): {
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
  assignees: { userId: number; email: string }[]
} | null {
  const inner = (typeof item === 'object' && item != null ? item : {}) as Record<string, unknown>
  const id = inner.id ?? inner.Id
  const title = inner.title ?? inner.Title
  if (id == null || typeof title !== 'string') return null
  const isCompleted = Boolean(inner.isCompleted ?? inner.IsCompleted ?? false)
  const assigneesRaw = (inner.assignees ?? inner.Assignees) as unknown[]
  const assignees = Array.isArray(assigneesRaw)
    ? assigneesRaw
        .map((a) => {
          const r = (typeof a === 'object' && a != null ? a : {}) as Record<string, unknown>
          const uid = r.userId ?? r.UserId
          const em = r.email ?? r.Email
          return uid != null && typeof em === 'string' ? { userId: Number(uid), email: em } : null
        })
        .filter((x): x is { userId: number; email: string } => x != null)
    : []
  return {
    id: Number(id),
    title: String(title),
    description: typeof (inner.description ?? inner.Description) === 'string' ? String(inner.description ?? inner.Description) : null,
    priority: String(inner.priority ?? inner.Priority ?? 'Medium'),
    deadline: typeof (inner.deadline ?? inner.Deadline) === 'string' ? String(inner.deadline ?? inner.Deadline) : null,
    columnId: Number(inner.columnId ?? inner.ColumnId ?? 0),
    orderIndex: Number(inner.orderIndex ?? inner.OrderIndex ?? 0),
    projectId: Number(inner.projectId ?? inner.ProjectId ?? 0),
    createdBy: Number(inner.createdBy ?? inner.CreatedBy ?? 0),
    createdAt: String(inner.createdAt ?? inner.CreatedAt ?? new Date().toISOString()),
    isCompleted,
    assignees,
  }
}

/** Нормализует TaskDto из ответа API. */
export function toTask(data: unknown): ReturnType<typeof toTaskRaw> {
  const inner = extractData<Record<string, unknown>>(data) ?? (data as Record<string, unknown>)
  return toTaskRaw(inner)
}

/** Нормализует массив TaskDto. */
export function toTasks(data: unknown): NonNullable<ReturnType<typeof toTaskRaw>>[] {
  let arr = extractData<unknown[]>(data)
  if (!arr && Array.isArray(data)) arr = data
  if (!arr && data && typeof data === 'object' && !Array.isArray(data)) {
    const d = data as Record<string, unknown>
    const inner = d.data ?? d.Data ?? d.value ?? d.Value
    if (Array.isArray(inner)) arr = inner
  }
  if (!arr || !Array.isArray(arr)) return []
  return arr.map((item) => toTaskRaw(item)).filter((t): t is NonNullable<ReturnType<typeof toTaskRaw>> => t != null)
}

/** Нормализует TaskCommentDto из ответа API. */
export function toComment(data: unknown): { id: number; taskId: number; userId: number; authorEmail: string; content: string; createdAt: string } | null {
  const inner = extractData<Record<string, unknown>>(data) ?? (data as Record<string, unknown>)
  if (!inner || typeof inner !== 'object') return null
  const id = inner.id ?? inner.Id
  const content = inner.content ?? inner.Content
  if (id == null || typeof content !== 'string') return null
  return {
    id: Number(id),
    taskId: Number(inner.taskId ?? inner.TaskId ?? 0),
    userId: Number(inner.userId ?? inner.UserId ?? 0),
    authorEmail: String(inner.authorEmail ?? inner.AuthorEmail ?? ''),
    content: String(content),
    createdAt: String(inner.createdAt ?? inner.CreatedAt ?? new Date().toISOString()),
  }
}
