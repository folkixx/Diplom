import { useState, useEffect, useRef } from 'react'
import { motion, AnimatePresence } from 'framer-motion'
import { Button } from '../ui/Button'
import { chatApi } from '../../api/chat.api'
import { extractData, isSuccessResponse } from '../../api/utils'
import type { ProjectChatMessageDto } from '../../api/types'

interface ProjectChatPanelProps {
  projectId: number
  incomingMessage?: ProjectChatMessageDto | null
  className?: string
}

export function ProjectChatPanel({ projectId, incomingMessage, className = '' }: ProjectChatPanelProps) {
  const [messages, setMessages] = useState<ProjectChatMessageDto[]>([])
  const [loading, setLoading] = useState(true)
  const [input, setInput] = useState('')
  const [sending, setSending] = useState(false)
  const listRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    chatApi
      .getMessages(projectId)
      .then(({ data }) => {
        let list = extractData<ProjectChatMessageDto[]>(data)
        if (!list && Array.isArray(data)) list = data as ProjectChatMessageDto[]
        if (!list && data && typeof data === 'object') {
          const d = data as unknown as Record<string, unknown>
          const inner = d.data ?? d.Data ?? d.value ?? d.Value
          if (Array.isArray(inner)) list = inner as ProjectChatMessageDto[]
        }
        if (!cancelled && list && Array.isArray(list)) setMessages(list)
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [projectId])

  useEffect(() => {
    if (incomingMessage && incomingMessage.projectId === projectId) {
      setMessages((prev) => {
        if (prev.some((m) => m.id === incomingMessage.id)) return prev
        return [...prev, incomingMessage]
      })
    }
  }, [incomingMessage, projectId])

  useEffect(() => {
    listRef.current?.scrollTo(0, listRef.current.scrollHeight)
  }, [messages])

  const handleSend = async (e: React.FormEvent) => {
    e.preventDefault()
    const content = input.trim()
    if (!content) return
    setSending(true)
    try {
      const { data } = await chatApi.sendMessage(projectId, { content })
      let msg = extractData<ProjectChatMessageDto>(data)
      if (!msg && isSuccessResponse(data)) {
        msg = null // will come via SignalR
      }
      if (!msg && data && typeof data === 'object') {
        const d = data as unknown as Record<string, unknown>
        const inner = (d.data ?? d.Data ?? data) as unknown as Record<string, unknown>
        if (inner?.id != null) msg = inner as unknown as ProjectChatMessageDto
      }
      if (msg) {
        setMessages((prev) => (prev.some((m) => m.id === msg!.id) ? prev : [...prev, msg!]))
      }
      setInput('')
    } finally {
      setSending(false)
    }
  }

  return (
    <div className={`flex flex-col rounded-xl border border-[var(--color-card-border)] bg-[var(--color-card-bg)] transition-colors duration-200 ${className}`}>
      <div className="border-b border-[var(--color-border)] px-3 py-2 font-medium text-[var(--color-text-primary)]">
        <div className="flex items-center gap-2">
          <svg className="h-4 w-4 text-[var(--color-text-muted)]" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
          </svg>
          Чат проекта
        </div>
      </div>
      <div
        ref={listRef}
        className="flex min-h-[200px] max-h-[320px] flex-1 flex-col overflow-y-auto p-2"
      >
        {loading ? (
          <div className="space-y-2 py-2">
            {[1, 2, 3].map((i) => (
              <div key={i} className="skeleton h-12 rounded-lg" />
            ))}
          </div>
        ) : messages.length === 0 ? (
          <div className="flex flex-1 items-center justify-center">
            <p className="text-sm text-[var(--color-text-muted)]">Нет сообщений</p>
          </div>
        ) : (
          <ul className="space-y-2">
            <AnimatePresence>
              {messages.map((m) => (
                <motion.li
                  key={m.id}
                  initial={{ opacity: 0, y: 10, x: -5 }}
                  animate={{ opacity: 1, y: 0, x: 0 }}
                  exit={{ opacity: 0 }}
                  transition={{ duration: 0.2 }}
                  className="rounded-lg bg-[var(--color-surface-alt)] px-3 py-2 text-sm"
                >
                  <div className="flex items-baseline gap-2">
                    <span className="font-medium text-[var(--color-text-primary)]">{m.userEmail}</span>
                    <span className="text-xs text-[var(--color-text-muted)]">
                      {new Date(m.createdAt).toLocaleString()}
                    </span>
                  </div>
                  <p className="mt-0.5 whitespace-pre-wrap text-[var(--color-text-secondary)]">{m.content}</p>
                </motion.li>
              ))}
            </AnimatePresence>
          </ul>
        )}
      </div>
      <form onSubmit={handleSend} className="flex gap-2 border-t border-[var(--color-border)] p-2">
        <input
          type="text"
          value={input}
          onChange={(e) => setInput(e.target.value)}
          placeholder="Сообщение..."
          className="flex-1 rounded-lg border border-[var(--color-input-border)] bg-[var(--color-input-bg)] px-3 py-2 text-sm text-[var(--color-text-primary)] placeholder:text-[var(--color-text-muted)] transition-colors focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
          maxLength={2000}
        />
        <Button type="submit" disabled={sending || !input.trim()}>
          {sending ? '...' : 'Отправить'}
        </Button>
      </form>
    </div>
  )
}
