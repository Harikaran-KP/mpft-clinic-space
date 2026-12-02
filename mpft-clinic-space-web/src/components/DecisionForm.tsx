import { useState } from 'react'
import { decideRequest } from '../services/requestService'
import Button from './Button'

type Props = {
  requestId: number
  onDecided: () => void
}

// Shown to admins while a request is still Submitted.
function DecisionForm({ requestId, onDecided }: Props) {
  const [reason, setReason] = useState('')
  const [deciding, setDeciding] = useState<'Accepted' | 'Rejected' | null>(null)
  const submitting = deciding !== null
  const [error, setError] = useState('')

  async function decide(decision: 'Accepted' | 'Rejected') {
    setDeciding(decision)
    setError('')
    try {
      await decideRequest(requestId, decision, reason)
      onDecided()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Something went wrong. Please try again.')
    } finally {
      setDeciding(null)
    }
  }

  return (
    <form onSubmit={(e) => e.preventDefault()} className="mb-8 max-w-xl bg-white p-4">
      <h2 className="mb-2 text-xl font-bold">Decision</h2>
      <p className="mb-4 text-nhs-secondary-text">This decision cannot be changed. The requester will be emailed.</p>

      {error && <p role="alert" className="mb-4 font-bold text-nhs-red">{error}</p>}

      <label htmlFor="decisionReason" className="mb-1 block font-bold">Reason (optional)</label>
      <textarea id="decisionReason" rows={3} maxLength={500} value={reason}
        onChange={(e) => setReason(e.target.value)}
        className="mb-4 w-full border-2 border-nhs-input-border bg-white px-3 py-2" />

      <div className="flex gap-4">
        <Button type="button" disabled={submitting} onClick={() => decide('Accepted')}>
          {deciding === 'Accepted' ? 'Accepting…' : 'Accept request'}
        </Button>
        <Button type="button" variant="danger" disabled={submitting} onClick={() => decide('Rejected')}>
          {deciding === 'Rejected' ? 'Rejecting…' : 'Reject request'}
        </Button>
      </div>
    </form>
  )
}

export default DecisionForm
