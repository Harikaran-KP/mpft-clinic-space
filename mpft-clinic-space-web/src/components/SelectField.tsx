import type { SelectHTMLAttributes } from 'react'

type Props = SelectHTMLAttributes<HTMLSelectElement> & {
  id: string
  label: string
  error?: string
  options: { value: number | string; label: string }[]
  placeholder?: string
}

function SelectField({ id, label, error, options, placeholder = 'Select', ...selectProps }: Props) {
  const errorId = `${id}-error`

  return (
    <div className="mb-6">
      <label htmlFor={id} className="mb-1 block font-bold">{label}</label>
      {error && (
        <p id={errorId} className="mb-1 font-bold text-nhs-red">
          <span className="sr-only">Error: </span>{error}
        </p>
      )}
      <select
        id={id}
        aria-describedby={error ? errorId : undefined}
        aria-invalid={error ? true : undefined}
        className={`h-10 w-full border-2 bg-white px-3 py-1 ${error ? 'border-nhs-red' : 'border-nhs-input-border'}`}
        {...selectProps}
      >
        <option value="">{placeholder}</option>
        {options.map((option) => (
          <option key={option.value} value={option.value}>{option.label}</option>
        ))}
      </select>
    </div>
  )
}

export default SelectField
