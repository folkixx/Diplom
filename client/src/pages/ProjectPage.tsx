import { useState, useEffect, useCallback, useRef } from 'react'
import { useParams } from 'react-router-dom'
import { motion, AnimatePresence } from 'framer-motion'
import {
  DndContext,
  type DragEndEvent,
  type DragStartEvent,
  DragOverlay,
  PointerSensor,
  useSensor,
  useSensors,
} from '@dnd-kit/core'
import { SortableContext, arrayMove, horizontalListSortingStrategy, useSortable } from '@dnd-kit/sortable'
import { CSS } from '@dnd-kit/utilities'
import { useDroppable } from '@dnd-kit/core'
import { useDraggable } from '@dnd-kit/core'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { Modal } from '../components/ui/Modal'
import { SkeletonColumn } from '../components/ui/Skeleton'
import { projectsApi } from '../api/projects.api'
import { boardApi } from '../api/board.api'
import { tasksApi } from '../api/tasks.api'
import { extractErrorMessage, isSuccessResponse, toBoardColumn, toBoardColumns, toProject, toTask, toTasks } from '../api/utils'
import type { BoardColumnDto as BoardColumnDtoRaw } from '../api/types'
import { TaskDetailModal } from '../components/task/TaskDetailModal'
import { useProjectHub } from '../contexts/SignalRContext'
import { useAuth } from '../contexts/AuthContext'
import { useToast } from '../contexts/ToastContext'
import { ProjectChatPanel } from '../components/chat/ProjectChatPanel'
import type {
  ProjectDto,
  BoardColumnDto,
  TaskDto,
  TaskCommentDto,
  ProjectChatMessageDto,
} from '../api/types'

const COL_PREFIX = 'col-'
const COL_SORT_PREFIX = 'c-'
const TASK_PREFIX = 'task-'

function DroppableColumn({
  id,
  children,
  className,
}: { id: string; children: React.ReactNode; className?: string }) {
  const { setNodeRef, isOver } = useDroppable({ id })
  return (
    <div
      ref={setNodeRef}
      className={`${className ?? ''} transition-all duration-200 ${isOver ? 'ring-2 ring-blue-400 ring-inset rounded-xl bg-blue-50/30 dark:bg-blue-900/10' : ''}`}
    >
      {children}
    </div>
  )
}

function DraggableTaskCard({
  task,
  dragHandle,
  dragEnabled = true,
  children,
}: { task: TaskDto; dragHandle: React.ReactNode; dragEnabled?: boolean; children: React.ReactNode }) {
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({ id: TASK_PREFIX + task.id, disabled: !dragEnabled })
  return (
    <motion.div
      ref={setNodeRef}
      layout
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: isDragging ? 0.4 : 1, y: 0, scale: isDragging ? 0.98 : 1 }}
      exit={{ opacity: 0, scale: 0.9, y: -10 }}
      transition={{ type: 'spring', stiffness: 400, damping: 30 }}
      className="flex gap-1"
    >
      {dragEnabled && (
        <div className="shrink-0 cursor-grab active:cursor-grabbing self-center" {...listeners} {...attributes}>
          {dragHandle}
        </div>
      )}
      <div className="min-w-0 flex-1">{children}</div>
    </motion.div>
  )
}

function SortableColumnWrap({
  column,
  header,
  children,
}: { column: BoardColumnDto; header: React.ReactNode; children: React.ReactNode }) {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: COL_SORT_PREFIX + column.id,
  })
  const style = { transform: CSS.Transform.toString(transform), transition }
  return (
    <motion.div
      ref={setNodeRef}
      style={style}
      layout
      initial={{ opacity: 0, scale: 0.95 }}
      animate={{ opacity: isDragging ? 0.7 : 1, scale: 1 }}
      exit={{ opacity: 0, scale: 0.9 }}
      transition={{ type: 'spring', stiffness: 300, damping: 25 }}
      className={`shrink-0 w-72 ${isDragging ? 'z-10 shadow-2xl rounded-xl' : ''}`}
    >
      <div {...attributes} {...listeners} className="cursor-grab active:cursor-grabbing">
        {header}
      </div>
      {children}
    </motion.div>
  )
}

/* Overlay card shown while dragging a task */
function TaskOverlayCard({ task }: { task: TaskDto }) {
  return (
    <div className="w-64 rounded-xl border border-blue-300 bg-[var(--color-card-bg)] p-3 shadow-2xl ring-2 ring-blue-400/50">
      <div className="font-medium text-[var(--color-text-primary)]">{task.title}</div>
      {task.priority && <span className="mt-1 inline-block text-xs text-[var(--color-text-muted)]">{task.priority}</span>}
    </div>
  )
}

