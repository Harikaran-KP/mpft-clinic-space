import { useEffect, useRef } from 'react'

type Props = { errors: { id: string; message: string }[] }

function ErrorSummary({ errors }: Props) {
  const ref = useRef<HTMLDivElement>(null)

  // Move keyboard focus to the summary when errors appear (NHS pattern). Typing in a field does not
  // change the messages, so this does not steal focus while the user types.
  const messages = errors.map((e) => e.message).join('|')
  useEffect(() => {
    if (messages) ref.current?.focus()
  }, [messages])

  if (errors.length === 0) return null

  return (
    <div ref={ref} tabIndex={-1} role="alert" className="mb-6 border-4 border-nhs-red bg-white p-4">
      <h2 className="mb-2 text-lg font-bold">There is a problem</h2>
      <ul className="list-disc pl-5">
        {errors.map((e) => (
          <li key={e.id}>
            <a href={`#${e.id}`} className="font-bold text-nhs-red underline">{e.message}</a>
          </li>
        ))}
      </ul>
    </div>
  )
}

export default ErrorSummary
