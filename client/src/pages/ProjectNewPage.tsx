import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { motion } from 'framer-motion'
import { projectsApi } from '../api/projects.api'
import { extractData, extractErrorMessage, isSuccessResponse, toProject } from '../api/utils'
import { useProjectsContext } from '../contexts/ProjectsContext'
import { useToast } from '../contexts/ToastContext'
import { Button } from '../components/ui/Button'
import { Card } from '../components/ui/Card'
import { Input } from '../components/ui/Input'

export function ProjectNewPage() {
  const { refetch } = useProjectsContext()
  const { showError } = useToast()
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const navigate = useNavigate()

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError(null)
    setLoading(true)
    try {
      const { data } = await projectsApi.create({ name, description: description || null })
      let project = toProject(data)
      if (!project && isSuccessResponse(data)) {
        const raw = extractData<Record<string, unknown>>(data) ?? (data as unknown as Record<string, unknown>)
        const id = raw?.id ?? raw?.Id
        if (id != null) {
          project = {
            id: Number(id),
            name: String(raw?.name ?? raw?.Name ?? name),
            description:
              typeof (raw?.description ?? raw?.Description) === 'string'
                ? String(raw?.description ?? raw?.Description)
                : null,
            isCompleted: Boolean(raw?.isCompleted ?? raw?.IsCompleted ?? false),
            createdAt: String(raw?.createdAt ?? raw?.CreatedAt ?? new Date().toISOString()),
          }
        }
      }
      if (project) {
        refetch().catch(() => {})
        navigate(`/projects/${project.id}`, { replace: true })
        return
      }
      const msg = extractErrorMessage(data) ?? 'Ошибка создания'
      setError(msg)
      showError(msg)
    } catch (err: unknown) {
      const e = err as { response?: { data?: unknown } }
      const msg = extractErrorMessage(e?.response?.data) ?? 'Ошибка создания'
      setError(msg)
      showError(msg)
    } finally {
      setLoading(false)
    }
  }

  return (
    <motion.div initial={{ opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.3 }}>
      <h1 className="mb-4 text-xl font-semibold text-[var(--color-text-primary)]">Новый проект</h1>
      <Card className="max-w-md">
        <form onSubmit={handleSubmit} className="space-y-3">
          <Input label="Название" value={name} onChange={(e) => setName(e.target.value)} required />
          <Input label="Описание" value={description} onChange={(e) => setDescription(e.target.value)} />
          {error && (
            <motion.p initial={{ opacity: 0 }} animate={{ opacity: 1 }} className="text-sm text-red-500">
              {error}
            </motion.p>
          )}
          <Button type="submit" disabled={loading}>
            {loading ? 'Создание...' : 'Создать'}
          </Button>
        </form>
      </Card>
    </motion.div>
  )
}
