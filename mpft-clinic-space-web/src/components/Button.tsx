import type { ButtonHTMLAttributes } from 'react'

type Variant = 'primary' | 'secondary' | 'danger'
type Props = ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }

// A button that is waiting for the API (disabled) turns darker with yellow text and shows a wait cursor.
// Every button has a 2px border, so primary, secondary and danger buttons are the same height.
const styles: Record<Variant, string> = {
  primary: 'border-nhs-green bg-nhs-green text-white hover:bg-green-800 disabled:border-nhs-dark-green disabled:bg-nhs-dark-green disabled:text-nhs-yellow',
  // NHS secondary button: transparent with a blue border.
  secondary: 'border-nhs-blue bg-transparent text-nhs-blue hover:bg-white disabled:text-nhs-dark-blue',
  danger: 'border-nhs-red bg-nhs-red text-white hover:bg-red-800 disabled:border-nhs-dark-red disabled:bg-nhs-dark-red disabled:text-nhs-yellow',
}

function Button({ variant = 'primary', className = '', ...props }: Props) {
  return <button className={`cursor-pointer rounded border-2 disabled:cursor-wait px-5 py-2 font-bold ${styles[variant]} ${className}`} {...props} />
}

export default Button
