import { api } from '../api/client'
import type { Mark, MarkForm, StudentOption, Subject } from '../types'

export const marksService = {
  getAll: () => api.get<Mark[]>('/marks').then(r => r.data),
  add: (f: MarkForm) => api.post<Mark>('/marks', f).then(r => r.data),
  update: (id: number, f: MarkForm) => api.put<Mark>(`/marks/${id}`, f).then(r => r.data),
  remove: (id: number) => api.delete(`/marks/${id}`).then(() => undefined),
  getSubjects: () => api.get<Subject[]>('/lookups/subjects').then(r => r.data),
  getStudents: () => api.get<StudentOption[]>('/lookups/students').then(r => r.data)
}