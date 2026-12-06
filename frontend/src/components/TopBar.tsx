import type { ReactNode } from 'react'
import { useAuth } from '../auth/AuthContext'

export default function TopBar({ title, children }: { title: string; children?: ReactNode }) {
  const { user, logout } = useAuth()
  const badge =
    user?.designation === 'Teacher' ? 'badge badge-teacher' : user?.designation === 'Admin' ? 'badge badge-admin' : 'badge'

  return (
    <header className="topbar">
      <div>
        <h1>{title}</h1>
        <p className="sub">
          {user?.fullName} · <span className={badge}>{user?.designation}</span>
        </p>
      </div>
      <div className="topbar-actions">
        {children}
        <button className="btn btn-sm btn-outline" onClick={() => logout()}>Log out</button>
      </div>
    </header>
  )
}