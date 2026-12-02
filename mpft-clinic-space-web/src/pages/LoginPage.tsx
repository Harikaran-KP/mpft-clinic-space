import { useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import Button from '../components/Button'
import ErrorSummary from '../components/ErrorSummary'
import FormField from '../components/FormField'
import { useAuth } from '../context/AuthContext'
import { usePageTitle } from '../utils/usePageTitle'

function LoginPage() {
  const { user, loading, signIn } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<{ id: string; message: string }[]>([])
  const [submitting, setSubmitting] = useState(false)

  usePageTitle(errors.length > 0 ? 'Error: Sign in' : 'Sign in')

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()

    const found = []
    if (!email.trim()) found.push({ id: 'email', message: 'Enter your email address' })
    if (!password) found.push({ id: 'password', message: 'Enter your password' })
    setErrors(found)
    if (found.length > 0) return

    setSubmitting(true)
    try {
      // Once signed in, the redirect below takes the user to /requests.
      await signIn(email.trim(), password)
    } catch (error) {
      const message = error instanceof Error ? error.message : 'Something went wrong. Please try again.'
      setErrors([{ id: 'email', message }])
    } finally {
      setSubmitting(false)
    }
  }

  if (loading) return <p role="status">Loading…</p>
  if (user) return <Navigate to="/requests" replace />

  const errorFor = (id: string) => errors.find((e) => e.id === id)?.message

  return (
    <>
      <ErrorSummary errors={errors} />
      <h1 className="mb-6 text-2xl font-bold">Sign in</h1>
      <form onSubmit={handleSubmit} noValidate className="max-w-md">
        <FormField
          id="email"
          label="Email address"
          type="email"
          autoComplete="username"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={errorFor('email')}
        />
        <FormField
          id="password"
          label="Password"
          type="password"
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={errorFor('password')}
        />
        <Button type="submit" disabled={submitting}>{submitting ? 'Signing in…' : 'Sign in'}</Button>
      </form>
    </>
  )
}

export default LoginPage
