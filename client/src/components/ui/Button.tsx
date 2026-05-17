import { forwardRef, type ButtonHTMLAttributes } from 'react'
import { motion, type HTMLMotionProps } from 'framer-motion'

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger'

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant
  fullWidth?: boolean
}

const cls: Record<Variant, string> = {
  primary:
    'bg-blue-600 text-white hover:bg-blue-700 dark:bg-blue-500 dark:hover:bg-blue-600 focus:ring-blue-500',
  secondary:
    'bg-neutral-200 text-neutral-800 hover:bg-neutral-300 dark:bg-slate-700 dark:text-slate-200 dark:hover:bg-slate-600 focus:ring-neutral-400',
  ghost:
    'bg-transparent hover:bg-neutral-100 dark:hover:bg-slate-700 dark:text-slate-300 focus:ring-neutral-300',
  danger:
    'bg-red-600 text-white hover:bg-red-700 dark:bg-red-500 dark:hover:bg-red-600 focus:ring-red-500',
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className, variant = 'primary', fullWidth, ...p }, ref) => {
    return (
      <button
        ref={ref}
        className={[
          'rounded-lg px-4 py-2 text-sm font-medium transition-all duration-150',
          'focus:ring-2 focus:ring-offset-2 dark:focus:ring-offset-slate-900',
          'disabled:opacity-50 disabled:cursor-not-allowed',
          'active:scale-[0.97]',
          cls[variant],
          fullWidth && 'w-full',
          className,
        ]
          .filter(Boolean)
          .join(' ')}
        {...p}
      />
    )
  }
)

Button.displayName = 'Button'

/* Animated button variant using framer-motion for special use cases */
export function MotionButton({
  variant = 'primary',
  fullWidth,
  className,
  children,
  ...props
}: ButtonProps & Omit<HTMLMotionProps<'button'>, keyof ButtonProps>) {
  return (
    <motion.button
      whileHover={{ scale: 1.02 }}
      whileTap={{ scale: 0.97 }}
      transition={{ type: 'spring', stiffness: 400, damping: 25 }}
      className={[
        'rounded-lg px-4 py-2 text-sm font-medium transition-colors duration-150',
        'focus:ring-2 focus:ring-offset-2 dark:focus:ring-offset-slate-900',
        'disabled:opacity-50 disabled:cursor-not-allowed',
        cls[variant],
        fullWidth && 'w-full',
        className,
      ]
        .filter(Boolean)
        .join(' ')}
      {...(props as HTMLMotionProps<'button'>)}
    >
      {children}
    </motion.button>
  )
}
