import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { messageFor } from '../api/errors'
import { marksService } from '../services/marksService'
import { formatDateTime } from '../format'
import TopBar from '../components/TopBar'
import type { Mark, MarkForm, StudentOption, Subject } from '../types'

const blank: MarkForm = { studentId: 0, subjectId: 0, score: 0 }

export default function Marks() {
  const { user } = useAuth()
  const isTeacher = user?.designation === 'Teacher'
  const isAdmin = user?.designation === 'Admin'

  const [marks, setMarks] = useState<Mark[]>([])
  const [students, setStudents] = useState<StudentOption[]>([])
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [form, setForm] = useState<MarkForm>(blank)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [showForm, setShowForm] = useState(false)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const load = useCallback(async () => {
    try {
      setMarks(await marksService.getAll())
    } catch {
      setError('Could not load marks')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  useEffect(() => {
    if (!isTeacher) return
    Promise.all([marksService.getStudents(), marksService.getSubjects()])
      .then(([s, sub]) => {
        setStudents(s)
        setSubjects(sub)
      })
      .catch(() => setError('Could not load students or subjects'))
  }, [isTeacher])

  const valid = form.studentId > 0 && form.subjectId > 0 && form.score >= 0 && form.score <= 100

  function openAdd() {
    setForm(blank)
    setEditingId(null)
    setShowForm(true)
    setError('')
    setMessage('')
  }

  function openEdit(m: Mark) {
    setForm({ studentId: m.studentId, subjectId: m.subjectId, score: m.score })
    setEditingId(m.markId)
    setShowForm(true)
    setError('')
    setMessage('')
  }

  function cancel() {
    setShowForm(false)
    setEditingId(null)
  }

  async function save(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setError('')
    try {
      if (editingId) await marksService.update(editingId, form)
      else await marksService.add(form)
      setMessage(editingId ? 'Mark updated' : 'Mark added')
      cancel()
      await load()
    } catch (err) {
      setError(messageFor(err, 'Save failed'))
    } finally {
      setSaving(false)
    }
  }

  async function remove(m: Mark) {
    if (!window.confirm(`Delete ${m.subjectName} mark for ${m.studentName}?`)) return
    setError('')
    setMessage('')
    try {
      await marksService.remove(m.markId)
      setMessage('Mark deleted')
      await load()
    } catch (err) {
      setError(messageFor(err, 'Delete failed'))
    }
  }

  return (
    <div className="container">
      <TopBar title="Student Marks">
        {isAdmin && <Link className="btn btn-sm btn-outline" to="/admin">Approvals</Link>}
      </TopBar>

      {message && <div className="success" role="status">{message}</div>}
      {error && !showForm && <div className="error" role="alert">{error}</div>}

      {isTeacher ? (
        showForm ? (
          <form className="panel" onSubmit={save}>
            <h2>{editingId ? 'Edit mark' : 'Add mark'}</h2>
            {error && <div className="error" role="alert">{error}</div>}
            <div className="row">
              <div className="field">
                <label htmlFor="student">Student</label>
                <select id="student" value={form.studentId} onChange={e => setForm({ ...form, studentId: Number(e.target.value) })}>
                  <option value={0} disabled>Select student</option>
                  {students.map(s => <option key={s.userId} value={s.userId}>{s.fullName}</option>)}
                </select>
              </div>
              <div className="field">
                <label htmlFor="subject">Subject</label>
                <select id="subject" value={form.subjectId} onChange={e => setForm({ ...form, subjectId: Number(e.target.value) })}>
                  <option value={0} disabled>Select subject</option>
                  {subjects.map(s => <option key={s.subjectId} value={s.subjectId}>{s.subjectName}</option>)}
                </select>
              </div>
              <div className="field">
                <label htmlFor="score">Score (0–100)</label>
                <input id="score" type="number" min={0} max={100} value={form.score} onChange={e => setForm({ ...form, score: Number(e.target.value) })} />
              </div>
            </div>
            <div className="actions">
              <button className="btn btn-sm" type="submit" disabled={saving || !valid}>{saving ? 'Saving…' : 'Save'}</button>
              <button className="btn btn-sm btn-outline" type="button" onClick={cancel}>Cancel</button>
            </div>
          </form>
        ) : (
          <button className="btn btn-sm add-btn" onClick={openAdd}>+ Add mark</button>
        )
      ) : (
        <p className="readonly-note">You have read-only access to marks.</p>
      )}

      <div className="panel">
        {loading ? (
          <p className="empty">Loading…</p>
        ) : marks.length === 0 ? (
          <p className="empty">No marks yet.</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Student</th>
                <th>Subject</th>
                <th>Score</th>
                <th>Last updated</th>
                {isTeacher && <th></th>}
              </tr>
            </thead>
            <tbody>
              {marks.map(m => (
                <tr key={m.markId}>
                  <td>{m.studentName}</td>
                  <td>{m.subjectName}</td>
                  <td>{m.score}</td>
                  <td>{formatDateTime(m.updatedAt)}</td>
                  {isTeacher && (
                    <td className="row-actions">
                      <button className="btn btn-sm btn-outline edit-btn" onClick={() => openEdit(m)}>Edit</button>
                      <button className="btn btn-sm btn-danger delete-btn" onClick={() => remove(m)}>Delete</button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  )
}