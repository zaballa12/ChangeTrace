import type { Repository } from '@/api/types'
import { cn } from '@/lib/utils'

type RepositoryIconProps = {
  repository: Repository
  size?: string
}

export function RepositoryIcon({ repository, size = 'size-7' }: RepositoryIconProps) {
  if (repository.iconUrl) {
    return (
      <img
        src={repository.iconUrl}
        alt=""
        className={cn(size, 'shrink-0 rounded-md object-cover')}
      />
    )
  }

  return (
    <span
      className={cn(
        size,
        'flex shrink-0 items-center justify-center rounded-md bg-muted text-[10px] font-semibold text-muted-foreground uppercase',
      )}
    >
      {repository.name.slice(0, 2)}
    </span>
  )
}
