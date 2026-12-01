import { useEffect } from 'react'

// Sets the browser tab title, e.g. "My requests - MPFT Clinic Space".
// Pages with form errors start the title with "Error: " (NHS error summary guidance).
export function usePageTitle(title: string) {
  useEffect(() => {
    document.title = `${title} - MPFT Clinic Space`
  }, [title])
}
