import { csrfHeader } from './csrfHeader'

export type CreateRequestData = {
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  buildingId: number
  start: string
  end: string
  sinkRequired: boolean
  clinicalCouchRequired: boolean
  additionalRequirements: string
  termsAccepted: boolean
}

export type RequestCreated = { id: number; reference: string }

export type RequestStatus = 'Submitted' | 'Accepted' | 'Rejected'

export type RequestListItem = {
  id: number
  reference: string
  requesterName: string
  region: string
  site: string
  building: string
  startUtc: string
  endUtc: string
  status: RequestStatus
  createdUtc: string
}

export type AuditEntry = {
  timestampUtc: string
  action: string
  actorEmail: string
  details: string | null
}

export type RequestDetails = {
  id: number
  reference: string
  requesterName: string
  requesterEmail: string
  costCode: string
  budgetHolderName: string
  budgetHolderEmail: string
  region: string
  site: string
  building: string
  startUtc: string
  endUtc: string
  sinkRequired: boolean
  clinicalCouchRequired: boolean
  additionalRequirements: string | null
  status: RequestStatus
  decisionReason: string | null
  createdUtc: string
  updatedUtc: string
  history: AuditEntry[] // only filled in for admins
}

// Thrown when the server rejects the form. errors maps a field id to its message.
export class ValidationError extends Error {
  errors: Record<string, string>

  constructor(errors: Record<string, string>) {
    super('Validation failed')
    this.errors = errors
  }
}

export async function createRequest(data: CreateRequestData): Promise<RequestCreated> {
  const response = await fetch('/api/requests', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...csrfHeader },
    body: JSON.stringify(data),
  })

  if (response.status === 400) {
    const problem: { errors: Record<string, string[]> } = await response.json()
    const errors: Record<string, string> = {}
    for (const [key, messages] of Object.entries(problem.errors)) {
      // The server names fields like "CostCode"; the form uses "costCode".
      errors[key.charAt(0).toLowerCase() + key.slice(1)] = messages[0]
    }
    throw new ValidationError(errors)
  }
  if (!response.ok) throw new Error('Something went wrong. Please try again.')

  return response.json()
}

// Requesters get their own requests; admins get everyone's.
export async function getRequests(): Promise<RequestListItem[]> {
  const response = await fetch('/api/requests')
  if (!response.ok) throw new Error('Could not load requests.')
  return response.json()
}

export async function decideRequest(
  id: number,
  decision: 'Accepted' | 'Rejected',
  reason: string,
): Promise<void> {
  const response = await fetch(`/api/requests/${id}/decision`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...csrfHeader },
    body: JSON.stringify({ decision, reason }),
  })

  if (response.status === 409) throw new Error('This request has already been decided.')
  if (!response.ok) throw new Error('Could not save the decision. Please try again.')
}

export async function getRequest(id: string): Promise<RequestDetails> {
  const response = await fetch(`/api/requests/${id}`)
  if (response.status === 404) throw new Error('Request not found.')
  if (response.status === 403) throw new Error('You do not have access to this request.')
  if (!response.ok) throw new Error('Could not load the request.')
  return response.json()
}
