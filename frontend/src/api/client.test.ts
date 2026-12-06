import axios, { AxiosError, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'
import { api, setSessionEndHandler } from './client'
import { tokenStore } from '../auth/tokenStore'

const user = { userId: 3, fullName: 'Anitha', designation: 'Teacher' as const }

function respond(config: InternalAxiosRequestConfig, status: number, data: unknown): Promise<AxiosResponse> {
  const res = { data, status, statusText: '', headers: {}, config }
  return status < 400 ? Promise.resolve(res) : Promise.reject(new AxiosError('fail', String(status), config, undefined, res))
}

describe('api client', () => {
  let seen: string[]
  let post: jest.SpyInstance

  beforeEach(() => {
    sessionStorage.clear()
    seen = []
    api.defaults.adapter = config => {
      const auth = String(config.headers.Authorization ?? '')
      seen.push(auth)
      return respond(config, auth === 'Bearer new-token' ? 200 : 401, [{ markId: 1 }])
    }
    post = jest.spyOn(axios, 'post')
  })

  afterEach(() => post.mockRestore())

  it('sends the access token from sessionStorage as a Bearer header', async () => {
    tokenStore.set('new-token')

    const r = await api.get('/marks')

    expect(r.status).toBe(200)
    expect(seen).toEqual(['Bearer new-token'])
    expect(post).not.toHaveBeenCalled()
  })

  it('on 401 refreshes once, stores the new token and retries the request', async () => {
    tokenStore.set('expired-token')
    post.mockResolvedValue({ data: { accessToken: 'new-token', expiresAt: '', user } })

    const r = await api.get('/marks')

    expect(r.data).toEqual([{ markId: 1 }])
    expect(post).toHaveBeenCalledWith('/api/auth/refresh')
    expect(seen).toEqual(['Bearer expired-token', 'Bearer new-token'])
    expect(tokenStore.get()).toBe('new-token')
  })

  it('shares a single refresh between requests that fail at the same time', async () => {
    tokenStore.set('expired-token')
    post.mockResolvedValue({ data: { accessToken: 'new-token', expiresAt: '', user } })

    await Promise.all([api.get('/marks'), api.get('/lookups/subjects')])

    expect(post).toHaveBeenCalledTimes(1)
  })

  it('ends the session when the refresh itself fails', async () => {
    tokenStore.set('expired-token')
    post.mockRejectedValue(new Error('refresh failed'))
    const ended = jest.fn()
    setSessionEndHandler(ended)

    await expect(api.get('/marks')).rejects.toBeInstanceOf(AxiosError)

    expect(ended).toHaveBeenCalled()
    expect(tokenStore.get()).toBeNull()
  })

  it('never tries to refresh a failed login', async () => {
    await expect(api.post('/auth/login', {})).rejects.toBeInstanceOf(AxiosError)

    expect(post).not.toHaveBeenCalled()
  })
})
