import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import type { User } from '../services/authService'

type Props = { role?: User['role'] }

// Wraps routes that need a signed-in user, and optionally a specific role.
function RequireAuth({ role }: Props) {
  const { user, loading } = useAuth()

  if (loading) return <p role="status">Loading…</p>
  if (!user) return <Navigate to="/login" replace />
  if (role && user.role !== role) return <Navigate to="/requests" replace />

  return <Outlet />
}

export default RequireAuth
