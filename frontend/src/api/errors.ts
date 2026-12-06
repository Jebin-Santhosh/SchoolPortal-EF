import axios from 'axios'

export function messageFor(err: unknown, fallback = 'Cannot reach the server') {
  if (axios.isAxiosError(err) && err.response && typeof err.response.data === 'string' && err.response.data)
    return err.response.data
  return fallback
}
