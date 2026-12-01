import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import FormField from './FormField'

describe('FormField', () => {
  it('connects the label to the input', () => {
    render(<FormField id="costCode" label="Cost code" />)

    expect(screen.getByLabelText('Cost code')).toHaveAttribute('id', 'costCode')
  })

  it('links the hint and the error to the input for screen readers', () => {
    render(<FormField id="costCode" label="Cost code" hint="Found on your budget letter" error="Enter a cost code" />)

    const input = screen.getByLabelText('Cost code')
    // \s* because the testing library joins "Error:" and the message without the space a browser shows.
    expect(input).toHaveAccessibleDescription(/Found on your budget letter\s*Error:\s*Enter a cost code/)
    expect(input).toHaveAttribute('aria-invalid', 'true')
  })

  it('is not marked invalid when there is no error', () => {
    render(<FormField id="costCode" label="Cost code" />)

    expect(screen.getByLabelText('Cost code')).not.toHaveAttribute('aria-invalid')
  })
})
