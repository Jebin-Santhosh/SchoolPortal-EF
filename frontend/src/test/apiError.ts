import { AxiosError, AxiosHeaders } from 'axios'

export const apiError = (status: number, data: string = '') =>
  new AxiosError('Request failed', String(status), undefined, undefined, {
    status,
    data,
    statusText: '',
    headers: {},
    config: { headers: new AxiosHeaders() }
  })
