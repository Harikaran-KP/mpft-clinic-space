import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import Button from '../components/Button'
import FormField from '../components/FormField'
import SelectField from '../components/SelectField'
import { auditActions, getAuditLog, type AuditFilter, type AuditLog } from '../services/auditService'
import { formatUkDateTime } from '../utils/formatDate'
import { usePageTitle } from '../utils/usePageTitle'

const noFilter: AuditFilter = { action: '', actor: '', requestId: '', from: '', to: '' }

function AuditTrailPage() {
  const [form, setForm] = useState(noFilter) // what is typed in the filter boxes
  const [applied, setApplied] = useState(noFilter) // what the table currently shows
  const [entries, setEntries] = useState<AuditLog[] | null>(null)
  const [total, setTotal] = useState(0) // how many entries match, which can be more than are shown
  const [error, setError] = useState('')

  usePageTitle('Audit trail')

  useEffect(() => {
    getAuditLog(applied)
      .then((page) => {
        setEntries(page.items)
        setTotal(page.total)
      })
      .catch((e: Error) => setError(e.message))
  }, [applied])

  function apply(filter: AuditFilter) {
    setEntries(null)
    setError('')
    setApplied({ ...filter })
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    apply(form)
  }

  function handleClear() {
    setForm(noFilter)
    apply(noFilter)
  }

  return (
    <>
      <h1 className="mb-6 text-2xl font-bold">Audit trail</h1>

      <form onSubmit={handleSubmit} className="mb-6 bg-white p-4" aria-label="Filter the audit trail">
        <div className="grid gap-x-4 md:grid-cols-3">
          <SelectField id="action" label="Action" placeholder="All actions" value={form.action}
            options={auditActions.map((a) => ({ value: a, label: a }))}
            onChange={(e) => setForm({ ...form, action: e.target.value })} />
          <FormField id="actor" label="User email contains" value={form.actor}
            onChange={(e) => setForm({ ...form, actor: e.target.value })} />
          <FormField id="requestId" label="Request number" type="number" min={1} value={form.requestId}
            onChange={(e) => setForm({ ...form, requestId: e.target.value })} />
          <FormField id="from" label="From date" type="date" value={form.from}
            onChange={(e) => setForm({ ...form, from: e.target.value })} />
          <FormField id="to" label="To date" type="date" value={form.to}
            onChange={(e) => setForm({ ...form, to: e.target.value })} />
        </div>
        <div className="flex gap-4">
          <Button type="submit">Apply filters</Button>
          <Button type="button" variant="secondary" onClick={handleClear}>Clear filters</Button>
        </div>
      </form>

      {error && <p role="alert" className="font-bold text-nhs-red">{error}</p>}
      {!error && entries === null && <p role="status">Loading…</p>}
      {entries?.length === 0 && <p role="status">No entries match these filters.</p>}

      {entries && entries.length > 0 && (
        <>
          <p role="status" className="mb-2">
            Showing {entries.length.toLocaleString()} of {total.toLocaleString()} records, newest first.
            {total > entries.length && ' Use the filters to find older records.'}
          </p>
          <div className="overflow-x-auto">
            <table>
              <caption className="sr-only">Audit trail</caption>
              <thead>
                <tr>
                  <th scope="col">When</th>
                  <th scope="col">Action</th>
                  <th scope="col">User</th>
                  <th scope="col">Request</th>
                  <th scope="col">Details</th>
                  <th scope="col">IP address</th>
                </tr>
              </thead>
              <tbody>
                {entries.map((entry) => (
                  <tr key={entry.id}>
                    <td className="whitespace-nowrap">{formatUkDateTime(entry.timestampUtc)}</td>
                    <td className="whitespace-nowrap">{entry.action}</td>
                    <td>{entry.actorEmail}</td>
                    <td className="whitespace-nowrap">
                      {entry.reference && (
                        <Link to={`/requests/${entry.entityId}`}>
                          {entry.reference}
                        </Link>
                      )}
                    </td>
                    <td>{entry.details}</td>
                    <td>{entry.ipAddress}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  )
}

export default AuditTrailPage
