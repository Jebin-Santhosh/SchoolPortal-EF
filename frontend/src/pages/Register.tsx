import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import { messageFor } from '../api/errors'
import type { RegisterRequest } from '../types'

export default function Register() {
  const nav = useNavigate()
  const [form, setForm] = useState<RegisterRequest>({ fullName: '', dateOfBirth: '', designation: 'Student', email: '', password: '' })
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [loading, setLoading] = useState(false)

  const set = <K extends keyof RegisterRequest>(k: K, v: RegisterRequest[K]) => setForm(f => ({ ...f, [k]: v }))

  async function submit(e: FormEvent) {
    e.preventDefault()
    setError('')
    setLoading(true)
    try {
      const r = await api.post<{ userId: number; message: string }>('/auth/register', form)
      setSuccess(r.data.message)
      setTimeout(() => nav('/login'), form.designation === 'Teacher' ? 3500 : 1200)
    } catch (err) {
      setError(messageFor(err, 'Registration failed'))
      setLoading(false)
    }
  }

  return (
    <div className="page">
      <form className="card" onSubmit={submit}>
        <h1>Create account</h1>
        <p className="sub">Register as a Teacher or Student</p>
        {error && <div className="error" role="alert">{error}</div>}
        {success && <div className="success" role="status">{success}</div>}
        <div className="field">
          <label htmlFor="fullName">Full name</label>
          <input id="fullName" value={form.fullName} onChange={e => set('fullName', e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="dob">Date of birth</label>
          <input id="dob" type="date" value={form.dateOfBirth} onChange={e => set('dateOfBirth', e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="designation">Designation</label>
          <select id="designation" value={form.designation} onChange={e => set('designation', e.target.value as RegisterRequest['designation'])}>
            <option value="Student">Student</option>
            <option value="Teacher">Teacher</option>
          </select>
        </div>
        <div className="field">
          <label htmlFor="email">Email</label>
          <input id="email" type="email" value={form.email} onChange={e => set('email', e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="password">Password (min 6 characters)</label>
          <input id="password" type="password" value={form.password} onChange={e => set('password', e.target.value)} required minLength={6} />
        </div>
        <button className="btn" type="submit" disabled={loading}>{loading ? 'Creating…' : 'Register'}</button>
        <div className="switch">Already registered? <Link to="/login">Sign in</Link></div>
      </form>
    </div>
  )
}
