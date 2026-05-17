import { useState, useEffect } from 'react'
import { motion } from 'framer-motion'
import { Card, CardHeader } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { useAuth } from '../contexts/AuthContext'
import { useToast } from '../contexts/ToastContext'

const DISPLAY_NAME_KEY = 'user-display-name'

const ROLE_LABELS: Record<string, string> = {
  Admin: 'Администратор',
  Boss: 'Босс',
  HeadDep: 'Начальник отдела',
  Worker: 'Работник',
}

function getUserInfoFromToken(): { id: string; email: string; username: string; role: string } | null {
  try {
    const token = localStorage.getItem('accessToken')
    if (!token) return null
    const payload = JSON.parse(atob(token.split('.')[1]))
    const id =
      payload.sub ??
      payload.nameid ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ??
      '—'
    const email =
      payload.email ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ??
      '—'
    const username =
      payload.unique_name ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ??
      '—'
    const role =
      payload.role ??
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ??
      '—'
    return { id: String(id), email: String(email), username: String(username), role: String(role) }
  } catch {
    return null
  }
}

export function ProfilePage() {
  const { role } = useAuth()
  const { showError } = useToast()
  const [userInfo, setUserInfo] = useState<ReturnType<typeof getUserInfoFromToken>>(null)
  const [displayName, setDisplayName] = useState('')
  const [saved, setSaved] = useState(false)
  const [editing, setEditing] = useState(false)

  useEffect(() => {
    const info = getUserInfoFromToken()
    setUserInfo(info)
    const stored = localStorage.getItem(DISPLAY_NAME_KEY)
    if (stored) setDisplayName(stored)
    else if (info?.username) setDisplayName(info.username)
  }, [])

  const handleSave = () => {
    const name = displayName.trim()
    if (!name) {
      showError('Имя не может быть пустым')
      return
    }
    localStorage.setItem(DISPLAY_NAME_KEY, name)
    setSaved(true)
    setEditing(false)
    setTimeout(() => setSaved(false), 2000)
  }

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.3 }}
      className="mx-auto max-w-lg"
    >
      <h1 className="mb-6 text-2xl font-bold text-[var(--color-text-primary)]">Мой профиль</h1>

      <Card className="overflow-hidden">
        <CardHeader>Информация</CardHeader>

        <div className="mt-4 space-y-4">
          {/* Avatar placeholder */}
          <div className="flex items-center gap-4">
            <div className="flex h-16 w-16 items-center justify-center rounded-full bg-blue-100 text-2xl font-bold text-blue-600 dark:bg-blue-900/40 dark:text-blue-400">
              {displayName ? displayName[0].toUpperCase() : '?'}
            </div>
            <div>
              <p className="text-lg font-semibold text-[var(--color-text-primary)]">{displayName || '—'}</p>
              <p className="text-sm text-[var(--color-text-secondary)]">
                {ROLE_LABELS[role ?? ''] ?? role ?? '—'}
              </p>
            </div>
          </div>

          <div className="space-y-3 rounded-lg border border-[var(--color-border)] bg-[var(--color-surface-alt)] p-4">
            <div>
              <label className="text-xs font-medium uppercase text-[var(--color-text-muted)]">ID</label>
              <p className="mt-0.5 font-mono text-sm text-[var(--color-text-primary)]">{userInfo?.id ?? '—'}</p>
            </div>
            <div>
              <label className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Логин</label>
              <p className="mt-0.5 text-sm text-[var(--color-text-primary)]">{userInfo?.username ?? '—'}</p>
            </div>
            <div>
              <label className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Роль</label>
              <p className="mt-0.5 text-sm text-[var(--color-text-primary)]">
                {ROLE_LABELS[userInfo?.role ?? ''] ?? userInfo?.role ?? '—'}
              </p>
            </div>
            <div>
              <label className="text-xs font-medium uppercase text-[var(--color-text-muted)]">Email</label>
              <p className="mt-0.5 text-sm text-[var(--color-text-primary)]">{userInfo?.email ?? '—'}</p>
            </div>
          </div>

          <div className="space-y-2">
            <label className="text-xs font-medium uppercase text-[var(--color-text-muted)]">
              Отображаемое имя
            </label>
            {editing ? (
              <motion.div
                initial={{ opacity: 0, height: 0 }}
                animate={{ opacity: 1, height: 'auto' }}
                className="space-y-2"
              >
                <Input
                  value={displayName}
                  onChange={(e) => setDisplayName(e.target.value)}
                  placeholder="Ваше имя"
                  autoFocus
                />
                <div className="flex gap-2">
                  <Button onClick={handleSave}>Сохранить</Button>
                  <Button variant="ghost" onClick={() => setEditing(false)}>Отмена</Button>
                </div>
              </motion.div>
            ) : (
              <div className="flex items-center gap-3">
                <p className="text-sm text-[var(--color-text-primary)]">{displayName || '—'}</p>
                <Button variant="ghost" className="!py-1 text-xs" onClick={() => setEditing(true)}>
                  Изменить
                </Button>
              </div>
            )}
          </div>

          {/* Success animation */}
          <motion.div
            initial={false}
            animate={saved ? { opacity: 1, y: 0 } : { opacity: 0, y: -8 }}
            className="flex items-center gap-2 rounded-lg bg-emerald-50 px-3 py-2 text-sm text-emerald-700 dark:bg-emerald-900/30 dark:text-emerald-400"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7" />
            </svg>
            Имя сохранено
          </motion.div>
        </div>
      </Card>
    </motion.div>
  )
}
