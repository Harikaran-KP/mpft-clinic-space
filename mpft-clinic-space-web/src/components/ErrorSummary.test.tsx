import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import ErrorSummary from './ErrorSummary'

const errors = [
  { id: 'costCode', message: 'Enter a cost code' },
  { id: 'start', message: 'Enter a start date and time' },
]

describe('ErrorSummary', () => {
  it('shows nothing when there are no errors', () => {
    const { container } = render(<ErrorSummary errors={[]} />)

    expect(container).toBeEmptyDOMElement()
  })

  it('has the NHS heading and a link to each field with a problem', () => {
    render(<ErrorSummary errors={errors} />)

    expect(screen.getByRole('heading', { name: 'There is a problem' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Enter a cost code' })).toHaveAttribute('href', '#costCode')
    expect(screen.getByRole('link', { name: 'Enter a start date and time' })).toHaveAttribute('href', '#start')
  })

  it('is announced to screen readers and takes keyboard focus when errors appear', () => {
    render(<ErrorSummary errors={errors} />)

    expect(screen.getByRole('alert')).toHaveFocus()
  })

  it('does not take focus again while the same messages are still showing', () => {
    const { rerender } = render(
      <>
        <button>Elsewhere</button>
        <ErrorSummary errors={errors} />
      </>,
    )
    screen.getByRole('button', { name: 'Elsewhere' }).focus()

    // A new array with the same messages, as happens each time the page re-renders.
    rerender(
      <>
        <button>Elsewhere</button>
        <ErrorSummary errors={[...errors]} />
      </>,
    )

    expect(screen.getByRole('button', { name: 'Elsewhere' })).toHaveFocus()
  })
})
