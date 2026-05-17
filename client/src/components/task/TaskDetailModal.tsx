import { useState, useEffect, useCallback } from 'react'
import { motion, AnimatePresence } from 'framer-motion'
import { useToast } from '../../contexts/ToastContext'
import { Button } from '../ui/Button'
import { Input } from '../ui/Input'
import { Modal } from '../ui/Modal'
import { Skeleton } from '../ui/Skeleton'
import { tasksApi } from '../../api/tasks.api'
import { projectsApi } from '../../api/projects.api'
import { extractData, extractErrorMessage, isSuccessResponse, toComment, toTask } from '../../api/utils'
import type {
  TaskDto,
  TaskCommentDto,
  TaskAttachmentDto,
  BoardColumnDto,
  ProjectMemberDto,
} from '../../api/types'

export interface TaskDetailModalProps {
  projectId: number
  task: TaskDto
  columns: BoardColumnDto[]
  onClose: () => void
  onTaskUpdated?: (task: TaskDto) => void
  lastCommentReceived?: { taskId: number; comment: TaskCommentDto } | null
  onCommentReceived?: () => void
}

export function TaskDetailModal({
  projectId,
  task,
  columns,
  onClose,
  onTaskUpdated,
  lastCommentReceived,
  onCommentReceived,
}: TaskDetailModalProps) {
  const { showError } = useToast()
  const [comments, setComments] = useState<TaskCommentDto[]>([])
  const [attachments, setAttachments] = useState<TaskAttachmentDto[]>([])
  const [members, setMembers] = useState<ProjectMemberDto[]>([])
  const [taskDetail, setTaskDetail] = useState<TaskDto>(task)
  const [loading, setLoading] = useState(true)
  const [commentText, setCommentText] = useState('')
  const [addingComment, setAddingComment] = useState(false)
  const [addingAssignee, setAddingAssignee] = useState<number | null>(null)
  const [uploading, setUploading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const columnTitle = columns.find((c) => c.id === taskDetail.columnId)?.title ?? ''

  const load = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      const [taskRes, commentsRes, attachmentsRes, membersRes] = await Promise.all([
        tasksApi.get(projectId, task.id),
        tasksApi.getComments(projectId, task.id),
        tasksApi.getAttachments(projectId, task.id),
        projectsApi.getMembers(projectId),
      ])
      const taskData = toTask(taskRes.data)
      if (taskData) setTaskDetail(taskData)
      const commentsData = extractData<TaskCommentDto[]>(commentsRes.data)
      if (commentsData && Array.isArray(commentsData)) setComments(commentsData)
      const attachmentsData = extractData<TaskAttachmentDto[]>(attachmentsRes.data)
      if (attachmentsData && Array.isArray(attachmentsData)) setAttachments(attachmentsData)
      const membersData = extractData<ProjectMemberDto[]>(membersRes.data)
      if (membersData && Array.isArray(membersData)) setMembers(membersData)
    } catch {
      const msg = 'Ошибка загрузки'
      setError(msg)
      showError(msg)
    } finally {
      setLoading(false)
    }
  }, [projectId, task.id])

  useEffect(() => { load() }, [load])

  useEffect(() => {
    if (lastCommentReceived?.taskId === task.id && lastCommentReceived.comment) {
      const c = lastCommentReceived.comment
      setComments((prev) => (prev.some((x) => x.id === c.id) ? prev : [...prev, c]))
      onCommentReceived?.()
    }
  }, [lastCommentReceived, task.id, onCommentReceived])

  const handleAddComment = async (e: React.FormEvent) => {
    e.preventDefault()
    const content = commentText.trim()
    if (!content) return
    setAddingComment(true)
    setError(null)
    try {
      const { data } = await tasksApi.addComment(projectId, task.id, { content })
      const comment = toComment(data)
      if (comment) {
        setCommentText('')
        setComments((prev) => (prev.some((c) => c.id === comment.id) ? prev : [...prev, comment]))
      } else if (isSuccessResponse(data)) {
        setCommentText('')
      } else {
        const msg = extractErrorMessage(data) ?? 'Не удалось добавить комментарий'
        setError(msg)
        showError(msg)
      }
    } catch {
      const msg = 'Не удалось добавить комментарий'
      setError(msg)
      showError(msg)
    } finally {
      setAddingComment(false)
    }
  }

  const handleAddAssignee = async (userId: number) => {
    setAddingAssignee(userId)
    try {
      const { data } = await tasksApi.assignAssignee(projectId, task.id, userId)
      if (isSuccessResponse(data)) {
        const member = members.find((m) => m.userId === userId)
        if (member) {
          setTaskDetail((prev) => ({
            ...prev,
            assignees: [...prev.assignees, { userId: member.userId, email: member.email }],
          }))
          onTaskUpdated?.({
            ...taskDetail,
            assignees: [...taskDetail.assignees, { userId: member.userId, email: member.email }],
          })
        }
      }
    } finally {
      setAddingAssignee(null)
    }
  }

  const handleRemoveAssignee = async (userId: number) => {
    try {
      const { data } = await tasksApi.removeAssignee(projectId, task.id, userId)
      if (isSuccessResponse(data)) {
        setTaskDetail((prev) => ({
          ...prev,
          assignees: prev.assignees.filter((a) => a.userId !== userId),
        }))
        onTaskUpdated?.({ ...taskDetail, assignees: taskDetail.assignees.filter((a) => a.userId !== userId) })
      }
    } catch {
      const msg = 'Не удалось снять исполнителя'
      setError(msg)
      showError(msg)
    }
  }

  const handleUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    if (!file) return
    setUploading(true)
    setError(null)
    try {
      const { data } = await tasksApi.uploadAttachment(projectId, task.id, file)
      const att = extractData<TaskAttachmentDto>(data)
      if (att) {
        setAttachments((prev) => [...prev, att])
      }
    } catch {
      const msg = 'Не удалось загрузить файл'
      setError(msg)
      showError(msg)
    } finally {
      setUploading(false)
      e.target.value = ''
    }
  }

  const handleToggleComplete = async () => {
    try {
      const { data } = await tasksApi.update(projectId, task.id, { isCompleted: !taskDetail.isCompleted })
      const updated = toTask(data)
      if (updated) {
        setTaskDetail(updated)
        onTaskUpdated?.(updated)
      }
    } catch {
      setError('Не удалось изменить статус')
      showError('Не удалось изменить статус')
    }
  }

  const handleDeleteAttachment = async (attachmentId: number) => {
    try {
      const { data } = await tasksApi.deleteAttachment(projectId, task.id, attachmentId)
      if (isSuccessResponse(data)) {
        setAttachments((prev) => prev.filter((a) => a.id !== attachmentId))
      }
    } catch {
      const msg = 'Не удалось удалить файл'
      setError(msg)
      showError(msg)
    }
  }

  const handleDownload = (a: TaskAttachmentDto) => {
    tasksApi.downloadAttachment(projectId, task.id, a.id, a.fileName)
  }

  const assigneeIds = taskDetail.assignees.map((a) => a.userId)
  const availableMembers = members.filter((m) => !assigneeIds.includes(m.userId))

  return (
    <Modal open onClose={onClose} title={taskDetail.title} size="lg">
      <div className="max-h-[70vh] space-y-4 overflow-y-auto">
        {error && (
          <motion.p initial={{ opacity: 0 }} animate={{ opacity: 1 }} className="text-sm text-red-500">
            {error}
          </motion.p>
        )}
        {loading ? (
          <div className="space-y-4">
            <Skeleton height={20} width="40%" />
            <Skeleton height={16} width="60%" />
            <Skeleton height={80} />
            <Skeleton height={16} width="50%" />
          </div>
        ) : (
          <>
            {/* Completion toggle */}
            <motion.div
              className={`flex items-center gap-3 rounded-lg p-3 transition-colors ${taskDetail.isCompleted ? 'bg-emerald-50 dark:bg-emerald-900/20' : 'bg-[var(--color-surface-alt)]'}`}
              layout
            >
              <label className="flex cursor-pointer items-center gap-2">
                <motion.div whileTap={{ scale: 0.8 }}>
                  <input
                    type="checkbox"
                    checked={taskDetail.isCompleted}
                    onChange={() => handleToggleComplete()}
                    className="h-5 w-5 rounded border-[var(--color-input-border)] cursor-pointer"
                  />
                </motion.div>
                <span className={`text-sm font-medium ${taskDetail.isCompleted ? 'text-emerald-700 dark:text-emerald-400' : 'text-[var(--color-text-primary)]'}`}>
                  {taskDetail.isCompleted ? 'Выполнена' : 'В работе'}
                </span>
              </label>
            </motion.div>

            {/* Column info */}
            <div>
              <h3 className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Колонка</h3>
              <p className="text-[var(--color-text-primary)]">{columnTitle}</p>
            </div>

            {taskDetail.description != null && taskDetail.description !== '' && (
              <div>
                <h3 className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Описание</h3>
                <p className="whitespace-pre-wrap text-[var(--color-text-primary)]">{taskDetail.description}</p>
              </div>
            )}

            {taskDetail.deadline && (
              <div>
                <h3 className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Дедлайн</h3>
                <p className="text-[var(--color-text-primary)]">{new Date(taskDetail.deadline).toLocaleDateString()}</p>
              </div>
            )}

            {/* Assignees */}
            <div>
              <h3 className="mb-1 text-xs font-medium uppercase text-[var(--color-text-muted)]">Исполнители</h3>
              <ul className="space-y-1">
                <AnimatePresence>
                  {taskDetail.assignees.map((a) => (
                    <motion.li
                      key={a.userId}
                      initial={{ opacity: 0, x: -10 }}
                      animate={{ opacity: 1, x: 0 }}
                      exit={{ opacity: 0, x: 10 }}
                      className="flex items-center justify-between rounded-lg bg-[var(--color-surface-alt)] px-3 py-1.5"
                    >
                      <span className="text-sm text-[var(--color-text-primary)]">{a.email}</span>
                      <Button
                        type="button"
                        variant="ghost"
                        className="!py-0.5 text-xs text-red-500"
                        onClick={() => handleRemoveAssignee(a.userId)}
                      >
                        Снять
                      </Button>
                    </motion.li>
                  ))}
                </AnimatePresence>
              </ul>
              {availableMembers.length > 0 && (
                <div className="mt-2 flex gap-2">
                  <select
                    className="rounded-lg border border-[var(--color-input-border)] bg-[var(--color-input-bg)] px-2 py-1 text-sm text-[var(--color-text-primary)]"
                    onChange={(e) => {
                      const v = e.target.value
                      if (v) handleAddAssignee(parseInt(v, 10))
                      e.target.value = ''
                    }}
                    value=""
                  >
                    <option value="">Добавить исполнителя</option>
                    {availableMembers.map((m) => (
                      <option key={m.userId} value={m.userId}>
                        {m.email}
                      </option>
                    ))}
                  </select>
                  {addingAssignee !== null && <span className="text-xs text-[var(--color-text-muted)]">...</span>}
                </div>
              )}
            </div>

            {/* Comments */}
            <div>
              <h3 className="mb-2 text-xs font-medium uppercase text-[var(--color-text-muted)]">Комментарии</h3>
              <div className="mb-3 max-h-48 space-y-2 overflow-y-auto rounded-lg border border-[var(--color-border)] bg-[var(--color-surface-alt)] p-2">
                {comments.length === 0 && (
                  <p className="py-2 text-center text-sm text-[var(--color-text-muted)]">Нет комментариев</p>
                )}
                <AnimatePresence>
                  {comments.map((c) => (
                    <motion.div
                      key={c.id}
                      initial={{ opacity: 0, y: 8 }}
                      animate={{ opacity: 1, y: 0 }}
                      exit={{ opacity: 0, y: -8 }}
                      className="rounded-lg bg-[var(--color-card-bg)] p-2.5 text-sm shadow-sm"
                    >
                      <div className="flex items-baseline gap-2">
                        <span className="font-medium text-[var(--color-text-primary)]">{c.authorEmail}</span>
                        <span className="text-xs text-[var(--color-text-muted)]">
                          {new Date(c.createdAt).toLocaleString()}
                        </span>
                      </div>
                      <p className="mt-1 whitespace-pre-wrap text-[var(--color-text-secondary)]">{c.content}</p>
                    </motion.div>
                  ))}
                </AnimatePresence>
              </div>
              <form onSubmit={handleAddComment} className="flex gap-2">
                <Input
                  placeholder="Новый комментарий..."
                  value={commentText}
                  onChange={(e) => setCommentText(e.target.value)}
                  className="flex-1"
                />
                <Button type="submit" disabled={addingComment || !commentText.trim()}>
                  {addingComment ? '...' : 'Отправить'}
                </Button>
              </form>
            </div>

            {/* Attachments */}
            <div>
              <h3 className="mb-2 text-xs font-medium uppercase text-[var(--color-text-muted)]">Файлы</h3>
              <ul className="mb-2 space-y-1">
                <AnimatePresence>
                  {attachments.map((a) => (
                    <motion.li
                      key={a.id}
                      initial={{ opacity: 0, x: -10 }}
                      animate={{ opacity: 1, x: 0 }}
                      exit={{ opacity: 0, x: 10 }}
                      className="flex items-center justify-between rounded-lg bg-[var(--color-surface-alt)] px-3 py-1.5 text-sm"
                    >
                      <button
                        type="button"
                        className="text-left text-blue-500 hover:underline"
                        onClick={() => handleDownload(a)}
                      >
                        {a.fileName}
                      </button>
                      <Button
                        type="button"
                        variant="ghost"
                        className="!py-0.5 text-xs text-red-500"
                        onClick={() => handleDeleteAttachment(a.id)}
                      >
                        Удалить
                      </Button>
                    </motion.li>
                  ))}
                </AnimatePresence>
              </ul>
              <label className="inline-block cursor-pointer">
                <span className="rounded-lg bg-[var(--color-surface-alt)] px-3 py-1.5 text-sm text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-hover)] transition-colors">
                  {uploading ? 'Загрузка...' : 'Прикрепить файл'}
                </span>
                <input type="file" className="hidden" disabled={uploading} onChange={handleUpload} />
              </label>
            </div>
          </>
        )}
      </div>
      <div className="mt-4 flex justify-end border-t border-[var(--color-border)] pt-3">
        <Button variant="secondary" type="button" onClick={onClose}>
          Закрыть
        </Button>
      </div>
    </Modal>
  )
}
