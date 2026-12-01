import { useEffect, useState, type ReactNode } from 'react'
import { getCurrentUser, login, logout, type User } from '../services/authService'
import { AuthContext } from './AuthContext'

function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(true)

  // On first load, ask the API whether a session cookie already exists.
  useEffect(() => {
    getCurrentUser()
      .then(setUser)
      .finally(() => setLoading(false))
  }, [])

  async function signIn(email: string, password: string) {
    setUser(await login(email, password))
  }

  async function signOut() {
    await logout()
    setUser(null)
  }

  return <AuthContext value={{ user, loading, signIn, signOut }}>{children}</AuthContext>
}

export default AuthProvider
