import { type HTMLAttributes } from 'react'

interface CardProps extends HTMLAttributes<HTMLDivElement> {
  padding?: 'none' | 'sm' | 'md'
}

const paddingMap = { none: '', sm: 'p-3', md: 'p-4' }

export function Card({ className = '', padding = 'md', children, ...props }: CardProps) {
  return (
    <div
      className={`rounded-xl border border-[var(--color-card-border)] bg-[var(--color-card-bg)] shadow-sm transition-colors duration-200 ${paddingMap[padding]} ${className}`}
      {...props}
    >
      {children}
    </div>
  )
}

export function CardHeader({ className = '', children, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={`border-b border-[var(--color-border-light)] pb-3 text-lg font-semibold text-[var(--color-text-primary)] ${className}`}
      {...props}
    >
      {children}
    </div>
  )
}
