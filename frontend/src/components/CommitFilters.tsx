import { useState } from 'react'
import { ChevronRight, Filter, X } from 'lucide-react'
import type { ChangeType, CommitStatus, Criticality } from '@/api/types'
import {
  changeTypeDescriptions,
  commitStatusLabels,
  criticalityDescriptions,
  criticalityLabels,
} from '@/lib/commit-classification'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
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
import { cn } from '@/lib/utils'

const ALL = 'all'
const changeTypes = Object.keys(changeTypeDescriptions) as ChangeType[]
const criticalities = Object.keys(criticalityDescriptions) as Criticality[]
const statuses = Object.keys(commitStatusLabels) as CommitStatus[]

type CommitFiltersProps = {
  applied: CommitFilterValues
  onApply: (filters: CommitFilterValues) => void
}

export function CommitFilters({ applied, onApply }: CommitFiltersProps) {
  const [open, setOpen] = useState(true)
  // rascunho: o que esta nos campos so vira filtro ao clicar em Filtrar
  const [draft, setDraft] = useState(applied)

  function change<K extends keyof CommitFilterValues>(key: K, value: CommitFilterValues[K]) {
    setDraft((current) => ({ ...current, [key]: value }))
  }

  // sempre um objeto novo: filtro igual ao anterior tambem refaz a busca
  function apply(event: React.FormEvent) {
    event.preventDefault()
    onApply({ ...draft })
    setOpen(false)
  }

  function clear() {
    setDraft(emptyCommitFilters)
    onApply({ ...emptyCommitFilters })
  }

  const activeChips = describeActive(applied)

  return (
    <Card className="gap-0 py-0">
      <button
        type="button"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
        className="flex items-center gap-2.5 px-4 py-3 text-left text-sm font-medium"
      >
        <Filter className="size-4 text-muted-foreground" />
        Filtros

        {/* recolhido, mostra o que esta filtrando */}
        {!open && activeChips.length > 0 && (
          <span className="flex flex-wrap gap-1.5">
            {activeChips.map((chip) => (
              <Badge key={chip} variant="secondary" className="font-normal">
                {chip}
              </Badge>
            ))}
          </span>
        )}

        <ChevronRight
          className={cn(
            'ml-auto size-4 text-muted-foreground transition-transform duration-200',
            open && 'rotate-90',
          )}
        />
      </button>

      {open && (
        <CardContent className="border-t py-4">
          <form onSubmit={apply} className="space-y-4">
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              <div className="space-y-1.5">
                <Label htmlFor="filterFrom">De</Label>
                <Input
                  id="filterFrom"
                  type="date"
                  value={draft.from}
                  onChange={(e) => change('from', e.target.value)}
                />
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="filterTo">Até</Label>
                <Input
                  id="filterTo"
                  type="date"
                  value={draft.to}
                  onChange={(e) => change('to', e.target.value)}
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
            </div>

            <div className="flex gap-2">
              <Button type="submit">
                <Filter />
                Filtrar
              </Button>
              <Button type="button" variant="ghost" onClick={clear}>
                <X />
                Limpar
              </Button>
            </div>
          </form>
        </CardContent>
      )}
    </Card>
  )
}

function describeActive(filters: CommitFilterValues) {
  const chips: string[] = []
  const formatDay = (isoDay: string) => isoDay.split('-').reverse().join('/')

  if (filters.from && filters.to) chips.push(`${formatDay(filters.from)} a ${formatDay(filters.to)}`)
  else if (filters.from) chips.push(`desde ${formatDay(filters.from)}`)
  else if (filters.to) chips.push(`até ${formatDay(filters.to)}`)

  if (filters.author) chips.push(`autor: ${filters.author}`)
  if (filters.changeType) chips.push(filters.changeType)
  if (filters.criticality) {
    chips.push(`criticidade ${criticalityLabels[filters.criticality].toLowerCase()}`)
  }
  if (filters.module) chips.push(`módulo: ${filters.module}`)
  if (filters.status) chips.push(commitStatusLabels[filters.status])

  return chips
}
