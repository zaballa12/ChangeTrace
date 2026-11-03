import { CircleCheck, FilePen, FlaskConical, GitBranch, Tag } from 'lucide-react'
import type { ReleaseStatus } from '@/api/releases'
import { Badge } from '@/components/ui/badge'
import { cn } from '@/lib/utils'

type BadgeSize = 'sm' | 'md'

const sizeClasses: Record<BadgeSize, string> = {
  sm: 'h-6 px-2.5 text-xs font-semibold',
  md: 'h-7 px-3 text-sm font-semibold',
}

/** Situacao da release: rascunho (so no ChangeTrace) ou publicada (no GitHub). */
export function ReleaseStatusBadge({ value, size = 'sm' }: { value: ReleaseStatus; size?: BadgeSize }) {
  if (value === 'Draft') {
    return (
      <Badge className={cn('gap-1.5 border-transparent bg-zinc-600 text-white', sizeClasses[size])}>
        <FilePen className={size === 'md' ? 'size-4' : 'size-3.5'} />
        Rascunho
      </Badge>
    )
  }

  return (
    <Badge className={cn('gap-1.5 border-transparent bg-emerald-600 text-white', sizeClasses[size])}>
      <CircleCheck className={size === 'md' ? 'size-4' : 'size-3.5'} />
      Publicada
    </Badge>
  )
}

/** Versao de teste, que nao e de producao. */
export function PrereleaseBadge({ size = 'sm' }: { size?: BadgeSize }) {
  return (
    <Badge className={cn('gap-1.5 border-transparent bg-amber-400 text-amber-950', sizeClasses[size])}>
      <FlaskConical className={size === 'md' ? 'size-4' : 'size-3.5'} />
      Pré-release
    </Badge>
  )
}

/** Tag da versao (ex: 2.26.9.1), usada nas listas de commits. */
export function ReleaseTagBadge({ tag }: { tag: string }) {
  return (
    <Badge variant="outline" className="h-6 gap-1 px-2 font-mono text-xs">
      <Tag className="size-3" />
      {tag}
    </Badge>
  )
}

/** No lugar da tag, quando o commit ainda nao saiu em nenhuma versao. */
export function DevelopmentBadge() {
  return (
    <Badge variant="outline" className="h-6 gap-1 border-primary/40 px-2 text-xs text-primary">
      <GitBranch className="size-3" />
      Desenvolvimento
    </Badge>
  )
}
