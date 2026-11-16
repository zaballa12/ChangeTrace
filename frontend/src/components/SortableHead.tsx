import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react'
import { TableHead } from '@/components/ui/table'
import { nextSort, type Sort } from '@/lib/sort'
import { cn } from '@/lib/utils'

type SortableHeadProps = {
  label: string
  column: string
  sort: Sort
  onSort: (sort: Sort) => void
  className?: string
}

export function SortableHead({ label, column, sort, onSort, className }: SortableHeadProps) {
  const active = sort !== null && sort.by === column
  const Icon = !active ? ArrowUpDown : sort.desc ? ArrowDown : ArrowUp
  const alignRight = className?.includes('text-right')

  let ariaSort: 'ascending' | 'descending' | 'none' = 'none'
  if (active) ariaSort = sort.desc ? 'descending' : 'ascending'

  return (
    <TableHead className={className} aria-sort={ariaSort}>
      <button
        type="button"
        onClick={() => onSort(nextSort(sort, column))}
        className={cn(
          'inline-flex items-center gap-1 rounded-sm hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none',
          alignRight && 'flex-row-reverse',
          !active && 'text-foreground/90',
        )}
      >
        {label}
        <Icon className={cn('size-3.5', active ? 'text-foreground' : 'text-muted-foreground/60')} />
      </button>
    </TableHead>
  )
}
