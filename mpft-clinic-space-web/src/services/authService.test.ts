import { afterEach, expect, it, vi } from 'vitest'
import { login } from './authService'

afterEach(() => vi.unstubAllGlobals())

it('login explains a refusal for too many attempts (429)', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('', { status: 429 })))

  await expect(login('a@b.c', 'pw')).rejects.toThrow('Too many sign-in attempts')
})
