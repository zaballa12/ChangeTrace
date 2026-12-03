import { useState } from 'react'
import type { ChangeType, CommitStatus, Criticality } from '@/api/types'
import { DatePicker } from '@/components/DatePicker'
import {
  changeTypeDescriptions,
  commitStatusLabels,
  criticalityDescriptions,
  criticalityLabels,
} from '@/lib/commit-classification'
import { FilterCard } from '@/components/FilterCard'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import { emptyCommitFilters, type CommitFilterValues } from '@/lib/commit-filters'
import { describePeriod } from '@/lib/period'

const ALL = 'all'
const changeTypes = Object.keys(changeTypeDescriptions) as ChangeType[]
const criticalities = Object.keys(criticalityDescriptions) as Criticality[]
const statuses = Object.keys(commitStatusLabels) as CommitStatus[]

type CommitFiltersProps = {
  applied: CommitFilterValues
  onApply: (filters: CommitFilterValues) => void
}

export function CommitFilters({ applied, onApply }: CommitFiltersProps) {
  // rascunho: o que esta nos campos so vira filtro ao clicar em Filtrar
  const [draft, setDraft] = useState(applied)

  function change<K extends keyof CommitFilterValues>(key: K, value: CommitFilterValues[K]) {
    setDraft((current) => ({ ...current, [key]: value }))
  }

  // onApply recebe sempre um objeto novo: filtro igual ao anterior tambem refaz a busca
  function clear() {
    setDraft(emptyCommitFilters)
    onApply({ ...emptyCommitFilters })
  }

  return (
    <FilterCard
      chips={describeActive(applied)}
      onApply={() => onApply({ ...draft })}
      onClear={clear}
    >
      <div className="space-y-1.5">
        <Label htmlFor="filterFrom">De</Label>
        <DatePicker
          id="filterFrom"
          value={draft.from}
          onChange={(v) => change('from', v)}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterTo">Até</Label>
        <DatePicker
          id="filterTo"
          value={draft.to}
          onChange={(v) => change('to', v)}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterAuthor">Autor</Label>
        <Input
          id="filterAuthor"
          placeholder="Parte do nome"
          value={draft.author}
          onChange={(e) => change('author', e.target.value)}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterType">Tipo</Label>
        <Select
          value={draft.changeType || ALL}
          onValueChange={(v) => change('changeType', v === ALL ? '' : (v as ChangeType))}
        >
          <SelectTrigger id="filterType" className="w-full">
            <SelectValue>{(v: string) => (v === ALL ? 'Todos' : v)}</SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL}>Todos</SelectItem>
            {changeTypes.map((type) => (
              <SelectItem key={type} value={type}>
                {type}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterCriticality">Criticidade</Label>
        <Select
          value={draft.criticality || ALL}
          onValueChange={(v) =>
            change('criticality', v === ALL ? '' : (v as Criticality))
          }
        >
          <SelectTrigger id="filterCriticality" className="w-full">
            <SelectValue>
              {(v: string) => (v === ALL ? 'Todas' : criticalityLabels[v as Criticality])}
            </SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL}>Todas</SelectItem>
            {criticalities.map((level) => (
              <SelectItem key={level} value={level}>
                {criticalityLabels[level]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterModule">Módulo</Label>
        <Input
          id="filterModule"
          placeholder="Nome exato do módulo"
          value={draft.module}
          onChange={(e) => change('module', e.target.value)}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="filterStatus">Status da análise</Label>
        <Select
          value={draft.status || ALL}
          onValueChange={(v) => change('status', v === ALL ? '' : (v as CommitStatus))}
        >
          <SelectTrigger id="filterStatus" className="w-full">
            <SelectValue>
              {(v: string) => (v === ALL ? 'Todos' : commitStatusLabels[v as CommitStatus])}
            </SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL}>Todos</SelectItem>
            {statuses.map((status) => (
              <SelectItem key={status} value={status}>
                {commitStatusLabels[status]}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>
    </FilterCard>
  )
}

function describeActive(filters: CommitFilterValues) {
  const chips: string[] = []
  const period = describePeriod(filters.from, filters.to)

  if (period) chips.push(period)

  if (filters.author) chips.push(`autor: ${filters.author}`)
  if (filters.changeType) chips.push(filters.changeType)
  if (filters.criticality) {
    chips.push(`criticidade ${criticalityLabels[filters.criticality].toLowerCase()}`)
  }
  if (filters.module) chips.push(`módulo: ${filters.module}`)
  if (filters.status) chips.push(commitStatusLabels[filters.status])

  return chips
}
