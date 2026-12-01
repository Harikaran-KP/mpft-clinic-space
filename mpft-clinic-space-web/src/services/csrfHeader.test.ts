import { afterEach, describe, expect, it, vi } from 'vitest'
import { login, logout } from './authService'
import { createRequest, decideRequest } from './requestService'

// The API refuses any call that changes data without this header, so every such call must send it.
describe('calls that change data send the cross-site request forgery header', () => {
  afterEach(() => vi.unstubAllGlobals())

  function stubFetch() {
    const fetchMock = vi.fn().mockResolvedValue(new Response('{}', { status: 200 }))
    vi.stubGlobal('fetch', fetchMock)
    return fetchMock
  }

  function sentHeader(fetchMock: ReturnType<typeof stubFetch>) {
    const init = fetchMock.mock.calls[0][1] as RequestInit
    return (init.headers as Record<string, string>)['X-Requested-With']
  }

  it('login', async () => {
    const fetchMock = stubFetch()
    await login('a@b.c', 'pw')
    expect(sentHeader(fetchMock)).toBe('XMLHttpRequest')
  })

  it('logout', async () => {
    const fetchMock = stubFetch()
    await logout()
    expect(sentHeader(fetchMock)).toBe('XMLHttpRequest')
  })

  it('create request', async () => {
    const fetchMock = stubFetch()
    await createRequest({} as Parameters<typeof createRequest>[0])
    expect(sentHeader(fetchMock)).toBe('XMLHttpRequest')
  })

  it('decide request', async () => {
    const fetchMock = stubFetch()
    await decideRequest(1, 'Accepted', '')
    expect(sentHeader(fetchMock)).toBe('XMLHttpRequest')
  })
})
