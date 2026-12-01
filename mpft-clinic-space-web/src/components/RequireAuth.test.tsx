import { screen } from '@testing-library/react'
import { Route, Routes } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { admin, renderWithApp, requester } from '../test/renderWithApp'
import RequireAuth from './RequireAuth'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<p>login page</p>} />
      <Route element={<RequireAuth />}>
        <Route path="/requests" element={<p>requests page</p>} />
      </Route>
      <Route element={<RequireAuth role="Admin" />}>
        <Route path="/audit" element={<p>audit page</p>} />
      </Route>
    </Routes>
  )
}

describe('RequireAuth', () => {
  it('sends someone who is not signed in to the login page', () => {
    renderWithApp(<App />, { user: null, route: '/requests' })

    expect(screen.getByText('login page')).toBeInTheDocument()
  })

  it('waits, and says so, while it checks for an existing session', () => {
    renderWithApp(<App />, { user: null, loading: true, route: '/requests' })

    expect(screen.getByRole('status')).toHaveTextContent('Loading…')
    expect(screen.queryByText('login page')).not.toBeInTheDocument()
  })

  it('lets any signed-in user into a page that needs no particular role', () => {
    renderWithApp(<App />, { user: requester, route: '/requests' })

    expect(screen.getByText('requests page')).toBeInTheDocument()
  })

  it('sends a requester away from an admin-only page', () => {
    renderWithApp(<App />, { user: requester, route: '/audit' })

    expect(screen.queryByText('audit page')).not.toBeInTheDocument()
    expect(screen.getByText('requests page')).toBeInTheDocument()
  })

  it('lets an admin into an admin-only page', () => {
    renderWithApp(<App />, { user: admin, route: '/audit' })

    expect(screen.getByText('audit page')).toBeInTheDocument()
  })
})