export function ProjectPage() {
  const { projectId } = useParams()
  const { showError } = useToast()
  const { role } = useAuth()
  const id = projectId ? parseInt(projectId, 10) : NaN

  const canCreateTask = role === 'Boss' || role === 'HeadDep'
  const canCreateColumn = role === 'HeadDep'
  const canDragTasks = role === 'HeadDep'

  const [project, setProject] = useState<ProjectDto | null>(null)
  const [columns, setColumns] = useState<BoardColumnDto[]>([])
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [addColumnTitle, setAddColumnTitle] = useState('')
  const [addColumnOpen, setAddColumnOpen] = useState(false)
  const [addTaskColumnId, setAddTaskColumnId] = useState<number | null>(null)
  const [addTaskTitle, setAddTaskTitle] = useState('')
  const [addTaskLoading, setAddTaskLoading] = useState(false)
  const [selectedTask, setSelectedTask] = useState<TaskDto | null>(null)
  const [lastCommentReceived, setLastCommentReceived] = useState<{ taskId: number; comment: TaskCommentDto } | null>(null)
  const [incomingChatMessage, setIncomingChatMessage] = useState<ProjectChatMessageDto | null>(null)
  const [activeDragTask, setActiveDragTask] = useState<TaskDto | null>(null)

  const columnsRef = useRef<BoardColumnDto[]>([])
  const load = useCallback(async () => {
    if (Number.isNaN(id)) return
    setLoading(true)
    setError(null)
    try {
      const projRes = await projectsApi.getById(id)
      const proj = toProject(projRes.data)
      if (!proj) {
        setError('Проект не найден')
        setLoading(false)
        return
      }
      setProject(proj)

      try {
        await boardApi.get(id)
      } catch (boardErr: unknown) {
        const status = (boardErr as { response?: { status?: number } })?.response?.status
        if (status === 404) {
          try { await boardApi.create(id, { name: 'Канбан' }) } catch { /* ignore */ }
        }
      }

      try {
        const colsRes = await boardApi.getColumns(id)
        const cols = toBoardColumns(colsRes.data)
        setColumns(cols)
        columnsRef.current = cols
      } catch {
        if (columnsRef.current.length > 0) setColumns(columnsRef.current)
      }

      try {
        const tasksRes = await tasksApi.getAll(id)
        const taskList = toTasks(tasksRes.data)
        setTasks(taskList)
      } catch { /* task load failed, keep current */ }
    } catch {
      setError('Проект не найден')
    } finally {
      setLoading(false)
    }
  }, [id])

  useProjectHub(Number.isNaN(id) ? null : id, {
    onTaskCreated: (task) => {
      const t = toTask(task)
      if (t) setTasks((prev) => (prev.some((x) => x.id === t.id) ? prev : [...prev, t]))
      else load()
    },
    onTaskMoved: () => load(),
    onCommentAdded: (taskId, comment) => setLastCommentReceived({ taskId, comment }),
    onChatMessage: setIncomingChatMessage,
    onColumnCreated: (column: BoardColumnDtoRaw) => {
      const col = toBoardColumn(column)
      if (col) {
        setColumns((prev) => {
          if (prev.some((c) => c.id === col.id)) return prev
          const next = [...prev, col]
          columnsRef.current = next
          return next
        })
      } else {
        load()
      }
    },
  })

  useEffect(() => { load() }, [load])

  useEffect(() => {
    const handler = () => load()
    window.addEventListener('project:updated', handler)
    return () => window.removeEventListener('project:updated', handler)
  }, [load])

  const handleCreateColumn = async (e: React.FormEvent) => {
    if (Number.isNaN(id)) return
    e.preventDefault()
    const title = addColumnTitle.trim()
    if (!title) return
    try {
      const { data } = await boardApi.createColumn(id, { title })
      const col = toBoardColumn(data)
      if (col) {
        setColumns((prev) => {
          if (prev.some((c) => c.id === col.id)) return prev
          const next = [...prev, col]
          columnsRef.current = next
          return next
        })
        setAddColumnTitle('')
        setAddColumnOpen(false)
      } else {
        const msg = extractErrorMessage(data) ?? 'Не удалось создать колонку'
        setError(msg)
        showError(msg)
      }
    } catch (err: unknown) {
      const e = err as { response?: { data?: unknown } }
      const msg = extractErrorMessage(e?.response?.data) ?? 'Не удалось создать колонку'
      setError(msg)
      showError(msg)
    }
  }

  const handleCreateTask = async (e: React.FormEvent) => {
    if (Number.isNaN(id) || addTaskColumnId == null) return
    e.preventDefault()
    const title = addTaskTitle.trim()
    if (!title) return
    setAddTaskLoading(true)
    try {
      const { data } = await tasksApi.create(id, {
        title,
        columnId: addTaskColumnId,
      })
      const task = toTask(data)
      if (task) {
        setTasks((prev) => prev.some((t) => t.id === task.id) ? prev : [...prev, task])
        setAddTaskTitle('')
        setAddTaskColumnId(null)
      } else if (isSuccessResponse(data)) {
        setAddTaskTitle('')
        setAddTaskColumnId(null)
      } else {
        const msg = extractErrorMessage(data) ?? 'Не удалось создать задачу'
        setError(msg)
        showError(msg)
      }
    } catch (err: unknown) {
      const res = (err as { response?: { data?: unknown; status?: number } })?.response
      const msg = extractErrorMessage(res?.data) ?? (res?.status === 404 ? 'Колонка не найдена' : 'Не удалось создать задачу')
      setError(msg)
      showError(msg)
    } finally {
      setAddTaskLoading(false)
    }
  }

  const handleToggleComplete = async (task: TaskDto) => {
    try {
      const { data } = await tasksApi.update(id, task.id, { isCompleted: !task.isCompleted })
      const updated = toTask(data)
      if (updated) {
        setTasks((prev) => prev.map((t) => (t.id === task.id ? updated : t)))
        if (selectedTask?.id === task.id) setSelectedTask(updated)
      }
    } catch {
      showError('Не удалось изменить статус')
    }
  }

  const tasksByColumn = columns.map((col) => ({
    column: col,
    tasks: tasks.filter((t) => t.columnId === col.id).sort((a, b) => a.orderIndex - b.orderIndex),
  }))

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 8 } })
  )

  const handleDragStart = useCallback(
    (event: DragStartEvent) => {
      const activeId = String(event.active.id)
      if (activeId.startsWith(TASK_PREFIX)) {
        const taskId = parseInt(activeId.slice(TASK_PREFIX.length), 10)
        const task = tasks.find((t) => t.id === taskId)
        if (task) setActiveDragTask(task)
      }
    },
    [tasks]
  )

  const handleDragEnd = useCallback(
    async (event: DragEndEvent) => {
      setActiveDragTask(null)
      const { active, over } = event
      if (!over) return
      const activeId = String(active.id)
      const overId = String(over.id)
      if (activeId.startsWith(COL_SORT_PREFIX)) {
        const oldIndex = columns.findIndex((c) => COL_SORT_PREFIX + c.id === activeId)
        const newIndex = columns.findIndex((c) => COL_SORT_PREFIX + c.id === overId)
        if (oldIndex === -1 || newIndex === -1 || oldIndex === newIndex) return
        const newOrder = arrayMove(columns, oldIndex, newIndex)
        setColumns(newOrder)
        try {
          await boardApi.reorderColumns(id, { columnIds: newOrder.map((c) => c.id) })
        } catch {
          setColumns(columns)
          const msg = 'Не удалось изменить порядок колонок'
          setError(msg)
          showError(msg)
        }
      } else if (activeId.startsWith(TASK_PREFIX) && overId.startsWith(COL_PREFIX)) {
        const taskId = parseInt(activeId.slice(TASK_PREFIX.length), 10)
        const columnId = parseInt(overId.slice(COL_PREFIX.length), 10)
        if (Number.isNaN(taskId) || Number.isNaN(columnId)) return
        const task = tasks.find((t) => t.id === taskId)
        if (!task || task.columnId === columnId) return
        const prevTasks = [...tasks]
        setTasks((prev) =>
          prev.map((t) => (t.id === taskId ? { ...t, columnId, orderIndex: 0 } : t))
        )
        try {
          const { data } = await tasksApi.move(id, taskId, { columnId })
          const moved = toTask(data)
          if (moved) {
            setTasks((prev) => prev.map((t) => (t.id === taskId ? moved : t)))
          } else {
            setTasks(prevTasks)
          }
        } catch {
          setTasks(prevTasks)
          const msg = 'Не удалось переместить задачу'
          setError(msg)
          showError(msg)
        }
      }
    },
    [id, columns, tasks, showError]
  )

  if (Number.isNaN(id)) {
    return <p className="text-[var(--color-text-muted)]">Неверный ID проекта</p>
  }

  if (loading && !project) {
    return (
      <div className="flex h-full flex-col">
        <div className="mb-4 flex items-center justify-between">
          <div className="skeleton h-7 w-48 rounded" />
        </div>
        <div className="flex flex-1 gap-4 overflow-x-auto pb-4">
          {[1, 2, 3].map((i) => (
            <SkeletonColumn key={i} />
          ))}
        </div>
      </div>
    )
  }

  if (!project) {
    return (
      <motion.div initial={{ opacity: 0 }} animate={{ opacity: 1 }}>
        <p className="text-red-500">{error ?? 'Проект не найден'}</p>
      </motion.div>
    )
  }

  return (
    <div className="flex h-full flex-col">
      <div className="mb-4 flex items-center justify-between">
        <motion.h1
          initial={{ opacity: 0, x: -10 }}
          animate={{ opacity: 1, x: 0 }}
          className="text-xl font-semibold text-[var(--color-text-primary)]"
        >
          {project.name}
        </motion.h1>
      </div>
      {error && (
        <motion.p initial={{ opacity: 0 }} animate={{ opacity: 1 }} className="mb-2 text-sm text-red-500">
          {error}
        </motion.p>
      )}

      <div className="flex min-h-0 flex-1 flex-col gap-4 lg:flex-row">
        <div className="min-h-0 min-w-0 flex-1">
          <DndContext sensors={sensors} onDragStart={handleDragStart} onDragEnd={handleDragEnd}>
            <SortableContext
              items={columns.map((c) => COL_SORT_PREFIX + c.id)}
              strategy={horizontalListSortingStrategy}
            >
              <div className="flex flex-1 gap-4 overflow-x-auto pb-4">
                <AnimatePresence mode="popLayout">
                  {tasksByColumn.map(({ column, tasks: colTasks }) => (
                    <SortableColumnWrap
                      key={column.id}
                      column={column}
                      header={
                        <div className="rounded-t-xl border border-b-0 border-[var(--color-border)] bg-[var(--color-surface-alt)] px-3 py-2 font-medium text-[var(--color-text-primary)] transition-colors">
                          <div className="flex items-center justify-between">
                            <span>{column.title}</span>
                            <span className="ml-2 rounded-full bg-[var(--color-surface-hover)] px-2 py-0.5 text-xs text-[var(--color-text-muted)]">
                              {colTasks.length}
                            </span>
                          </div>
                        </div>
                      }
                    >
                      <DroppableColumn
                        id={COL_PREFIX + column.id}
                        className="flex flex-1 flex-col rounded-b-xl border border-t-0 border-[var(--color-border)] bg-[var(--color-surface-alt)]"
                      >
                        <div className="flex-1 space-y-2 overflow-y-auto p-2 min-h-[120px]">
                          <AnimatePresence mode="popLayout">
                            {colTasks.map((task) => (
                              <DraggableTaskCard
                                key={task.id}
                                task={task}
                                dragEnabled={canDragTasks}
                                dragHandle={
                                  <span className="px-0.5 text-sm text-[var(--color-text-muted)] hover:text-[var(--color-text-secondary)] transition-colors">
                                    <svg className="h-4 w-4" viewBox="0 0 16 16" fill="currentColor">
                                      <circle cx="5" cy="3" r="1.5" />
                                      <circle cx="11" cy="3" r="1.5" />
                                      <circle cx="5" cy="8" r="1.5" />
                                      <circle cx="11" cy="8" r="1.5" />
                                      <circle cx="5" cy="13" r="1.5" />
                                      <circle cx="11" cy="13" r="1.5" />
                                    </svg>
                                  </span>
                                }
                              >
                                <Card
                                  padding="sm"
                                  className={
                                    'cursor-pointer transition-all duration-200 hover:shadow-md hover:-translate-y-0.5 active:scale-[0.98] ' +
                                    (task.isCompleted
                                      ? 'bg-emerald-50 border-emerald-200 dark:bg-emerald-900/20 dark:border-emerald-800'
                                      : '')
                                  }
                                  onClick={() => setSelectedTask(task)}
                                >
                                  <div className="flex items-start gap-2">
                                    <motion.div
                                      whileTap={{ scale: 0.8 }}
                                      className="mt-0.5"
                                    >
                                      <input
                                        type="checkbox"
                                        checked={task.isCompleted}
                                        onChange={(e) => {
                                          e.stopPropagation()
                                          handleToggleComplete(task)
                                        }}
                                        onClick={(e) => e.stopPropagation()}
                                        className="h-4 w-4 shrink-0 rounded border-[var(--color-input-border)] cursor-pointer"
                                      />
                                    </motion.div>
                                    <div className="min-w-0 flex-1">
                                      <div
                                        className={
                                          'font-medium transition-all ' +
                                          (task.isCompleted
                                            ? 'text-[var(--color-text-muted)] line-through'
                                            : 'text-[var(--color-text-primary)]')
                                        }
                                      >
                                        {task.title}
                                      </div>
                                      {task.priority && (
                                        <span className="mt-1 inline-block rounded-full bg-[var(--color-surface-hover)] px-2 py-0.5 text-xs text-[var(--color-text-muted)]">
                                          {task.priority}
                                        </span>
                                      )}
                                      {task.assignees.length > 0 && (
                                        <p className="mt-1 text-xs text-[var(--color-text-muted)]">
                                          {task.assignees.map((a) => a.email).join(', ')}
                                        </p>
                                      )}
                                    </div>
                                  </div>
                                </Card>
                              </DraggableTaskCard>
                            ))}
                          </AnimatePresence>
                          {canCreateTask && (
                            <Button
                              variant="ghost"
                              type="button"
                              className="w-full !py-1.5 text-sm text-[var(--color-text-muted)] hover:text-blue-500"
                              onClick={() => {
                                setAddTaskColumnId(column.id)
                                setAddTaskTitle('')
                              }}
                            >
                              + Задача
                            </Button>
                          )}
                        </div>
                      </DroppableColumn>
                    </SortableColumnWrap>
                  ))}
                </AnimatePresence>

                {canCreateColumn && (
                <div className="w-72 shrink-0">
                  <AnimatePresence mode="wait">
                    {addColumnOpen ? (
                      <motion.div
                        key="form"
                        initial={{ opacity: 0, scale: 0.95 }}
                        animate={{ opacity: 1, scale: 1 }}
                        exit={{ opacity: 0, scale: 0.95 }}
                      >
                        <Card padding="sm">
                          <form onSubmit={handleCreateColumn} className="space-y-2">
                            <Input
                              placeholder="Название колонки"
                              value={addColumnTitle}
                              onChange={(e) => setAddColumnTitle(e.target.value)}
                              autoFocus
                            />
                            <div className="flex gap-2">
                              <Button type="submit" disabled={!addColumnTitle.trim()}>
                                Добавить
                              </Button>
                              <Button type="button" variant="ghost" onClick={() => setAddColumnOpen(false)}>
                                Отмена
                              </Button>
                            </div>
                          </form>
                        </Card>
                      </motion.div>
                    ) : (
                      <motion.button
                        key="button"
                        initial={{ opacity: 0 }}
                        animate={{ opacity: 1 }}
                        exit={{ opacity: 0 }}
                        whileHover={{ scale: 1.02 }}
                        whileTap={{ scale: 0.98 }}
                        type="button"
                        onClick={() => setAddColumnOpen(true)}
                        className="flex w-full items-center justify-center rounded-xl border border-dashed border-[var(--color-border)] py-6 text-[var(--color-text-muted)] hover:border-blue-400 hover:text-blue-500 transition-colors"
                      >
                        + Колонка
                      </motion.button>
                    )}
                  </AnimatePresence>
                </div>
                )}
              </div>
            </SortableContext>

            <DragOverlay>
              {activeDragTask && <TaskOverlayCard task={activeDragTask} />}
            </DragOverlay>
          </DndContext>
        </div>
        <aside className="w-full shrink-0 lg:w-80">
          <ProjectChatPanel projectId={id} incomingMessage={incomingChatMessage} className="h-full min-h-[280px]" />
        </aside>
      </div>

      {selectedTask && (
        <TaskDetailModal
          projectId={id}
          task={selectedTask}
          columns={columns}
          onClose={() => setSelectedTask(null)}
          onTaskUpdated={(updated) => {
            setTasks((prev) => prev.map((t) => (t.id === updated.id ? updated : t)))
          }}
          lastCommentReceived={lastCommentReceived}
          onCommentReceived={() => setLastCommentReceived(null)}
        />
      )}

      <Modal
        open={addTaskColumnId !== null}
        onClose={() => setAddTaskColumnId(null)}
        title="Новая задача"
        footer={
          <>
            <Button variant="ghost" type="button" onClick={() => setAddTaskColumnId(null)}>
              Отмена
            </Button>
            <Button
              type="submit"
              form="add-task-form"
              disabled={addTaskLoading || !addTaskTitle.trim()}
            >
              {addTaskLoading ? 'Создание...' : 'Создать'}
            </Button>
          </>
        }
      >
        <form id="add-task-form" onSubmit={handleCreateTask} className="space-y-3">
          <Input
            label="Название"
            value={addTaskTitle}
            onChange={(e) => setAddTaskTitle(e.target.value)}
            placeholder="Заголовок задачи"
            required
          />
        </form>
      </Modal>
    </div>
  )
}
