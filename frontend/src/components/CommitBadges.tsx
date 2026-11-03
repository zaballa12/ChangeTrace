import {
  CircleCheck,
  CircleDashed,
  CircleSlash,
  CircleX,
  Clock,
  Loader2,
  TriangleAlert,
  type LucideIcon,
} from 'lucide-react'
import type { ChangeType, CommitStatus, Criticality } from '@/api/types'
import { Badge } from '@/components/ui/badge'
import { criticalityLabels } from '@/lib/commit-classification'
import { cn } from '@/lib/utils'

// cor solida: o badge precisa saltar aos olhos na listagem.
// cores claras (ambar, ciano) levam texto escuro pra manter o contraste
const criticalityStyles: Record<Criticality, string> = {
  Low: 'bg-slate-500 text-white',
  Medium: 'bg-amber-400 text-amber-950',
  High: 'bg-orange-500 text-white',
  Critical: 'bg-red-600 text-white',
}

const changeTypeStyles: Record<ChangeType, string> = {
  Feature: 'bg-violet-500 text-white',
  Improvement: 'bg-sky-500 text-white',
  Fix: 'bg-teal-500 text-white',
  Refactor: 'bg-indigo-500 text-white',
  Performance: 'bg-cyan-400 text-cyan-950',
  Security: 'bg-rose-600 text-white',
  Chore: 'bg-zinc-500 text-white',
}

type BadgeSize = 'sm' | 'md'

const sizeClasses: Record<BadgeSize, string> = {
  sm: 'h-6 px-2.5 text-xs font-semibold',
  md: 'h-7 px-3 text-sm font-semibold',
}

export function CriticalityBadge({ value, size = 'sm' }: { value: Criticality; size?: BadgeSize }) {
  return (
    <Badge className={cn('border-transparent', criticalityStyles[value], sizeClasses[size])}>
      {criticalityLabels[value]}
    </Badge>
  )
}

export function ChangeTypeBadge({ value, size = 'sm' }: { value: ChangeType; size?: BadgeSize }) {
  return (
    <Badge className={cn('border-transparent', changeTypeStyles[value], sizeClasses[size])}>
      {value}
    </Badge>
  )
}

/** Alerta de breaking change. So aparece quando ha quebra: o caso normal nao ocupa espaco. */
export function BreakingChangeBadge({ size = 'sm' }: { size?: BadgeSize }) {
  return (
    <Badge className={cn('gap-1 border-transparent bg-red-600 text-white', sizeClasses[size])}>
      <TriangleAlert className={size === 'md' ? 'size-4' : 'size-3.5'} />
      Breaking change
    </Badge>
  )
}

/** Confianca da analise (0 a 1): verde a partir de 80%, ambar a partir de 50%, vermelho abaixo. */
export function ConfidenceIndicator({ value }: { value: number }) {
  const percent = Math.round(value * 100)

  const color =
    percent >= 80
      ? { text: 'text-emerald-300', bar: 'bg-emerald-400' }
      : percent >= 50
        ? { text: 'text-amber-300', bar: 'bg-amber-400' }
        : { text: 'text-red-300', bar: 'bg-red-400' }

  return (
    <div className="flex items-center gap-2.5">
      <span className={cn('font-semibold tabular-nums', color.text)}>{percent}%</span>
      <div className="h-1.5 w-20 rounded-full bg-muted">
        <div className={cn('h-full rounded-full', color.bar)} style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}

type StatusStyle = {
  label: string
  icon: LucideIcon
  className: string
  /** icone girando: o commit esta sendo analisado agora */
  spin?: boolean
}

// cor solida como tipo e criticidade: o status precisa ser visto de longe
const statusStyles: Record<CommitStatus, StatusStyle> = {
  Pending: {
    label: 'Na fila',
    icon: Clock,
    className: 'bg-slate-500 text-white',
  },
  Processing: {
    label: 'Analisando',
    icon: Loader2,
    className: 'bg-violet-600 text-white',
    spin: true,
  },
  Analyzed: {
    label: 'Analisado',
    icon: CircleCheck,
    className: 'bg-emerald-600 text-white',
  },
  Skipped: {
    label: 'Ignorado',
    icon: CircleSlash,
    className: 'bg-zinc-700 text-zinc-200',
  },
  Failed: {
    label: 'Falhou',
    icon: CircleX,
    className: 'bg-red-600 text-white',
  },
  NotAnalyzed: {
    label: 'Não analisado',
    icon: CircleDashed,
    className: 'bg-zinc-700 text-zinc-200',
  },
}

/** Situacao do commit na fila de analise, com icone e cor por estado. */
export function CommitStatusBadge({ value, size = 'sm' }: { value: CommitStatus; size?: BadgeSize }) {
  const style = statusStyles[value]
  const Icon = style.icon

  return (
    <Badge className={cn('gap-1.5 border-transparent', style.className, sizeClasses[size])}>
      <Icon className={cn(size === 'md' ? 'size-4' : 'size-3.5', style.spin && 'animate-spin')} />
      {style.label}
    </Badge>
  )
}
