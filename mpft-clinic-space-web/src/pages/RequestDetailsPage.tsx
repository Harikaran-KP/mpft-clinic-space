import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router-dom'
import DecisionForm from '../components/DecisionForm'
import StatusTag from '../components/StatusTag'
import { useAuth } from '../context/AuthContext'
import { getRequest, type RequestDetails } from '../services/requestService'
import { formatUkDateTime } from '../utils/formatDate'
import { usePageTitle } from '../utils/usePageTitle'

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="mb-3">
      <dt className="font-bold">{label}</dt>
      <dd>{children}</dd>
    </div>
  )
}

function RequestDetailsPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const [request, setRequest] = useState<RequestDetails | null>(null)
  const [error, setError] = useState('')
  const [reloadCount, setReloadCount] = useState(0)

  // In development React runs every effect twice. An admin opening a request is written to the
  // audit log, so load each request only once per page visit or reload, or it would be recorded twice.
  const lastLoad = useRef('')

  useEffect(() => {
    const key = `${id}:${reloadCount}`
    if (lastLoad.current === key) return
    lastLoad.current = key

    getRequest(id!)
      .then(setRequest)
      .catch((e: Error) => setError(e.message))
  }, [id, reloadCount])

  usePageTitle(request ? `Request ${request.reference}` : 'Request')

  const backLink = <Link to="/requests">Back to requests</Link>

  if (error) {
    return (
      <>
        <p role="alert" className="mb-4 font-bold text-nhs-red">{error}</p>
        {backLink}
      </>
    )
  }
  if (!request) return <p role="status">Loading…</p>

  return (
    <>
      <div className="mb-4">{backLink}</div>
      <h1 className="mb-2 text-2xl font-bold">Request {request.reference}</h1>
      <p className="mb-6"><StatusTag status={request.status} /></p>

      {request.decisionReason && (
        <p className="mb-6 border-l-4 border-nhs-blue bg-white p-3">
          <span className="sr-only">Information: </span><strong>Reason given:</strong> {request.decisionReason}
        </p>
      )}

      {user?.role === 'Admin' && request.status === 'Submitted' && (
        <DecisionForm requestId={request.id} onDecided={() => setReloadCount((n) => n + 1)} />
      )}

      <dl className="mb-8 max-w-xl bg-white p-4">
        <Row label="Requested by">{request.requesterName} ({request.requesterEmail})</Row>
        <Row label="Cost code">{request.costCode}</Row>
        <Row label="Budget holder">{request.budgetHolderName} ({request.budgetHolderEmail})</Row>
        <Row label="Location">{request.building}, {request.site}, {request.region}</Row>
        <Row label="Start">{formatUkDateTime(request.startUtc)}</Row>
        <Row label="End">{formatUkDateTime(request.endUtc)}</Row>
        <Row label="Sink required">{request.sinkRequired ? 'Yes' : 'No'}</Row>
        <Row label="Clinical couch required">{request.clinicalCouchRequired ? 'Yes' : 'No'}</Row>
        <Row label="Additional requirements">{request.additionalRequirements ?? 'None'}</Row>
        <Row label="Submitted">{formatUkDateTime(request.createdUtc)}</Row>
      </dl>

      {request.history.length > 0 && (
        <>
          <h2 className="mb-3 text-xl font-bold">History</h2>
          <table>
            <caption className="sr-only">Audit history for this request</caption>
            <thead>
              <tr>
                <th scope="col">When</th>
                <th scope="col">Action</th>
                <th scope="col">By</th>
                <th scope="col">Details</th>
              </tr>
            </thead>
            <tbody>
              {request.history.map((h, index) => (
                <tr key={index}>
                  <td>{formatUkDateTime(h.timestampUtc)}</td>
                  <td>{h.action}</td>
                  <td>{h.actorEmail}</td>
                  <td>{h.details}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </>
  )
}

export default RequestDetailsPage
