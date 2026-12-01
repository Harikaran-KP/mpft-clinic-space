import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { admin, renderWithApp, requester } from '../test/renderWithApp'
import Layout from './Layout'

describe('Layout header', () => {
  it("shows an administrator's role next to their name", () => {
    renderWithApp(<Layout />, { user: admin })

    expect(screen.getByText('Pat Jones (Administrator)')).toBeInTheDocument()
  })

  it("shows a requester's name without a role", () => {
    renderWithApp(<Layout />, { user: requester })

    expect(screen.getByText('Riley Green')).toBeInTheDocument()
    expect(screen.queryByText(/Administrator/)).not.toBeInTheDocument()
  })

  it('shows no name, tabs or Sign out when nobody is signed in', () => {
    renderWithApp(<Layout />, { user: null })

    expect(screen.getByText('MPFT Clinic Space')).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Sign out' })).not.toBeInTheDocument()
  })

  it('gives a requester the My requests and New request tabs, and no audit tab', () => {
    renderWithApp(<Layout />, { user: requester })

    const tabs = screen.getByRole('navigation', { name: 'Main' })
    expect(tabs).toHaveTextContent('My requests')
    expect(tabs).toHaveTextContent('New request')
    expect(tabs).not.toHaveTextContent('Audit trail')
  })

  it('gives an administrator the All requests and Audit trail tabs, and no New request tab', () => {
    renderWithApp(<Layout />, { user: admin })

    const tabs = screen.getByRole('navigation', { name: 'Main' })
    expect(tabs).toHaveTextContent('All requests')
    expect(tabs).toHaveTextContent('Audit trail')
    expect(tabs).not.toHaveTextContent('New request')
  })
})
