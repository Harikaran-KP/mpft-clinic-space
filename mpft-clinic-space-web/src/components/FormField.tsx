import type { InputHTMLAttributes } from 'react'

type Props = InputHTMLAttributes<HTMLInputElement> & {
  id: string
  label: string
  hint?: string
  error?: string
}

function FormField({ id, label, hint, error, ...inputProps }: Props) {
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const describedBy = [hint && hintId, error && errorId].filter(Boolean).join(' ') || undefined

  return (
    <div className="mb-6">
      <label htmlFor={id} className="mb-1 block font-bold">{label}</label>
      {hint && <p id={hintId} className="mb-1 text-nhs-secondary-text">{hint}</p>}
      {error && (
        <p id={errorId} className="mb-1 font-bold text-nhs-red">
          <span className="sr-only">Error: </span>{error}
        </p>
      )}
      <input
        id={id}
        aria-describedby={describedBy}
        aria-invalid={error ? true : undefined}
        className={`h-10 w-full border-2 bg-white px-3 py-1 ${error ? 'border-nhs-red' : 'border-nhs-input-border'}`}
        {...inputProps}
      />
    </div>
  )
}

export default FormField
