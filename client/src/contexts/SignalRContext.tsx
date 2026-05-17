import { createContext, useContext, useEffect, useRef, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import { useAuth } from './AuthContext'
import type { TaskDto, TaskCommentDto, NotificationDto, ProjectChatMessageDto, BoardColumnDto } from '../api/types'

const HUB_URL = '/hubs/project'

export interface ProjectHubCallbacks {
  onTaskCreated?: (task: TaskDto) => void
  onTaskMoved?: (task: TaskDto) => void
  onCommentAdded?: (taskId: number, comment: TaskCommentDto) => void
  onChatMessage?: (message: ProjectChatMessageDto) => void
  onColumnCreated?: (column: BoardColumnDto) => void
}

interface SignalRContextValue {
  connectionState: signalR.HubConnectionState
  connection: signalR.HubConnection | null
}

const SignalRContext = createContext<SignalRContextValue | null>(null)

export function SignalRProvider({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth()
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null)
  const [connectionState, setConnectionState] = useState<signalR.HubConnectionState>(signalR.HubConnectionState.Disconnected)

  useEffect(() => {
    if (!isAuthenticated) {
      if (connection) {
        connection.stop().catch(() => {})
        setConnection(null)
        setConnectionState(signalR.HubConnectionState.Disconnected)
      }
      return
    }
    const token = localStorage.getItem('accessToken')
    if (!token) return
    const conn = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => Promise.resolve(token),
      })
      .withAutomaticReconnect()
      .build()
    setConnection(conn)
    conn.start()
      .then(() => setConnectionState(conn.state))
      .catch(() => setConnectionState(conn.state))
    conn.onclose(() => setConnectionState(conn.state))
    conn.onreconnected(() => setConnectionState(conn.state))
    return () => {
      conn.stop().catch(() => {})
      setConnection(null)
      setConnectionState(signalR.HubConnectionState.Disconnected)
    }
  }, [isAuthenticated])

  const value: SignalRContextValue = {
    connectionState,
    connection,
  }
  return (
    <SignalRContext.Provider value={value}>
      {children}
    </SignalRContext.Provider>
  )
}

export function useSignalR() {
  const ctx = useContext(SignalRContext)
  if (!ctx) throw new Error('useSignalR must be used within SignalRProvider')
  return ctx
}

export function useProjectHub(
  projectId: number | null,
  callbacks: ProjectHubCallbacks
) {
  const { connection, connectionState } = useSignalR()
  const callbacksRef = useRef(callbacks)
  callbacksRef.current = callbacks
  const joinedRef = useRef<number | null>(null)

  useEffect(() => {
    if (!connection || projectId == null || connectionState !== signalR.HubConnectionState.Connected) return
    if (joinedRef.current !== null && joinedRef.current !== projectId) {
      connection.invoke('LeaveProject', joinedRef.current).catch(() => {})
      joinedRef.current = null
    }
    connection.invoke('JoinProject', projectId).then(() => {
      joinedRef.current = projectId
    }).catch(() => {})

    const onTaskCreated = (task: TaskDto) => callbacksRef.current.onTaskCreated?.(task)
    const onTaskMoved = (task: TaskDto) => callbacksRef.current.onTaskMoved?.(task)
    const onCommentAdded = (taskId: number, comment: TaskCommentDto) =>
      callbacksRef.current.onCommentAdded?.(taskId, comment)

    const onChatMessage = (message: ProjectChatMessageDto) => callbacksRef.current.onChatMessage?.(message)
    const onColumnCreated = (column: BoardColumnDto) => callbacksRef.current.onColumnCreated?.(column)

    connection.on('TaskCreated', onTaskCreated)
    connection.on('TaskMoved', onTaskMoved)
    connection.on('CommentAdded', onCommentAdded)
    connection.on('ChatMessage', onChatMessage)
    connection.on('ColumnCreated', onColumnCreated)

    return () => {
      connection.off('TaskCreated', onTaskCreated)
      connection.off('TaskMoved', onTaskMoved)
      connection.off('CommentAdded', onCommentAdded)
      connection.off('ChatMessage', onChatMessage)
      connection.off('ColumnCreated', onColumnCreated)
      if (joinedRef.current === projectId) {
        connection.invoke('LeaveProject', projectId).catch(() => {})
        joinedRef.current = null
      }
    }
  }, [connection, connectionState, projectId])
}

export function useNotificationRealtime(callback: (notification: NotificationDto) => void) {
  const { connection } = useSignalR()
  const cbRef = useRef(callback)
  cbRef.current = callback
  useEffect(() => {
    if (!connection) return
    const handler = (n: NotificationDto) => cbRef.current(n)
    connection.on('Notification', handler)
    return () => connection.off('Notification', handler)
  }, [connection])
}
