import { csrfHeader } from './csrfHeader'

export type User = {
  id: number
  fullName: string
  email: string
  role: 'Requester' | 'Admin'
}

export async function login(email: string, password: string): Promise<User> {
  const response = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...csrfHeader },
    body: JSON.stringify({ email, password }),
  })

  if (response.status === 401) throw new Error('Invalid email or password.')
  if (response.status === 429) throw new Error('Too many sign-in attempts. Wait a minute and try again.')
  if (!response.ok) throw new Error('Something went wrong. Please try again.')

  return response.json()
}

export async function logout(): Promise<void> {
  await fetch('/api/auth/logout', { method: 'POST', headers: csrfHeader })
}

// Returns the signed-in user, or null if there is no valid session.
export async function getCurrentUser(): Promise<User | null> {
  const response = await fetch('/api/auth/me')
  return response.ok ? response.json() : null
}
