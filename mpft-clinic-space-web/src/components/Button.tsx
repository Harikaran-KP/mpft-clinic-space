import type { ButtonHTMLAttributes } from 'react'

type Variant = 'primary' | 'secondary' | 'danger'
type Props = ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }

// Every button has a 2px border, so primary, secondary and danger buttons are the same height.
const styles: Record<Variant, string> = {
  primary: 'border-nhs-green bg-nhs-green text-white hover:bg-green-800',
  // NHS secondary button: transparent with a blue border.
  secondary: 'border-nhs-blue bg-transparent text-nhs-blue hover:bg-white',
  danger: 'border-nhs-red bg-nhs-red text-white hover:bg-red-800',
}

function Button({ variant = 'primary', className = '', ...props }: Props) {
  return <button className={`rounded border-2 px-5 py-2 font-bold ${styles[variant]} ${className}`} {...props} />
}

export default Button
