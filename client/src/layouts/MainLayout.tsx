import { useState, useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import { Link, Outlet, useParams, useNavigate, useLocation } from 'react-router-dom'
import { motion, AnimatePresence } from 'framer-motion'
import { useAuth } from '../contexts/AuthContext'
import { useProjectsContext } from '../contexts/ProjectsContext'
import { useToast } from '../contexts/ToastContext'
import { projectsApi } from '../api/projects.api'
import { extractErrorMessage, toProject } from '../api/utils'
import { Button } from '../components/ui/Button'
import { Modal } from '../components/ui/Modal'
import { Input } from '../components/ui/Input'
import { ThemeToggle } from '../components/ui/ThemeToggle'
import { NotificationsDropdown } from '../components/notifications/NotificationsDropdown'
import type { ProjectDto } from '../api/types'

export function MainLayout() {
  const { logout, role, username } = useAuth()
  const { projects, loading, refetch } = useProjectsContext()
  const { showError } = useToast()
  const navigate = useNavigate()
  const location = useLocation()
  const { projectId } = useParams()
  const [sidebarOpen, setSidebarOpen] = useState(true)
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)
  const [menuProjectId, setMenuProjectId] = useState<number | null>(null)
  const [editProject, setEditProject] = useState<ProjectDto | null>(null)
  const [editName, setEditName] = useState('')
  const [editLoading, setEditLoading] = useState(false)
  const [menuAnchor, setMenuAnchor] = useState<{ left: number; top: number } | null>(null)
  const menuRef = useRef<HTMLDivElement>(null)

  const canCreateProject = role === 'HeadDep'
  const canEditProject = role === 'HeadDep'

  useEffect(() => {
    if (mobileMenuOpen) setMobileMenuOpen(false)
  }, [projectId])

  useEffect(() => {
    if (menuProjectId == null) return
    const handleClickOutside = (e: MouseEvent) => {
      const target = e.target as Node
      const portalMenu = document.getElementById('project-menu-portal')
      const anchor = menuRef.current
      if ((!portalMenu || !portalMenu.contains(target)) && (!anchor || !anchor.contains(target))) {
        setMenuProjectId(null)
        setMenuAnchor(null)
      }
    }
    const timer = setTimeout(() => {
      document.addEventListener('mousedown', handleClickOutside)
    }, 0)
    return () => {
      clearTimeout(timer)
      document.removeEventListener('mousedown', handleClickOutside)
    }
  }, [menuProjectId])

  const handleEdit = (p: ProjectDto) => {
    setMenuProjectId(null)
    setMenuAnchor(null)
    setEditProject(p)
    setEditName(p.name)
  }

  const handleSaveEdit = async () => {
    if (!editProject) return
    setEditLoading(true)
    try {
      const { data } = await projectsApi.update(editProject.id, { name: editName.trim() || editProject.name })
      const updated = toProject(data)
      if (updated) {
        await refetch()
        setEditProject(null)
        if (projectId === String(editProject.id)) {
          window.dispatchEvent(new Event('project:updated'))
        }
      } else {
        showError(extractErrorMessage(data) ?? 'Не удалось сохранить')
      }
    } catch {
      showError('Не удалось сохранить')
    } finally {
      setEditLoading(false)
    }
  }

  const handleToggleComplete = async (p: ProjectDto) => {
    setMenuProjectId(null)
    setMenuAnchor(null)
    try {
      const { data } = await projectsApi.update(p.id, { isCompleted: !p.isCompleted })
      if (toProject(data)) refetch()
      else showError(extractErrorMessage(data) ?? 'Ошибка')
    } catch {
      showError('Не удалось изменить статус')
    }
  }

  const handleDelete = async (p: ProjectDto) => {
    setMenuProjectId(null)
    setMenuAnchor(null)
    if (!confirm(`Удалить проект «${p.name}»?`)) return
    try {
      await projectsApi.delete(p.id)
      refetch()
      if (projectId === String(p.id)) navigate('/')
    } catch {
      showError('Не удалось удалить проект')
    }
  }

  return (
    <div className="flex h-screen bg-[var(--color-surface)] transition-colors duration-300">
      {/* Mobile overlay */}
      <AnimatePresence>
        {mobileMenuOpen && (
          <motion.div
            aria-hidden
            className="fixed inset-0 z-40 bg-[var(--color-overlay)] md:hidden"
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            onClick={() => setMobileMenuOpen(false)}
          />
        )}
      </AnimatePresence>

      {/* Sidebar */}
      <motion.aside
        className={
          'fixed left-0 top-0 z-50 flex h-full flex-col border-r border-[var(--color-border)] bg-[var(--color-sidebar-bg)] shadow-lg transition-colors duration-300 md:relative md:ml-0 md:shadow-none ' +
          (mobileMenuOpen ? 'translate-x-0' : '-translate-x-full md:translate-x-0')
        }
        animate={{ width: sidebarOpen ? 224 : 56 }}
        transition={{ type: 'spring', stiffness: 300, damping: 30 }}
      >
        <div className="flex h-14 shrink-0 items-center justify-between border-b border-[var(--color-border-light)] px-3">
          <AnimatePresence mode="wait">
            {sidebarOpen && (
              <motion.span
                key="title"
                initial={{ opacity: 0, x: -10 }}
                animate={{ opacity: 1, x: 0 }}
                exit={{ opacity: 0, x: -10 }}
                className="font-semibold text-[var(--color-text-primary)]"
              >
                Проекты
              </motion.span>
            )}
          </AnimatePresence>
          <Button
            variant="ghost"
            type="button"
            onClick={() => setSidebarOpen((o) => !o)}
            className="!p-2 hidden md:block"
            aria-label={sidebarOpen ? 'Свернуть' : 'Развернуть'}
          >
            <motion.span
              animate={{ rotate: sidebarOpen ? 0 : 180 }}
              transition={{ duration: 0.2 }}
              className="inline-block"
            >
              {'\u2039'}
            </motion.span>
          </Button>
          <Button variant="ghost" type="button" onClick={() => setMobileMenuOpen(false)} className="!p-2 md:hidden" aria-label="Закрыть">
            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </Button>
        </div>

        <nav className="flex-1 overflow-y-auto p-2">
          {loading && (
            <div className="space-y-2">
              {[1, 2, 3].map((i) => (
                <div key={i} className="skeleton h-9 rounded-lg" />
              ))}
            </div>
          )}
          {!loading && (
            <ul className="space-y-0.5">
              <AnimatePresence mode="popLayout">
                {projects.map((p) => (
                  <motion.li
                    key={p.id}
                    layout
                    initial={{ opacity: 0, x: -20 }}
                    animate={{ opacity: 1, x: 0 }}
                    exit={{ opacity: 0, x: -20 }}
                    className="group relative flex items-center gap-0.5 rounded-lg"
                  >
                    <Link
                      to={'/projects/' + p.id}
                      className={
                        'min-w-0 flex-1 rounded-lg px-3 py-2 text-sm transition-all duration-150 ' +
                        (projectId === String(p.id)
                          ? 'bg-[var(--color-sidebar-active)] font-medium text-[var(--color-sidebar-active-text)]'
                          : 'text-[var(--color-sidebar-text)] hover:bg-[var(--color-surface-hover)]') +
                        (p.isCompleted ? ' line-through opacity-70' : '')
                      }
                    >
                      {sidebarOpen ? p.name : p.name.slice(0, 1)}
                    </Link>
                    {sidebarOpen && canEditProject && (
                      <div ref={menuProjectId === p.id ? menuRef : undefined} className="relative shrink-0">
                        <Button
                          variant="ghost"
                          type="button"
                          className="!p-1.5 opacity-0 group-hover:opacity-100 transition-opacity"
                          aria-label="Меню проекта"
                          onClick={(e) => {
                            e.preventDefault()
                            e.stopPropagation()
                            if (menuProjectId === p.id) {
                              setMenuProjectId(null)
                              setMenuAnchor(null)
                            } else {
                              const rect = (e.currentTarget as HTMLElement).getBoundingClientRect()
                              setMenuAnchor({ left: rect.left, top: rect.bottom + 4 })
                              setMenuProjectId(p.id)
                            }
                          }}
                        >
                          <svg className="h-4 w-4" fill="currentColor" viewBox="0 0 20 20">
                            <path d="M10 6a2 2 0 110-4 2 2 0 010 4zM10 12a2 2 0 110-4 2 2 0 010 4zM10 18a2 2 0 110-4 2 2 0 010 4z" />
                          </svg>
                        </Button>
                      </div>
                    )}
                  </motion.li>
                ))}
              </AnimatePresence>
            </ul>
          )}
          {canCreateProject && (
            <AnimatePresence mode="wait">
              {sidebarOpen ? (
                <motion.div key="full" initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
                  <Link
                    to="/projects/new"
                    className="mt-2 block rounded-lg border border-dashed border-[var(--color-border)] px-3 py-2 text-center text-sm text-[var(--color-text-muted)] hover:border-blue-400 hover:text-blue-500 transition-colors"
                  >
                    + Новый проект
                  </Link>
                </motion.div>
              ) : (
                <motion.div key="icon" initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
                  <Link
                    to="/projects/new"
                    className="mt-2 block rounded-lg px-2 py-2 text-center text-[var(--color-text-muted)] hover:bg-[var(--color-surface-hover)]"
                    title="Новый проект"
                  >
                    +
                  </Link>
                </motion.div>
              )}
            </AnimatePresence>
          )}
        </nav>
      </motion.aside>

      {/* Context menu portal */}
      {menuProjectId != null && menuAnchor != null && canEditProject && (() => {
        const p = projects.find((x) => x.id === menuProjectId)
        if (!p) return null
        return createPortal(
          <div
            id="project-menu-portal"
            className="fixed z-[100] min-w-[11rem] rounded-lg border border-[var(--color-card-border)] bg-[var(--color-card-bg)] py-1 shadow-xl animate-[fadeIn_0.12s_ease-out]"
            style={{ left: menuAnchor.left, top: menuAnchor.top }}
          >
            <button
              type="button"
              className="block w-full whitespace-nowrap px-3 py-2 text-left text-sm text-[var(--color-text-primary)] hover:bg-[var(--color-surface-hover)] transition-colors"
              onClick={() => handleEdit(p)}
            >
              Редактировать
            </button>
            <button
              type="button"
              className="block w-full whitespace-nowrap px-3 py-2 text-left text-sm text-[var(--color-text-primary)] hover:bg-[var(--color-surface-hover)] transition-colors"
              onClick={() => handleToggleComplete(p)}
            >
              {p.isCompleted ? 'Снять отметку' : 'Пометить выполненным'}
            </button>
            <button
              type="button"
              className="block w-full whitespace-nowrap px-3 py-2 text-left text-sm text-red-500 hover:bg-red-50 dark:hover:bg-red-900/20 transition-colors"
              onClick={() => handleDelete(p)}
            >
              Удалить
            </button>
          </div>,
          document.body
        )
      })()}

      {/* Main content */}
      <div className="flex min-w-0 flex-1 flex-col overflow-hidden">
        <header className="flex h-12 shrink-0 items-center justify-between gap-2 border-b border-[var(--color-border)] bg-[var(--color-surface-raised)] px-3 transition-colors duration-300 sm:h-14 sm:px-4">
          <Button variant="ghost" type="button" onClick={() => setMobileMenuOpen(true)} className="!p-2 md:hidden" aria-label="Меню">
            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </Button>
          <div className="flex flex-1 items-center gap-2 sm:gap-3">
            <Link
              to="/"
              className="rounded-lg px-3 py-1.5 text-sm font-medium text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-hover)] hover:text-[var(--color-text-primary)] transition-colors inline-flex items-center gap-1.5"
            >
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-4 0a1 1 0 01-1-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 01-1 1" />
              </svg>
              <span className="hidden sm:inline">Главная</span>
            </Link>
            <div className="flex-1" />
            {role === 'Admin' && (
              <Link
                to="/admin/users"
                className="hidden rounded-lg px-2 py-1.5 text-sm text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-hover)] hover:text-[var(--color-text-primary)] transition-colors sm:inline-flex items-center gap-1.5"
              >
                <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M12 4.354a4 4 0 110 5.292M15 21H3v-1a6 6 0 0112 0v1zm0 0h6v-1a6 6 0 00-9-5.197M13 7a4 4 0 11-8 0 4 4 0 018 0z" />
                </svg>
                Пользователи
              </Link>
            )}
            <ThemeToggle />
            <NotificationsDropdown />
            <Link
              to="/profile"
              className="hidden rounded-lg px-2 py-1.5 text-sm text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-hover)] hover:text-[var(--color-text-primary)] transition-colors sm:inline-flex items-center gap-1.5"
            >
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
              </svg>
              {username ?? 'Профиль'}
            </Link>
            <Button variant="ghost" type="button" onClick={logout} className="!py-1.5 text-sm sm:!py-2">
              Выйти
            </Button>
          </div>
        </header>
        <main className="min-h-0 flex-1 overflow-auto p-3 sm:p-4">
          <AnimatePresence mode="wait">
            <motion.div
              key={location.pathname}
              initial={{ opacity: 0, y: 8 }}
              animate={{ opacity: 1, y: 0 }}
              exit={{ opacity: 0, y: -8 }}
              transition={{ duration: 0.2 }}
              className="h-full"
            >
              <Outlet />
            </motion.div>
          </AnimatePresence>
        </main>
      </div>

      {/* Edit project modal */}
      {editProject && (
        <Modal open={!!editProject} title="Редактировать проект" onClose={() => setEditProject(null)}>
          <div className="space-y-3">
            <Input label="Название" value={editName} onChange={(e) => setEditName(e.target.value)} />
            <div className="flex gap-2 justify-end">
              <Button variant="ghost" onClick={() => setEditProject(null)}>Отмена</Button>
              <Button onClick={handleSaveEdit} disabled={editLoading}>{editLoading ? 'Сохранение...' : 'Сохранить'}</Button>
            </div>
          </div>
        </Modal>
      )}
    </div>
  )
}
