import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'
import { AuthContext } from '../context/AuthContext'
import type { User } from '../services/authService'

export const requester: User = { id: 5, fullName: 'Riley Green', email: 'riley.green@example.nhs.uk', role: 'Requester' }
export const admin: User = { id: 1, fullName: 'Pat Jones', email: 'pat.jones@example.nhs.uk', role: 'Admin' }

type Options = { user?: User | null; loading?: boolean; route?: string; signIn?: () => Promise<void> }

// Draws a component with a router and a signed-in user (or none), like the real app does.
export function renderWithApp(ui: ReactElement, { user = null, loading = false, route = '/', signIn }: Options = {}) {
  const value = { user, loading, signIn: signIn ?? vi.fn(), signOut: vi.fn() }

  return render(
    <AuthContext value={value}>
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </AuthContext>,
  )
}
