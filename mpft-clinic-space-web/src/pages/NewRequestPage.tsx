import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import Button from '../components/Button'
import ErrorSummary from '../components/ErrorSummary'
import FormField from '../components/FormField'
import SelectField from '../components/SelectField'
import YesNoField from '../components/YesNoField'
import { useAuth } from '../context/AuthContext'
import { getLocations, type Region } from '../services/locationService'
import { createRequest, ValidationError, type RequestCreated } from '../services/requestService'
import { usePageTitle } from '../utils/usePageTitle'

function NewRequestPage() {
  const { user } = useAuth()

  const [regions, setRegions] = useState<Region[]>([])
  const [regionId, setRegionId] = useState('')
  const [siteId, setSiteId] = useState('')
  const [buildingId, setBuildingId] = useState('')

  const [costCode, setCostCode] = useState('')
  const [budgetHolderName, setBudgetHolderName] = useState('')
  const [budgetHolderEmail, setBudgetHolderEmail] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  // null until the user chooses: the NHS pattern is not to pre-select an answer.
  const [sinkRequired, setSinkRequired] = useState<boolean | null>(null)
  const [clinicalCouchRequired, setClinicalCouchRequired] = useState<boolean | null>(null)
  const [additionalRequirements, setAdditionalRequirements] = useState('')
  const [termsAccepted, setTermsAccepted] = useState(false)

  const [errors, setErrors] = useState<Record<string, string>>({})
  const [submitting, setSubmitting] = useState(false)
  const [created, setCreated] = useState<RequestCreated | null>(null)

  usePageTitle(created ? 'Request submitted' : Object.keys(errors).length > 0 ? 'Error: New request' : 'New request')

  useEffect(() => {
    getLocations()
      .then(setRegions)
      .catch((error: Error) => setErrors({ regionId: error.message }))
  }, [])

  const sites = regions.find((r) => String(r.id) === regionId)?.sites ?? []
  const buildings = sites.find((s) => String(s.id) === siteId)?.buildings ?? []

  function validate() {
    const found: Record<string, string> = {}
    // The form is for UK time, so "now" is the current time in the UK, not the browser's.
    const ukNow = new Date().toLocaleString('sv-SE', { timeZone: 'Europe/London' }).replace(' ', 'T').slice(0, 16)

    if (!costCode.trim()) found.costCode = 'Enter a cost code'
    if (!budgetHolderName.trim()) found.budgetHolderName = "Enter the budget holder's name"
    if (!/^\S+@\S+\.\S+$/.test(budgetHolderEmail.trim()))
      found.budgetHolderEmail = "Enter the budget holder's email address, like name@example.nhs.uk"
    if (!buildingId) found.buildingId = 'Select a region, site and building'
    if (!start) found.start = 'Enter a start date and time'
    else if (start < ukNow) found.start = 'Start date and time must not be in the past'
    if (!end) found.end = 'Enter an end date and time'
    else if (start && end <= start) found.end = 'End date and time must be after the start'
    if (sinkRequired === null) found.sinkRequired = 'Select yes if a sink is required'
    if (clinicalCouchRequired === null) found.clinicalCouchRequired = 'Select yes if a clinical couch is required'
    if (!termsAccepted) found.termsAccepted = 'You must accept the Terms and Conditions'
    return found
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()

    const found = validate()
    setErrors(found)
    if (Object.keys(found).length > 0) return

    setSubmitting(true)
    try {
      setCreated(
        await createRequest({
          costCode: costCode.trim(),
          budgetHolderName: budgetHolderName.trim(),
          budgetHolderEmail: budgetHolderEmail.trim(),
          buildingId: Number(buildingId),
          start,
          end,
          sinkRequired: sinkRequired === true,
          clinicalCouchRequired: clinicalCouchRequired === true,
          additionalRequirements,
          termsAccepted,
        }),
      )
    } catch (error) {
      if (error instanceof ValidationError) setErrors(error.errors)
      else setErrors({ submit: error instanceof Error ? error.message : 'Something went wrong. Please try again.' })
    } finally {
      setSubmitting(false)
    }
  }

  if (created) {
    return (
      <>
        <div className="mb-6 border-4 border-nhs-green bg-white p-6">
          <h1 className="mb-2 text-2xl font-bold">Request submitted</h1>
          <p>Your request reference is <strong>{created.reference}</strong>.</p>
        </div>
        <Link to="/requests">View my requests</Link>
      </>
    )
  }

  return (
    <>
      <ErrorSummary errors={Object.entries(errors).map(([id, message]) => ({ id, message }))} />
      <h1 className="mb-6 text-2xl font-bold">New clinical space request</h1>

      <form onSubmit={handleSubmit} noValidate className="max-w-xl">
        <h2 className="mb-3 text-xl font-bold">Your details</h2>
        <dl className="mb-6">
          <dt className="font-bold">Name</dt>
          <dd className="mb-2">{user?.fullName}</dd>
          <dt className="font-bold">Email address</dt>
          <dd>{user?.email}</dd>
        </dl>

        <h2 className="mb-3 text-xl font-bold">Budget</h2>
        <FormField id="costCode" label="Cost code" value={costCode}
          onChange={(e) => setCostCode(e.target.value)} error={errors.costCode} />
        <FormField id="budgetHolderName" label="Budget holder name" value={budgetHolderName}
          onChange={(e) => setBudgetHolderName(e.target.value)} error={errors.budgetHolderName} />
        <FormField id="budgetHolderEmail" label="Budget holder email address" type="email" value={budgetHolderEmail}
          onChange={(e) => setBudgetHolderEmail(e.target.value)} error={errors.budgetHolderEmail} />

        <h2 className="mb-3 text-xl font-bold">Location</h2>
        <SelectField id="regionId" label="Region" value={regionId} error={errors.regionId}
          options={regions.map((r) => ({ value: r.id, label: r.name }))}
          onChange={(e) => { setRegionId(e.target.value); setSiteId(''); setBuildingId('') }} />
        <SelectField id="siteId" label="Site" value={siteId} disabled={!regionId}
          options={sites.map((s) => ({ value: s.id, label: s.name }))}
          onChange={(e) => { setSiteId(e.target.value); setBuildingId('') }} />
        <SelectField id="buildingId" label="Building" value={buildingId} disabled={!siteId} error={errors.buildingId}
          options={buildings.map((b) => ({ value: b.id, label: b.name }))}
          onChange={(e) => setBuildingId(e.target.value)} />

        <h2 className="mb-3 text-xl font-bold">When</h2>
        <FormField id="start" label="Start date and time" type="datetime-local" value={start}
          onChange={(e) => setStart(e.target.value)} error={errors.start} />
        <FormField id="end" label="End date and time" type="datetime-local" value={end}
          onChange={(e) => setEnd(e.target.value)} error={errors.end} />

        <h2 className="mb-3 text-xl font-bold">Requirements</h2>
        <YesNoField id="sinkRequired" legend="Sink required?" value={sinkRequired}
          onChange={setSinkRequired} error={errors.sinkRequired} />
        <YesNoField id="clinicalCouchRequired" legend="Clinical couch required?" value={clinicalCouchRequired}
          onChange={setClinicalCouchRequired} error={errors.clinicalCouchRequired} />
        <div className="mb-6">
          <label htmlFor="additionalRequirements" className="mb-1 block font-bold">
            Additional requirements (optional)
          </label>
          <textarea id="additionalRequirements" rows={4} maxLength={1000} value={additionalRequirements}
            onChange={(e) => setAdditionalRequirements(e.target.value)}
            className="w-full border-2 border-nhs-input-border bg-white px-3 py-2" />
        </div>

        <h2 className="mb-3 text-xl font-bold">Terms and Conditions</h2>
        <p className="mb-3 border-l-4 border-nhs-blue bg-white p-3">
          <span className="sr-only">Information: </span>Placeholder terms: clinical space is provided subject to availability, must be left clean and tidy,
          and the cost will be charged to the cost code given above.
        </p>
        {errors.termsAccepted && (
          <p id="termsAccepted-error" className="mb-1 font-bold text-nhs-red">
            <span className="sr-only">Error: </span>{errors.termsAccepted}
          </p>
        )}
        <div className="mb-6">
          <label>
            <input id="termsAccepted" type="checkbox" checked={termsAccepted}
              aria-describedby={errors.termsAccepted ? 'termsAccepted-error' : undefined}
              aria-invalid={errors.termsAccepted ? true : undefined}
              onChange={(e) => setTermsAccepted(e.target.checked)} /> I accept the Terms and Conditions
          </label>
        </div>

        <Button id="submit" type="submit" disabled={submitting}>
          {submitting ? 'Submitting…' : 'Submit request'}
        </Button>
      </form>
    </>
  )
}

export default NewRequestPage
