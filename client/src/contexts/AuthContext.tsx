import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { authApi } from '../api/auth.api'
import type { AuthResponse } from '../api/types'
import { useToast } from './ToastContext'

/** Извлекает сообщение об ошибке из тела ответа API (data или data.error). */
function extractMessageFromData(data: unknown): string | null {
  if (!data || typeof data !== 'object') return null
  const d = data as Record<string, unknown>
  const err = d.error as Record<string, unknown> | null | undefined
  const msg =
    (err?.message as string) ??
    (err?.Message as string) ??
    (typeof d.message === 'string' ? d.message : null) ??
    (typeof d.error === 'string' ? d.error : null)
  return msg && typeof msg === 'string' ? String(msg).trim() || null : null
}

/** Извлекает подробное сообщение об ошибке из ответа API или axios. */
function getAuthErrorMessage(e: unknown): string {
  const err = e as {
    response?: { data?: unknown; status?: number }
    message?: string
  }
  const data = err?.response?.data
  const status = err?.response?.status

  const extracted = extractMessageFromData(data)
  if (extracted) return extracted
  if (typeof data === 'string' && data.trim()) return data.trim()

  if (!err?.response) {
    const axiosMsg = err?.message ?? ''
    if (axiosMsg.includes('Network') || axiosMsg.includes('Failed to fetch'))
      return 'Нет связи с сервером. Запустите API: cd src/Diplom.API && dotnet run'
    return `Нет связи с сервером: ${axiosMsg || 'проверьте, что API запущен'}`
  }

  switch (status) {
    case 401:
      return 'Неверный логин или пароль'
    case 403:
      return 'Доступ запрещён'
    case 404:
      return 'Сервис не найден (404)'
    case 500:
      return 'Ошибка сервера (500). Проверьте логи API'
    default:
      return `Ошибка ${status ?? 'сети'}: ${err?.message ?? 'вход не удался'}`
  }
}

const ACCESS_KEY = 'accessToken'
const REFRESH_KEY = 'refreshToken'

export type AppRole = 'Admin' | 'Boss' | 'HeadDep' | 'Worker' | null

function parseRoleFromToken(token: string | null): AppRole {
  if (!token) return null
  try {
    const payload = JSON.parse(atob(token.split('.')[1]))
    const role =
      payload.role ??
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ??
      null
    if (role === 'Admin' || role === 'Boss' || role === 'HeadDep' || role === 'Worker') return role
    return null
  } catch {
    return null
  }
}

function parseUsernameFromToken(token: string | null): string | null {
  if (!token) return null
  try {
    const payload = JSON.parse(atob(token.split('.')[1]))
    return (
      payload.unique_name ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ??
      null
    )
  } catch {
    return null
  }
}

interface AuthState {
  isAuthenticated: boolean
  isLoading: boolean
  error: string | null
  role: AppRole
  username: string | null
}

interface AuthContextValue extends AuthState {
  login: (username: string, password: string) => Promise<boolean>
  logout: () => void
  clearError: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const { showError: showToast } = useToast()
  const [isAuthenticated, setIsAuthenticated] = useState(() => !!localStorage.getItem(ACCESS_KEY))
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [role, setRole] = useState<AppRole>(() => parseRoleFromToken(localStorage.getItem(ACCESS_KEY)))
  const [username, setUsername] = useState<string | null>(() => parseUsernameFromToken(localStorage.getItem(ACCESS_KEY)))

  const setErrorAndToast = useCallback(
    (msg: string) => {
      setError(msg)
      showToast(msg)
    },
    [showToast]
  )

  const persistTokens = useCallback((res: AuthResponse) => {
    localStorage.setItem(ACCESS_KEY, res.accessToken)
    localStorage.setItem(REFRESH_KEY, res.refreshToken)
    setIsAuthenticated(true)
    setRole(parseRoleFromToken(res.accessToken))
    setUsername(parseUsernameFromToken(res.accessToken))
  }, [])

  /** Нормализует ответ API в AuthResponse (поддержка обёртки ApiResult и прямого ответа). */
  const toAuthResponse = useCallback((data: unknown): AuthResponse | null => {
    if (!data || typeof data !== 'object') return null
    const d = data as Record<string, unknown>
    const inner = (d.data ?? d) as Record<string, unknown>
    const tok = (inner.accessToken ?? inner.AccessToken) as string | undefined
    const ref = (inner.refreshToken ?? inner.RefreshToken) as string | undefined
    const exp = inner.accessTokenExpiresAt ?? inner.AccessTokenExpiresAt
    if (tok && ref) {
      return {
        accessToken: tok,
        refreshToken: ref,
        accessTokenExpiresAt: exp != null ? String(exp) : new Date(Date.now() + 15 * 60 * 1000).toISOString(),
      }
    }
    return null
  }, [])

  const login = useCallback(
    async (username: string, password: string) => {
      setError(null)
      try {
        const { data } = await authApi.login({ username, password })
        const auth = toAuthResponse(data)
        if (auth) {
          persistTokens(auth)
          return true
        }
        setErrorAndToast(extractMessageFromData(data) ?? getAuthErrorMessage({ response: { data } }))
        return false
      } catch (e: unknown) {
        setErrorAndToast(getAuthErrorMessage(e))
        return false
      }
    },
    [persistTokens, setErrorAndToast, toAuthResponse]
  )

  const logout = useCallback(() => {
    localStorage.removeItem(ACCESS_KEY)
    localStorage.removeItem(REFRESH_KEY)
    setIsAuthenticated(false)
    setRole(null)
    setUsername(null)
  }, [])

  useEffect(() => {
    const handleLogout = () => logout()
    window.addEventListener('auth:logout', handleLogout)
    return () => window.removeEventListener('auth:logout', handleLogout)
  }, [logout])

  useEffect(() => {
    setIsLoading(false)
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      isAuthenticated,
      isLoading,
      error,
      role,
      username,
      login,
      logout,
      clearError: () => setError(null),
    }),
    [isAuthenticated, isLoading, error, role, username, login, logout]
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
