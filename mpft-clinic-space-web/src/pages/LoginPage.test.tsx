import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { renderWithApp, requester } from '../test/renderWithApp'
import LoginPage from './LoginPage'

describe('LoginPage', () => {
  it('asks for both fields, and does not call the server, when the form is empty', async () => {
    const signIn = vi.fn()
    renderWithApp(<LoginPage />, { signIn })

    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    const summary = screen.getByRole('alert')
    expect(within(summary).getByText('Enter your email address')).toBeInTheDocument()
    expect(within(summary).getByText('Enter your password')).toBeInTheDocument()
    expect(signIn).not.toHaveBeenCalled()
  })

  it('puts the error summary above the heading', async () => {
    renderWithApp(<LoginPage />)

    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    const summary = screen.getByRole('alert')
    const heading = screen.getByRole('heading', { name: 'Sign in' })
    expect(summary.compareDocumentPosition(heading) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })

  it('shows "Signing in…" and disables the button while the server is answering', async () => {
    renderWithApp(<LoginPage />, { signIn: vi.fn().mockReturnValue(new Promise(() => {})) })

    await userEvent.type(screen.getByLabelText('Email address'), 'riley.green@example.nhs.uk')
    await userEvent.type(screen.getByLabelText('Password'), 'Password123!')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(screen.getByRole('button', { name: 'Signing in…' })).toBeDisabled()
  })

  // (The page also trims the email, but a browser's email field already strips spaces, so a test
  // cannot show the difference.)
  it('signs in with the email and the password as typed', async () => {
    const signIn = vi.fn().mockResolvedValue(undefined)
    renderWithApp(<LoginPage />, { signIn })

    await userEvent.type(screen.getByLabelText('Email address'), 'riley.green@example.nhs.uk')
    await userEvent.type(screen.getByLabelText('Password'), 'Password123!')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(signIn).toHaveBeenCalledWith('riley.green@example.nhs.uk', 'Password123!')
  })

  it('shows the message from the server when the sign-in is refused', async () => {
    const signIn = vi.fn().mockRejectedValue(new Error('Invalid email or password.'))
    renderWithApp(<LoginPage />, { signIn })

    await userEvent.type(screen.getByLabelText('Email address'), 'riley.green@example.nhs.uk')
    await userEvent.type(screen.getByLabelText('Password'), 'wrong')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(within(await screen.findByRole('alert')).getByText('Invalid email or password.')).toBeInTheDocument()
  })

  it('takes someone who is already signed in straight to their requests', () => {
    renderWithApp(
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/requests" element={<p>requests page</p>} />
      </Routes>,
      { user: requester, route: '/login' },
    )

    expect(screen.getByText('requests page')).toBeInTheDocument()
  })
})
