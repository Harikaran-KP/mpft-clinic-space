import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import YesNoField from './YesNoField'

describe('YesNoField', () => {
  it('starts with neither answer selected (the NHS pattern is not to pre-select)', () => {
    render(<YesNoField id="sinkRequired" legend="Sink required?" value={null} onChange={vi.fn()} />)

    expect(screen.getByRole('radio', { name: 'Yes' })).not.toBeChecked()
    expect(screen.getByRole('radio', { name: 'No' })).not.toBeChecked()
  })

  it('groups the two answers under the question', () => {
    render(<YesNoField id="sinkRequired" legend="Sink required?" value={null} onChange={vi.fn()} />)

    expect(screen.getByRole('group', { name: 'Sink required?' })).toBeInTheDocument()
  })

  it('reports true for Yes and false for No', async () => {
    const onChange = vi.fn()
    render(<YesNoField id="sinkRequired" legend="Sink required?" value={null} onChange={onChange} />)

    await userEvent.click(screen.getByRole('radio', { name: 'Yes' }))
    await userEvent.click(screen.getByRole('radio', { name: 'No' }))

    expect(onChange).toHaveBeenNthCalledWith(1, true)
    expect(onChange).toHaveBeenNthCalledWith(2, false)
  })

  it('shows the chosen answer', () => {
    render(<YesNoField id="sinkRequired" legend="Sink required?" value={false} onChange={vi.fn()} />)

    expect(screen.getByRole('radio', { name: 'No' })).toBeChecked()
  })

  it('shows an error, describes the group with it, and puts the id on the first option for the summary link', () => {
    render(<YesNoField id="sinkRequired" legend="Sink required?" value={null} onChange={vi.fn()} error="Select yes if a sink is required" />)

    expect(screen.getByRole('group', { name: 'Sink required?' })).toHaveAccessibleDescription(
      /Error:\s*Select yes if a sink is required/,
    )
    expect(screen.getByRole('radio', { name: 'Yes' })).toHaveAttribute('id', 'sinkRequired')
  })
})
