import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import { api, refreshAccessToken, setSessionEndHandler } from '../api/client'
import { tokenStore } from './tokenStore'
import type { AuthUser, TokenResponse } from '../types'

interface AuthState {
  user: AuthUser | null
  ready: boolean
  login: (email: string, password: string) => Promise<AuthUser>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [ready, setReady] = useState(false)

  useEffect(() => {
    setSessionEndHandler(() => setUser(null))
    const restore = tokenStore.get()
      ? api.get<AuthUser>('/auth/me').then(r => r.data)
      : refreshAccessToken().then(r => r.user)
    restore
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setReady(true))
  }, [])

  const login = async (email: string, password: string) => {
    const r = await api.post<TokenResponse>('/auth/login', { email, password })
    tokenStore.set(r.data.accessToken)
    setUser(r.data.user)
    return r.data.user
  }

  const logout = async () => {
    try {
      await api.post('/auth/logout')
    } finally {
      tokenStore.clear()
      setUser(null)
    }
  }

  return <AuthContext.Provider value={{ user, ready, login, logout }}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const c = useContext(AuthContext)
  if (!c) throw new Error('useAuth must be used inside AuthProvider')
  return c
}
