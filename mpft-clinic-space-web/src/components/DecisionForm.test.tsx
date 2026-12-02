import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { decideRequest } from '../services/requestService'
import DecisionForm from './DecisionForm'

vi.mock('../services/requestService', () => ({ decideRequest: vi.fn() }))

describe('DecisionForm', () => {
  beforeEach(() => {
    vi.mocked(decideRequest).mockReset()
  })

  it('accepts the request with the reason that was typed, then tells the page', async () => {
    vi.mocked(decideRequest).mockResolvedValue(undefined)
    const onDecided = vi.fn()
    render(<DecisionForm requestId={7} onDecided={onDecided} />)

    await userEvent.type(screen.getByLabelText('Reason (optional)'), 'Room is free')
    await userEvent.click(screen.getByRole('button', { name: 'Accept request' }))

    expect(decideRequest).toHaveBeenCalledWith(7, 'Accepted', 'Room is free')
    expect(onDecided).toHaveBeenCalledTimes(1)
  })

  it('rejects the request, and the reason can be left empty', async () => {
    vi.mocked(decideRequest).mockResolvedValue(undefined)
    render(<DecisionForm requestId={7} onDecided={vi.fn()} />)

    await userEvent.click(screen.getByRole('button', { name: 'Reject request' }))

    expect(decideRequest).toHaveBeenCalledWith(7, 'Rejected', '')
  })

  it('warns that a decision cannot be changed', () => {
    render(<DecisionForm requestId={7} onDecided={vi.fn()} />)

    expect(screen.getByText(/cannot be changed/)).toBeInTheDocument()
  })

  it('shows the error, and does not tell the page, when the server refuses (for example it was already decided)', async () => {
    vi.mocked(decideRequest).mockRejectedValue(new Error('This request has already been decided.'))
    const onDecided = vi.fn()
    render(<DecisionForm requestId={7} onDecided={onDecided} />)

    await userEvent.click(screen.getByRole('button', { name: 'Accept request' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('This request has already been decided.')
    expect(onDecided).not.toHaveBeenCalled()
  })

  it('disables both buttons while the decision is being saved, so it cannot be sent twice', async () => {
    vi.mocked(decideRequest).mockReturnValue(new Promise(() => {})) // never finishes
    render(<DecisionForm requestId={7} onDecided={vi.fn()} />)

    await userEvent.click(screen.getByRole('button', { name: 'Accept request' }))

    expect(screen.getByRole('button', { name: 'Accepting…' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Reject request' })).toBeDisabled()
  })

  it('says "Rejecting…" on the reject button while the rejection is being saved', async () => {
    vi.mocked(decideRequest).mockReturnValue(new Promise(() => {}))
    render(<DecisionForm requestId={7} onDecided={vi.fn()} />)

    await userEvent.click(screen.getByRole('button', { name: 'Reject request' }))

    expect(screen.getByRole('button', { name: 'Rejecting…' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Accept request' })).toBeDisabled()
  })
})
