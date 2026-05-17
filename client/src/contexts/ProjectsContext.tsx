import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react'
import { projectsApi } from '../api/projects.api'
import { extractErrorMessage, toProjects } from '../api/utils'
import { useToast } from './ToastContext'
import type { ProjectDto } from '../api/types'

interface ProjectsContextValue {
  projects: ProjectDto[]
  loading: boolean
  refetch: () => Promise<void>
}

const ProjectsContext = createContext<ProjectsContextValue | null>(null)

export function ProjectsProvider({ children }: { children: React.ReactNode }) {
  const { showError } = useToast()
  const [projects, setProjects] = useState<ProjectDto[]>([])
  const [loading, setLoading] = useState(true)
  const lastErrorRef = useRef(0)
  const showErrorOnce = useCallback((msg: string) => {
    const now = Date.now()
    if (now - lastErrorRef.current > 2000) {
      lastErrorRef.current = now
      showError(msg)
    }
  }, [showError])
  const refetch = useCallback(async () => {
    setLoading(true)
    try {
      const { data } = await projectsApi.getMy()
      const list = toProjects(data)
      setProjects(list)
      const errMsg = extractErrorMessage(data)
      if (errMsg) showErrorOnce(errMsg)
    } catch (err: unknown) {
      const msg = extractErrorMessage((err as { response?: { data?: unknown } })?.response?.data)
        ?? 'Ошибка загрузки проектов. Проверьте, что API запущен.'
      showErrorOnce(msg)
    } finally {
      setLoading(false)
    }
  }, [showErrorOnce])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    projectsApi.getMy()
      .then(({ data }) => {
        if (cancelled) return
        const list = toProjects(data)
        setProjects(list)
        const errMsg = extractErrorMessage(data)
        if (errMsg) showErrorOnce(errMsg)
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          const msg = extractErrorMessage((err as { response?: { data?: unknown } })?.response?.data)
            ?? 'Ошибка загрузки проектов. Проверьте, что API запущен.'
          showErrorOnce(msg)
        }
      })
      .finally(() => { if (!cancelled) setLoading(false) })
    return () => { cancelled = true }
  }, [showErrorOnce])

  const value: ProjectsContextValue = { projects, loading, refetch }
  return <ProjectsContext.Provider value={value}>{children}</ProjectsContext.Provider>
}

export function useProjectsContext() {
  const ctx = useContext(ProjectsContext)
  if (!ctx) throw new Error('useProjectsContext must be used within ProjectsProvider')
  return ctx
}
