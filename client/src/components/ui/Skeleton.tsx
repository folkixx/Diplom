interface SkeletonProps {
  className?: string
  width?: string | number
  height?: string | number
  rounded?: 'sm' | 'md' | 'lg' | 'full'
}

const roundedMap = { sm: 'rounded', md: 'rounded-lg', lg: 'rounded-xl', full: 'rounded-full' }

export function Skeleton({ className = '', width, height, rounded = 'md' }: SkeletonProps) {
  return (
    <div
      className={`skeleton ${roundedMap[rounded]} ${className}`}
      style={{ width, height }}
      aria-hidden="true"
    />
  )
}

export function SkeletonText({ lines = 3, className = '' }: { lines?: number; className?: string }) {
  return (
    <div className={`space-y-2 ${className}`} aria-hidden="true">
      {Array.from({ length: lines }).map((_, i) => (
        <div
          key={i}
          className="skeleton h-4 rounded"
          style={{ width: i === lines - 1 ? '60%' : '100%' }}
        />
      ))}
    </div>
  )
}

export function SkeletonCard({ className = '' }: { className?: string }) {
  return (
    <div className={`rounded-xl border border-[var(--color-card-border)] bg-[var(--color-card-bg)] p-4 ${className}`} aria-hidden="true">
      <div className="skeleton mb-3 h-5 w-3/4 rounded" />
      <div className="space-y-2">
        <div className="skeleton h-3 w-full rounded" />
        <div className="skeleton h-3 w-2/3 rounded" />
      </div>
    </div>
  )
}

export function SkeletonColumn({ className = '' }: { className?: string }) {
  return (
    <div className={`w-72 shrink-0 ${className}`} aria-hidden="true">
      <div className="skeleton mb-0 h-10 rounded-t-xl" />
      <div className="space-y-2 rounded-b-xl border border-t-0 border-[var(--color-border)] bg-[var(--color-surface-alt)] p-2">
        <SkeletonCard />
        <SkeletonCard />
        <div className="skeleton h-8 w-full rounded" />
      </div>
    </div>
  )
}
