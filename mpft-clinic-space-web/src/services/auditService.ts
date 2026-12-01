export const auditActions = [
  'LoginSucceeded',
  'LoginFailed',
  'RequestCreated',
  'RequestViewed',
  'RequestAccepted',
  'RequestRejected',
  'AccessDenied',
  'EmailSent',
  'EmailFailed',
]

export type AuditFilter = {
  action: string
  actor: string
  requestId: string
  from: string
  to: string
}

export type AuditLog = {
  id: number
  timestampUtc: string
  action: string
  actorEmail: string
  entityType: string | null
  entityId: number | null
  reference: string | null
  details: string | null
  ipAddress: string | null
}

// total is how many entries match the filters; items is the newest of them (at most 200).
export type AuditPage = { total: number; items: AuditLog[] }

export async function getAuditLog(filter: AuditFilter): Promise<AuditPage> {
  // Only send the filters that have a value.
  const query = new URLSearchParams(Object.entries(filter).filter(([, value]) => value !== ''))
  const response = await fetch(`/api/audit?${query}`)
  if (!response.ok) throw new Error('Could not load the audit trail.')
  return response.json()
}
