type Props = {
  id: string
  legend: string
  value: boolean | null // null until the user chooses (NHS: do not pre-select)
  onChange: (value: boolean) => void
  error?: string
}

function YesNoField({ id, legend, value, onChange, error }: Props) {
  const errorId = `${id}-error`

  return (
    <fieldset className="mb-6" aria-describedby={error ? errorId : undefined}>
      <legend className="mb-1 font-bold">{legend}</legend>
      {error && (
        <p id={errorId} className="mb-1 font-bold text-nhs-red">
          <span className="sr-only">Error: </span>{error}
        </p>
      )}
      <label className="mr-6">
        {/* The first option carries the id, so the error summary link lands here. */}
        <input id={id} type="radio" name={id} checked={value === true} onChange={() => onChange(true)} /> Yes
      </label>
      <label>
        <input type="radio" name={id} checked={value === false} onChange={() => onChange(false)} /> No
      </label>
    </fieldset>
  )
}

export default YesNoField
