import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { RequestStatus } from '../services/requestService'
import StatusTag from './StatusTag'

describe('StatusTag', () => {
  it.each<RequestStatus>(['Submitted', 'Accepted', 'Rejected'])(
    'shows the status as text, not only as a colour: %s',
    (status) => {
      render(<StatusTag status={status} />)

      expect(screen.getByText(status)).toBeInTheDocument()
    },
  )
})
