import { api } from '../api/client'
import type { PendingTeacher } from '../types'

export const adminService = {
  getPending: () => api.get<PendingTeacher[]>('/admin/pending-teachers').then(r => r.data),
  approve: (id: number) => api.put(`/admin/teachers/${id}/approve`).then(() => undefined),
  reject: (id: number) => api.put(`/admin/teachers/${id}/reject`).then(() => undefined)
}