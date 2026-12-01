import { describe, expect, it } from 'vitest'
import { formatUkDateTime } from './formatDate'

describe('formatUkDateTime', () => {
  it('shows UTC as the same clock time in winter', () => {
    expect(formatUkDateTime('2026-12-15T09:00:00Z')).toBe('15 Dec 2026, 09:00')
  })

  it('adds an hour in summer, when the UK is on British Summer Time', () => {
    expect(formatUkDateTime('2026-07-01T08:00:00Z')).toBe('1 Jul 2026, 09:00')
  })
})
