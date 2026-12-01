import { fireEvent, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { getLocations } from '../services/locationService'
import { createRequest, ValidationError } from '../services/requestService'
import { renderWithApp, requester } from '../test/renderWithApp'
import NewRequestPage from './NewRequestPage'

vi.mock('../services/locationService', () => ({ getLocations: vi.fn() }))
vi.mock('../services/requestService', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../services/requestService')>()),
  createRequest: vi.fn(),
}))

const regions = [
  // Two sites in one region, so a building list that forgets to filter by site would show.
  {
    id: 1,
    name: 'Staffordshire',
    sites: [
      { id: 10, name: 'Stafford Hub', buildings: [{ id: 100, name: 'Alder House' }, { id: 101, name: 'Birch House' }] },
      { id: 11, name: 'Stafford North', buildings: [{ id: 110, name: 'Cedar House' }] },
    ],
  },
  { id: 2, name: 'Shropshire', sites: [{ id: 20, name: 'Shrewsbury Centre', buildings: [{ id: 200, name: 'Rowan House' }] }] },
]

function setDateTime(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

// Fills in every question with valid answers (the dates are far in the future).
// The cost code and name are typed with spaces round them, to check they are tidied before sending.
async function fillInTheWholeForm({ sink = true, couch = false } = {}) {
  await userEvent.type(screen.getByLabelText('Cost code'), '  CC-1001  ')
  await userEvent.type(screen.getByLabelText('Budget holder name'), '  Dana Reed  ')
  await userEvent.type(screen.getByLabelText('Budget holder email address'), 'dana.reed@example.nhs.uk')
  await userEvent.selectOptions(screen.getByLabelText('Region'), 'Staffordshire')
  await userEvent.selectOptions(screen.getByLabelText('Site'), 'Stafford Hub')
  await userEvent.selectOptions(screen.getByLabelText('Building'), 'Alder House')
  setDateTime('Start date and time', '2099-01-01T10:00')
  setDateTime('End date and time', '2099-01-01T12:00')
  await userEvent.click(within(screen.getByRole('group', { name: 'Sink required?' })).getByRole('radio', { name: sink ? 'Yes' : 'No' }))
  await userEvent.click(within(screen.getByRole('group', { name: 'Clinical couch required?' })).getByRole('radio', { name: couch ? 'Yes' : 'No' }))
  await userEvent.click(screen.getByLabelText('I accept the Terms and Conditions'))
}

async function submit() {
  await userEvent.click(screen.getByRole('button', { name: 'Submit request' }))
}

describe('NewRequestPage', () => {
  beforeEach(() => {
    vi.mocked(getLocations).mockResolvedValue(regions)
    vi.mocked(createRequest).mockReset()
    renderWithApp(<NewRequestPage />, { user: requester })
  })

  it('shows who is asking, from their account', () => {
    expect(screen.getByText('Riley Green')).toBeInTheDocument()
    expect(screen.getByText('riley.green@example.nhs.uk')).toBeInTheDocument()
  })

  it('offers site and building only after the region and site are chosen', async () => {
    expect(await screen.findByRole('option', { name: 'Staffordshire' })).toBeInTheDocument()
    expect(screen.getByLabelText('Site')).toBeDisabled()
    expect(screen.getByLabelText('Building')).toBeDisabled()

    await userEvent.selectOptions(screen.getByLabelText('Region'), 'Staffordshire')
    expect(screen.getByLabelText('Site')).toBeEnabled()
    expect(within(screen.getByLabelText('Site')).getByRole('option', { name: 'Stafford Hub' })).toBeInTheDocument()
    expect(within(screen.getByLabelText('Site')).queryByRole('option', { name: 'Shrewsbury Centre' })).not.toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Site'), 'Stafford Hub')
    expect(screen.getByLabelText('Building')).toBeEnabled()
    expect(within(screen.getByLabelText('Building')).getAllByRole('option').map((o) => o.textContent)).toEqual(['Select', 'Alder House', 'Birch House'])
  })

  it('clears the site and building when the region changes', async () => {
    await screen.findByRole('option', { name: 'Staffordshire' })
    await userEvent.selectOptions(screen.getByLabelText('Region'), 'Staffordshire')
    await userEvent.selectOptions(screen.getByLabelText('Site'), 'Stafford Hub')
    await userEvent.selectOptions(screen.getByLabelText('Building'), 'Alder House')

    await userEvent.selectOptions(screen.getByLabelText('Region'), 'Shropshire')

    expect(screen.getByLabelText('Site')).toHaveValue('')
    expect(screen.getByLabelText('Building')).toHaveValue('')
    expect(screen.getByLabelText('Building')).toBeDisabled()

    // The old building must really be forgotten, not just hidden: submitting has to ask for it again.
    await submit()
    expect(within(screen.getByRole('alert')).getByRole('link', { name: 'Select a region, site and building' })).toBeInTheDocument()
  })

  it('does not pre-select the Yes/No questions', () => {
    expect(screen.queryAllByRole('radio', { checked: true })).toHaveLength(0)
  })

  it('lists every missing answer in the error summary and does not send anything', async () => {
    await submit()

    const links = within(screen.getByRole('alert')).getAllByRole('link').map((l) => l.textContent)
    expect(links).toEqual([
      'Enter a cost code',
      "Enter the budget holder's name",
      "Enter the budget holder's email address, like name@example.nhs.uk",
      'Select a region, site and building',
      'Enter a start date and time',
      'Enter an end date and time',
      'Select yes if a sink is required',
      'Select yes if a clinical couch is required',
      'You must accept the Terms and Conditions',
    ])
    expect(createRequest).not.toHaveBeenCalled()
  })

  it('refuses a start time in the past and an end that is not after the start', async () => {
    await fillInTheWholeForm()
    setDateTime('Start date and time', '2020-01-01T10:00')
    setDateTime('End date and time', '2019-01-01T10:00')

    await submit()

    const summary = screen.getByRole('alert')
    expect(within(summary).getByText('Start date and time must not be in the past')).toBeInTheDocument()
    expect(within(summary).getByText('End date and time must be after the start')).toBeInTheDocument()
    expect(createRequest).not.toHaveBeenCalled()
  })

  it('refuses an invalid budget holder email', async () => {
    await fillInTheWholeForm()
    await userEvent.clear(screen.getByLabelText('Budget holder email address'))
    await userEvent.type(screen.getByLabelText('Budget holder email address'), 'not-an-email')

    await submit()

    expect(within(screen.getByRole('alert')).getByText(/budget holder's email address/)).toBeInTheDocument()
    expect(createRequest).not.toHaveBeenCalled()
  })

  // Both ways round, so an answer that is always sent as Yes, or always as No, shows up.
  it.each([
    { sink: true, couch: false },
    { sink: false, couch: true },
  ])('sends the answers as chosen (sink $sink, couch $couch), then confirms with the new reference', async ({ sink, couch }) => {
    vi.mocked(createRequest).mockResolvedValue({ id: 7, reference: 'MPFT-CS-7' })
    await screen.findByRole('option', { name: 'Staffordshire' })
    await fillInTheWholeForm({ sink, couch })

    await submit()

    expect(createRequest).toHaveBeenCalledWith({
      costCode: 'CC-1001',
      budgetHolderName: 'Dana Reed',
      budgetHolderEmail: 'dana.reed@example.nhs.uk',
      buildingId: 100,
      start: '2099-01-01T10:00',
      end: '2099-01-01T12:00',
      sinkRequired: sink,
      clinicalCouchRequired: couch,
      additionalRequirements: '',
      termsAccepted: true,
    })
    expect(await screen.findByRole('heading', { name: 'Request submitted' })).toBeInTheDocument()
    expect(screen.getByText('MPFT-CS-7')).toBeInTheDocument()
  })

  it('shows the server\'s own messages if it refuses the form', async () => {
    vi.mocked(createRequest).mockRejectedValue(new ValidationError({ costCode: 'The CostCode field is required.' }))
    await screen.findByRole('option', { name: 'Staffordshire' })
    await fillInTheWholeForm()

    await submit()

    expect(within(await screen.findByRole('alert')).getByText('The CostCode field is required.')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Request submitted' })).not.toBeInTheDocument()
  })
})
