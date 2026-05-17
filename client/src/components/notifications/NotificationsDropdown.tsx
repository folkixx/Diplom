import { useState, useEffect, useRef } from 'react'
import { Link } from 'react-router-dom'
import { motion, AnimatePresence } from 'framer-motion'
import { notificationsApi } from '../../api/notifications.api'
import { extractData } from '../../api/utils'
import { useNotificationRealtime } from '../../contexts/SignalRContext'
import type { NotificationDto } from '../../api/types'

export function NotificationsDropdown() {
  const [list, setList] = useState<NotificationDto[]>([])
  const [loading, setLoading] = useState(false)
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  const fetchList = () => {
    setLoading(true)
    notificationsApi
      .getMy()
      .then(({ data }) => {
        const list = extractData<NotificationDto[]>(data)
        if (list && Array.isArray(list)) setList(list)
      })
      .finally(() => setLoading(false))
  }

  useEffect(() => {
    fetchList()
  }, [])

  useNotificationRealtime((notification) => {
    setList((prev) => [notification, ...prev])
  })

  useEffect(() => {
    if (!open) return
    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [open])

  const handleMarkAsRead = async (id: number) => {
    try {
      await notificationsApi.markAsRead(id)
      setList((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)))
    } catch {
      // ignore
    }
  }

  const unreadCount = list.filter((n) => !n.isRead).length

  return (
    <div className="relative" ref={containerRef}>
      <button
        type="button"
        onClick={() => {
          setOpen((o) => !o)
          if (!open) fetchList()
        }}
        className="relative rounded-lg p-2 text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-hover)] hover:text-[var(--color-text-primary)] transition-colors"
        aria-label="Уведомления"
      >
        <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
          <path strokeLinecap="round" strokeLinejoin="round" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
        </svg>
        <AnimatePresence>
          {unreadCount > 0 && (
            <motion.span
              initial={{ scale: 0 }}
              animate={{ scale: 1 }}
              exit={{ scale: 0 }}
              transition={{ type: 'spring', stiffness: 500, damping: 25 }}
              className="absolute -right-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-red-500 px-1 text-xs text-white"
            >
              {unreadCount > 99 ? '99+' : unreadCount}
            </motion.span>
          )}
        </AnimatePresence>
      </button>

      <AnimatePresence>
        {open && (
          <motion.div
            initial={{ opacity: 0, scale: 0.95, y: -4 }}
            animate={{ opacity: 1, scale: 1, y: 0 }}
            exit={{ opacity: 0, scale: 0.95, y: -4 }}
            transition={{ duration: 0.15 }}
            className="absolute right-0 top-full z-50 mt-1 w-80 rounded-xl border border-[var(--color-card-border)] bg-[var(--color-card-bg)] shadow-lg"
          >
            <div className="border-b border-[var(--color-border)] px-3 py-2 font-medium text-[var(--color-text-primary)]">
              Уведомления
            </div>
            <div className="max-h-96 overflow-y-auto">
              {loading && list.length === 0 ? (
                <div className="space-y-2 p-3">
                  {[1, 2, 3].map((i) => (
                    <div key={i} className="skeleton h-12 rounded-lg" />
                  ))}
                </div>
              ) : list.length === 0 ? (
                <div className="p-6 text-center">
                  <svg className="mx-auto mb-2 h-8 w-8 text-[var(--color-text-muted)]" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={1.5}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
                  </svg>
                  <p className="text-sm text-[var(--color-text-muted)]">Нет уведомлений</p>
                </div>
              ) : (
                <ul className="divide-y divide-[var(--color-border-light)]">
                  <AnimatePresence>
                    {list.map((n) => (
                      <motion.li
                        key={n.id}
                        initial={{ opacity: 0, x: -10 }}
                        animate={{ opacity: 1, x: 0 }}
                        exit={{ opacity: 0, x: 10 }}
                        className={`px-3 py-2 text-sm transition-colors ${n.isRead ? 'bg-transparent' : 'bg-blue-50/50 dark:bg-blue-900/10'}`}
                      >
                        <div className="flex items-start justify-between gap-2">
                          <Link
                            to={`/projects/${n.projectId}`}
                            className="min-w-0 flex-1 text-[var(--color-text-primary)] hover:underline"
                            onClick={() => {
                              setOpen(false)
                              handleMarkAsRead(n.id)
                            }}
                          >
                            {n.message}
                          </Link>
                          {!n.isRead && (
                            <button
                              type="button"
                              onClick={(e) => {
                                e.preventDefault()
                                handleMarkAsRead(n.id)
                              }}
                              className="shrink-0 rounded px-1.5 py-0.5 text-xs text-blue-500 hover:bg-blue-100 dark:hover:bg-blue-900/30 transition-colors"
                            >
                              Прочитано
                            </button>
                          )}
                        </div>
                        <div className="mt-0.5 text-xs text-[var(--color-text-muted)]">
                          {new Date(n.createdAt).toLocaleString()}
                        </div>
                      </motion.li>
                    ))}
                  </AnimatePresence>
                </ul>
              )}
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  )
}
