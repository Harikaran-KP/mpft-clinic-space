import type { RequestStatus } from '../services/requestService'

// NHS tag style: a pale tint with a border and text in the matching dark colour.
const styles: Record<RequestStatus, string> = {
  Submitted: 'bg-nhs-pale-blue text-nhs-dark-blue',
  Accepted: 'bg-nhs-pale-green text-nhs-dark-green',
  Rejected: 'bg-nhs-pale-red text-nhs-dark-red',
}

function StatusTag({ status }: { status: RequestStatus }) {
  return (
    <strong className={`inline-block rounded border px-2 py-1 text-sm ${styles[status]}`}>{status}</strong>
  )
}

export default StatusTag
