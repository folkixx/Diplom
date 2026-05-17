import { useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { motion, AnimatePresence } from 'framer-motion'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { Modal } from '../components/ui/Modal'
import { SkeletonCard } from '../components/ui/Skeleton'
import { useProjectsContext } from '../contexts/ProjectsContext'
import { useAuth } from '../contexts/AuthContext'
import { useToast } from '../contexts/ToastContext'
import { projectsApi } from '../api/projects.api'
import { extractData, extractErrorMessage, isSuccessResponse } from '../api/utils'
import type { ProjectDto, ProjectMemberDto } from '../api/types'

const cardVariants = {
  hidden: { opacity: 0, y: 20, scale: 0.97 },
  visible: (i: number) => ({
    opacity: 1,
    y: 0,
    scale: 1,
    transition: { delay: i * 0.05, duration: 0.3, ease: 'easeOut' as const },
  }),
}

export function HomePage() {
  const { projects, loading } = useProjectsContext()
  const { role } = useAuth()
  const { showError } = useToast()
  const canCreateProject = role === 'HeadDep'
  const canManageMembers = role === 'HeadDep'
  const [membersModal, setMembersModal] = useState<{ project: ProjectDto } | null>(null)
  const [members, setMembers] = useState<ProjectMemberDto[]>([])
  const [membersLoading, setMembersLoading] = useState(false)
  const [addUserId, setAddUserId] = useState('')
  const [addRole, setAddRole] = useState('Member')
  const [addError, setAddError] = useState<string | null>(null)
  const [removing, setRemoving] = useState<number | null>(null)

  useEffect(() => {
    if (!membersModal) return
    let cancelled = false
    setMembersLoading(true)
    projectsApi
      .getMembers(membersModal.project.id)
      .then(({ data }) => {
        const list = extractData<ProjectMemberDto[]>(data)
        if (!cancelled && list && Array.isArray(list)) setMembers(list)
      })
      .finally(() => {
        if (!cancelled) setMembersLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [membersModal])

  const handleAddMember = async (e: React.FormEvent) => {
    if (!membersModal) return
    e.preventDefault()
    const userId = parseInt(addUserId.trim(), 10)
    if (Number.isNaN(userId)) {
      const msg = 'Введите числовой ID пользователя'
      setAddError(msg)
      showError(msg)
      return
    }
    setAddError(null)
    setMembersLoading(true)
    try {
      const res = await projectsApi.addMember(membersModal.project.id, { userId, role: addRole })
      // Backend returns 204 NoContent (empty body) on success — check status code
      const ok = res.status === 204 || res.status === 200 || isSuccessResponse(res.data)
      if (ok) {
        setAddUserId('')
      } else {
        const msg = extractErrorMessage(res.data) ?? 'Ошибка'
        setAddError(msg)
        showError(msg)
      }
      // Always reload members list to reflect actual state
      const { data: listRes } = await projectsApi.getMembers(membersModal.project.id)
      const list = extractData<ProjectMemberDto[]>(listRes)
      if (list && Array.isArray(list)) setMembers(list)
    } catch (err: unknown) {
      const e = err as { response?: { data?: unknown; status?: number } }
      const status = e?.response?.status
      let msg = extractErrorMessage(e?.response?.data) ?? null
      if (!msg) {
        if (status === 403) msg = 'Нет прав для добавления участников (только владелец проекта)'
        else if (status === 404) msg = 'Пользователь не найден или уже является участником'
        else msg = 'Ошибка добавления'
      }
      setAddError(msg)
      showError(msg)
      // Reload members even on error — the member might have been added previously
      try {
        const { data: listRes } = await projectsApi.getMembers(membersModal.project.id)
        const list = extractData<ProjectMemberDto[]>(listRes)
        if (list && Array.isArray(list)) setMembers(list)
      } catch { /* ignore */ }
    } finally {
      setMembersLoading(false)
    }
  }

  const handleRemoveMember = async (userId: number) => {
    if (!membersModal) return
    setRemoving(userId)
    try {
      const res = await projectsApi.removeMember(membersModal.project.id, userId)
      const ok = res.status === 204 || res.status === 200 || isSuccessResponse(res.data)
      if (ok) {
        setMembers((prev) => prev.filter((m) => m.userId !== userId))
      }
    } catch {
      showError('Не удалось удалить участника')
    } finally {
      setRemoving(null)
    }
  }

  if (loading) {
    return (
      <div>
        <div className="mb-4 flex items-center justify-between">
          <div className="skeleton h-7 w-40 rounded" />
          <div className="skeleton h-10 w-36 rounded-lg" />
        </div>
        <div className="grid gap-3 grid-cols-1 sm:grid-cols-2 lg:grid-cols-3">
          {[1, 2, 3].map((i) => (
            <SkeletonCard key={i} />
          ))}
        </div>
      </div>
    )
  }

  if (projects.length === 0) {
    return (
      <motion.div initial={{ opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.3 }}>
        <h1 className="mb-4 text-xl font-semibold text-[var(--color-text-primary)]">Мои проекты</h1>
        <Card>
          <div className="py-8 text-center">
            <p className="text-[var(--color-text-secondary)]">Нет проектов.</p>
            {canCreateProject && (
              <Link
                to="/projects/new"
                className="mt-3 inline-block rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 transition-colors"
              >
                Создать первый проект
              </Link>
            )}
          </div>
        </Card>
      </motion.div>
    )
  }

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <h1 className="text-xl font-semibold text-[var(--color-text-primary)]">Мои проекты</h1>
        {canCreateProject && (
          <Link to="/projects/new">
            <Button>Создать проект</Button>
          </Link>
        )}
      </div>
      <ul className="grid gap-3 grid-cols-1 sm:grid-cols-2 lg:grid-cols-3">
        <AnimatePresence mode="popLayout">
          {projects.map((p, i) => (
            <motion.li
              key={p.id}
              custom={i}
              variants={cardVariants}
              initial="hidden"
              animate="visible"
              exit={{ opacity: 0, scale: 0.95 }}
              layout
              whileHover={{ y: -2 }}
              transition={{ type: 'spring', stiffness: 400, damping: 30 }}
            >
              <Card className={'flex flex-col transition-shadow hover:shadow-md ' + (p.isCompleted ? 'opacity-70' : '')}>
                <Link to={`/projects/${p.id}`} className="flex-1">
                  <div className="flex items-center gap-2">
                    <div className={'font-medium text-[var(--color-text-primary)] ' + (p.isCompleted ? 'line-through' : '')}>
                      {p.name}
                    </div>
                    {p.isCompleted && (
                      <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-xs text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-400">
                        Завершён
                      </span>
                    )}
                  </div>
                  {p.description && (
                    <p className="mt-1 text-sm text-[var(--color-text-secondary)] line-clamp-2">{p.description}</p>
                  )}
                </Link>
                <div className="mt-2 flex gap-2 border-t border-[var(--color-border-light)] pt-2">
                  <Link to={`/projects/${p.id}`}>
                    <Button variant="secondary" className="!py-1.5 text-xs">
                      Открыть
                    </Button>
                  </Link>
                  {canManageMembers && (
                    <Button
                      variant="ghost"
                      type="button"
                      className="!py-1.5 text-xs"
                      onClick={() => setMembersModal({ project: p })}
                    >
                      Участники
                    </Button>
                  )}
                </div>
              </Card>
            </motion.li>
          ))}
        </AnimatePresence>
      </ul>

      <Modal open={!!membersModal} onClose={() => setMembersModal(null)} title={membersModal ? `Участники: ${membersModal.project.name}` : ''}>
        {membersModal && (
          <div className="space-y-4">
            {membersLoading && !members.length ? (
              <div className="space-y-2">
                {[1, 2].map((i) => (
                  <div key={i} className="skeleton h-12 rounded-lg" />
                ))}
              </div>
            ) : (
              <ul className="space-y-2">
                <AnimatePresence>
                  {members.map((m) => (
                    <motion.li
                      key={m.userId}
                      initial={{ opacity: 0, x: -10 }}
                      animate={{ opacity: 1, x: 0 }}
                      exit={{ opacity: 0, x: 10 }}
                      className="flex items-center justify-between rounded-lg border border-[var(--color-border)] bg-[var(--color-surface-alt)] px-3 py-2"
                    >
                      <span className="text-sm text-[var(--color-text-primary)]">{m.email}</span>
                      <span className="text-xs text-[var(--color-text-muted)]">{m.role}</span>
                      <Button
                        variant="ghost"
                        type="button"
                        className="!py-1 text-xs text-red-500"
                        disabled={removing === m.userId}
                        onClick={() => handleRemoveMember(m.userId)}
                      >
                        {removing === m.userId ? '...' : 'Удалить'}
                      </Button>
                    </motion.li>
                  ))}
                </AnimatePresence>
              </ul>
            )}
            <form onSubmit={handleAddMember} className="flex flex-wrap items-end gap-2 border-t border-[var(--color-border)] pt-3">
              <Input
                label="ID пользователя"
                type="number"
                value={addUserId}
                onChange={(e) => setAddUserId(e.target.value)}
                placeholder="123"
                className="w-28"
              />
              <label className="flex flex-col gap-1">
                <span className="text-sm font-medium text-[var(--color-text-primary)]">Роль</span>
                <select
                  value={addRole}
                  onChange={(e) => setAddRole(e.target.value)}
                  className="rounded-lg border border-[var(--color-input-border)] bg-[var(--color-input-bg)] px-3 py-2 text-sm text-[var(--color-text-primary)]"
                >
                  <option value="Owner">Owner</option>
                  <option value="Member">Member</option>
                </select>
              </label>
              <Button type="submit" disabled={membersLoading}>
                Добавить
              </Button>
            </form>
            {addError && <p className="text-sm text-red-500">{addError}</p>}
          </div>
        )}
      </Modal>
    </div>
  )
}
