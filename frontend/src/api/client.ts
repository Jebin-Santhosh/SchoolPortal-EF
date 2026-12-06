import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios'
import { tokenStore } from '../auth/tokenStore'
import type { TokenResponse } from '../types'

export const api = axios.create({ baseURL: '/api' })

let refreshing: Promise<TokenResponse> | null = null
let onSessionEnd: () => void = () => {}

export const setSessionEndHandler = (f: () => void) => {
  onSessionEnd = f
}

export function refreshAccessToken() {
  refreshing ??= axios
    .post<TokenResponse>('/api/auth/refresh')
    .then(r => {
      tokenStore.set(r.data.accessToken)
      return r.data
    })
    .finally(() => {
      refreshing = null
    })
  return refreshing
}

const skip = ['/auth/login', '/auth/register', '/auth/refresh', '/auth/logout']

api.interceptors.request.use(c => {
  const t = tokenStore.get()
  if (t) c.headers.Authorization = `Bearer ${t}`
  return c
})

api.interceptors.response.use(
  r => r,
  async (e: AxiosError) => {
    const cfg = e.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined
    if (!cfg || e.response?.status !== 401 || cfg._retry || skip.some(p => cfg.url?.includes(p))) throw e
    cfg._retry = true
    try {
      const t = await refreshAccessToken()
      cfg.headers.Authorization = `Bearer ${t.accessToken}`
      return api(cfg)
    } catch {
      tokenStore.clear()
      onSessionEnd()
      throw e
    }
  }
)
