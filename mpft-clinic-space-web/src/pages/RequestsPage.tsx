import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import FormField from '../components/FormField'
import SelectField from '../components/SelectField'
import StatusTag from '../components/StatusTag'
import { useAuth } from '../context/AuthContext'
import { getRequests, type RequestListItem } from '../services/requestService'
import { formatUkDateTime } from '../utils/formatDate'
import { usePageTitle } from '../utils/usePageTitle'

function RequestsPage() {
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'
  usePageTitle(isAdmin ? 'All requests' : 'My requests')

  const [requests, setRequests] = useState<RequestListItem[] | null>(null)
  const [error, setError] = useState('')

  // Admin only. The whole list is already loaded, so this is done in the browser.
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [sort, setSort] = useState('')

  useEffect(() => {
    getRequests()
      .then(setRequests)
      .catch((e: Error) => setError(e.message))
  }, [])

  const term = search.trim().toLowerCase()
  const visible = (requests ?? [])
    .filter((r) => !status || r.status === status)
    .filter((r) =>
      [r.reference, r.requesterName, r.building, r.site, r.region].some((text) => text.toLowerCase().includes(term)),
    )
    // The server sends newest first, which is the default order ('').
    .sort((a, b) => {
      if (sort === 'oldest') return a.createdUtc.localeCompare(b.createdUtc)
      if (sort === 'startSoonest') return a.startUtc.localeCompare(b.startUtc)
      if (sort === 'startLatest') return b.startUtc.localeCompare(a.startUtc)
      return 0
    })

  return (
    <>
      <h1 className="mb-6 text-2xl font-bold">{isAdmin ? 'All requests' : 'My requests'}</h1>

      {error && <p role="alert" className="font-bold text-nhs-red">{error}</p>}
      {!error && requests === null && <p role="status">Loading…</p>}

      {requests?.length === 0 && (
        <p>
          {isAdmin ? 'There are no requests yet.' : 'You have not submitted any requests yet. '}
          {!isAdmin && <Link to="/requests/new">Create a request</Link>}
        </p>
      )}

      {isAdmin && requests && requests.length > 0 && (
        <>
          <form role="search" onSubmit={(e) => e.preventDefault()} className="mb-4 grid items-end gap-x-4 bg-white px-4 pt-6 md:grid-cols-3">
            <FormField id="search" label="Search" hint="Reference, name or location" type="search" value={search}
              onChange={(e) => setSearch(e.target.value)} />
            <SelectField id="status" label="Status" placeholder="All statuses" value={status}
              options={['Submitted', 'Accepted', 'Rejected'].map((s) => ({ value: s, label: s }))}
              onChange={(e) => setStatus(e.target.value)} />
            <SelectField id="sort" label="Sort by" placeholder="Newest submitted first" value={sort}
              options={[
                { value: 'oldest', label: 'Oldest submitted first' },
                { value: 'startSoonest', label: 'Start date, soonest first' },
                { value: 'startLatest', label: 'Start date, latest first' },
              ]}
              onChange={(e) => setSort(e.target.value)} />
          </form>
        </>
      )}

      {requests && requests.length > 0 && (
        <p role="status" className="mb-2">
          {visible.length === 0
            ? 'No requests match your search.'
            : `Showing ${visible.length} of ${requests.length} requests.`}
        </p>
      )}

      {visible.length > 0 && (
        <table>
          <caption className="sr-only">{isAdmin ? 'All requests' : 'My requests'}</caption>
          <thead>
            <tr>
              <th scope="col">Reference</th>
              {isAdmin && <th scope="col">Requested by</th>}
              <th scope="col">Location</th>
              <th scope="col">Start</th>
              <th scope="col">End</th>
              <th scope="col">Status</th>
            </tr>
          </thead>
          <tbody>
            {visible.map((r) => (
              <tr key={r.id}>
                <td className="whitespace-nowrap">
                  <Link to={`/requests/${r.id}`}>{r.reference}</Link>
                </td>
                {isAdmin && <td>{r.requesterName}</td>}
                <td>{r.building}, {r.site}</td>
                <td>{formatUkDateTime(r.startUtc)}</td>
                <td>{formatUkDateTime(r.endUtc)}</td>
                <td><StatusTag status={r.status} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

export default RequestsPage
