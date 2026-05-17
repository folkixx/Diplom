import { useState, useEffect, useCallback } from 'react'
import { motion, AnimatePresence } from 'framer-motion'
import { Card, CardHeader } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { useAuth } from '../contexts/AuthContext'
import { useToast } from '../contexts/ToastContext'
import { adminApi } from '../api/admin.api'
import { extractData, extractErrorMessage } from '../api/utils'
import type { UserDto } from '../api/types'

const ROLES = ['Admin', 'Boss', 'HeadDep', 'Worker'] as const

const ROLE_LABELS: Record<string, string> = {
  Admin: 'Администратор',
  Boss: 'Босс',
  HeadDep: 'Нач. отдела',
  Worker: 'Работник',
}

export function AdminUsersPage() {
  const { role } = useAuth()
  const { showError } = useToast()
  const [users, setUsers] = useState<UserDto[]>([])
  const [loading, setLoading] = useState(true)
  const [showForm, setShowForm] = useState(false)
  const [newUsername, setNewUsername] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [newRole, setNewRole] = useState<string>('Worker')
  const [creating, setCreating] = useState(false)

  const fetchUsers = useCallback(async () => {
    try {
      const { data } = await adminApi.getUsers()
      const list = extractData<UserDto[]>(data)
      if (list) setUsers(list)
      else showError(extractErrorMessage(data) ?? 'Ошибка загрузки пользователей')
    } catch {
      showError('Ошибка загрузки пользователей')
    } finally {
      setLoading(false)
    }
  }, [showError])

  useEffect(() => {
    fetchUsers()
  }, [fetchUsers])

  if (role !== 'Admin') {
    return (
      <div className="mx-auto max-w-lg py-12 text-center">
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">Доступ запрещён</h1>
        <p className="mt-2 text-[var(--color-text-secondary)]">Эта страница доступна только администраторам.</p>
      </div>
    )
  }

  const handleCreate = async () => {
    if (!newUsername.trim() || !newPassword.trim()) {
      showError('Заполните логин и пароль')
      return
    }
    setCreating(true)
    try {
      const { data } = await adminApi.createUser({
        username: newUsername.trim(),
        password: newPassword.trim(),
        role: newRole,
      })
      const err = extractErrorMessage(data)
      if (err) {
        showError(err)
      } else {
        setNewUsername('')
        setNewPassword('')
        setNewRole('Worker')
        setShowForm(false)
        fetchUsers()
      }
    } catch (e: unknown) {
      const err = e as { response?: { data?: unknown } }
      showError(extractErrorMessage(err?.response?.data) ?? 'Ошибка создания пользователя')
    } finally {
      setCreating(false)
    }
  }

  const handleDelete = async (user: UserDto) => {
    if (!confirm(`Удалить пользователя «${user.username}»?`)) return
    try {
      await adminApi.deleteUser(user.id)
      fetchUsers()
    } catch {
      showError('Ошибка удаления')
    }
  }

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.3 }}
      className="mx-auto max-w-2xl"
    >
      <div className="mb-6 flex items-center justify-between">
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">Управление пользователями</h1>
        <Button onClick={() => setShowForm((v) => !v)}>
          {showForm ? 'Отмена' : '+ Новый пользователь'}
        </Button>
      </div>

      <AnimatePresence>
        {showForm && (
          <motion.div
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: 'auto' }}
            exit={{ opacity: 0, height: 0 }}
            className="mb-6 overflow-hidden"
          >
            <Card>
              <CardHeader>Новый пользователь</CardHeader>
              <div className="mt-4 space-y-3">
                <Input
                  label="Логин"
                  value={newUsername}
                  onChange={(e) => setNewUsername(e.target.value)}
                  placeholder="username"
                />
                <Input
                  label="Пароль"
                  type="password"
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  placeholder="password"
                />
                <div>
                  <label className="mb-1 block text-sm font-medium text-[var(--color-text-secondary)]">Роль</label>
                  <select
                    value={newRole}
                    onChange={(e) => setNewRole(e.target.value)}
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-input-bg)] px-3 py-2 text-sm text-[var(--color-text-primary)] focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500 transition-colors duration-200"
                  >
                    {ROLES.map((r) => (
                      <option key={r} value={r}>
                        {ROLE_LABELS[r]} ({r})
                      </option>
                    ))}
                  </select>
                </div>
                <Button onClick={handleCreate} disabled={creating}>
                  {creating ? 'Создание...' : 'Создать'}
                </Button>
              </div>
            </Card>
          </motion.div>
        )}
      </AnimatePresence>

      <Card>
        <CardHeader>Пользователи</CardHeader>
        <div className="mt-4">
          {loading ? (
            <div className="space-y-3">
              {[1, 2, 3].map((i) => (
                <div key={i} className="skeleton h-12 rounded-lg" />
              ))}
            </div>
          ) : users.length === 0 ? (
            <p className="py-4 text-center text-sm text-[var(--color-text-muted)]">Нет пользователей</p>
          ) : (
            <div className="divide-y divide-[var(--color-border)]">
              <AnimatePresence>
                {users.map((user) => (
                  <motion.div
                    key={user.id}
                    initial={{ opacity: 0, y: 8 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, x: -20 }}
                    className="flex items-center justify-between gap-3 py-3"
                  >
                    <div className="min-w-0 flex-1">
                      <div className="flex items-center gap-2">
                        <span className="font-medium text-[var(--color-text-primary)]">{user.username}</span>
                        <span className="inline-block rounded-full bg-blue-100 px-2 py-0.5 text-xs font-medium text-blue-700 dark:bg-blue-900/40 dark:text-blue-300">
                          {ROLE_LABELS[user.role] ?? user.role}
                        </span>
                      </div>
                      <p className="mt-0.5 text-xs text-[var(--color-text-muted)]">
                        ID: {user.id} · {user.email}
                      </p>
                    </div>
                    <Button
                      variant="ghost"
                      className="!py-1 text-xs text-red-500 hover:text-red-600"
                      onClick={() => handleDelete(user)}
                    >
                      Удалить
                    </Button>
                  </motion.div>
                ))}
              </AnimatePresence>
            </div>
          )}
        </div>
      </Card>
    </motion.div>
  )
}
