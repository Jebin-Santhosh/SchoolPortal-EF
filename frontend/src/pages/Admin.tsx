import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { adminService } from '../services/adminService'
import { formatDate, formatDateTime } from '../format'
import TopBar from '../components/TopBar'
import type { PendingTeacher } from '../types'

export default function Admin() {
  const [teachers, setTeachers] = useState<PendingTeacher[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const load = useCallback(async () => {
    try {
      setTeachers(await adminService.getPending())
    } catch {
      setError('Could not load pending teachers')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  async function decide(t: PendingTeacher, approve: boolean) {
    setError('')
    setMessage('')
    try {
      await (approve ? adminService.approve(t.userId) : adminService.reject(t.userId))
      setMessage(`${t.fullName} ${approve ? 'approved' : 'rejected'}`)
      await load()
    } catch {
      setError('Action failed')
    }
  }

  return (
    <div className="container">
      <TopBar title="Teacher Approvals">
        <Link className="btn btn-sm btn-outline" to="/marks">View marks</Link>
      </TopBar>

      {message && <div className="success" role="status">{message}</div>}
      {error && <div className="error" role="alert">{error}</div>}

      <div className="panel">
        {loading ? (
          <p className="empty">Loading…</p>
        ) : teachers.length === 0 ? (
          <p className="empty">No teachers are waiting for approval.</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Date of birth</th>
                <th>Registered</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {teachers.map(t => (
                <tr key={t.userId}>
                  <td>{t.fullName}</td>
                  <td>{t.email}</td>
                  <td>{formatDate(t.dateOfBirth)}</td>
                  <td>{formatDateTime(t.createdAt)}</td>
                  <td className="row-actions">
                    <button className="btn btn-sm btn-success approve-btn" onClick={() => decide(t, true)}>Approve</button>
                    <button className="btn btn-sm btn-danger reject-btn" onClick={() => decide(t, false)}>Reject</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  )
}