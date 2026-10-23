import { useEffect, useState } from 'react'
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, XAxis, YAxis } from 'recharts'
import {
  getByAuthor,
  getByChangeType,
  getByCriticality,
  getByDay,
  getByModule,
  getSummary,
  type CountByAuthor,
  type CountByChangeType,
  type CountByCriticality,
  type CountByDay,
  type CountByModule,
  type DashboardSummary,
} from '@/api/dashboard'
import type { Criticality } from '@/api/types'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import {
  ChartContainer,
  ChartTooltip,
  ChartTooltipContent,
  type ChartConfig,
} from '@/components/ui/chart'
import { Skeleton } from '@/components/ui/skeleton'
import { useCurrentRepository } from '@/context/current-repository'
import { cn } from '@/lib/utils'

const periods = [
  { days: 7, label: '7 dias' },
  { days: 30, label: '30 dias' },
  { days: 90, label: '90 dias' },
]

const criticalityColors: Record<Criticality, string> = {
  Low: '#94a3b8',
  Medium: '#fbbf24',
  High: '#fb923c',
  Critical: '#f87171',
}

const criticalityLabels: Record<Criticality, string> = {
  Low: 'Baixa',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Critica',
}

const primaryColor = 'var(--primary)'

const commitsChartConfig = {
  count: { label: 'Commits', color: primaryColor },
} satisfies ChartConfig

type DashboardData = {
  summary: DashboardSummary
  byCriticality: CountByCriticality[]
  byChangeType: CountByChangeType[]
  byAuthor: CountByAuthor[]
  byModule: CountByModule[]
  byDay: CountByDay[]
}

export function DashboardPage() {
  const { current } = useCurrentRepository()
  const [periodDays, setPeriodDays] = useState(30)

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Dashboard</h2>
          <p className="text-sm text-muted-foreground">
            Visao geral das mudancas no periodo.
          </p>
        </div>

        <div className="flex gap-1 rounded-lg border p-1">
          {periods.map((period) => (
            <Button
              key={period.days}
              size="sm"
              variant={periodDays === period.days ? 'secondary' : 'ghost'}
              onClick={() => setPeriodDays(period.days)}
            >
              {period.label}
            </Button>
          ))}
        </div>
      </div>

      {current ? (
        // key: trocar repositorio ou periodo remonta o conteudo e busca tudo de novo
        <DashboardContent
          key={`${current.id}-${periodDays}`}
          repositoryId={current.id}
          periodDays={periodDays}
        />
      ) : (
        <p className="text-sm text-muted-foreground">Nenhum repositorio selecionado.</p>
      )}
    </div>
  )
}

type DashboardContentProps = {
  repositoryId: number
  periodDays: number
}

function DashboardContent({ repositoryId, periodDays }: DashboardContentProps) {
  const [data, setData] = useState<DashboardData | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    const from = startOfPeriod(periodDays).toISOString()
    const filter = { repositoryId, from }

    // as seis consultas saem juntas; a tela so aparece quando todas voltam
    Promise.all([
      getSummary(filter, controller.signal),
      getByCriticality(filter, controller.signal),
      getByChangeType(filter, controller.signal),
      getByAuthor(filter, controller.signal),
      getByModule(filter, controller.signal),
      getByDay(filter, controller.signal),
    ])
      .then(([summary, byCriticality, byChangeType, byAuthor, byModule, byDay]) =>
        setData({ summary, byCriticality, byChangeType, byAuthor, byModule, byDay }),
      )
      .catch((e: Error) => {
        if (e.name !== 'AbortError') setError(e.message)
      })

    return () => controller.abort()
  }, [repositoryId, periodDays])

  if (error) {
    return (
      <Card className="border-destructive/40">
        <CardContent className="text-sm text-destructive">
          Erro ao carregar o dashboard: {error}
        </CardContent>
      </Card>
    )
  }

  if (!data) {
    return (
      <div className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {[0, 1, 2, 3].map((i) => (
            <Skeleton key={i} className="h-24 rounded-xl" />
          ))}
        </div>
        <Skeleton className="h-72 rounded-xl" />
      </div>
    )
  }

  const { summary } = data
  const days = fillMissingDays(data.byDay, periodDays)

  return (
    <div className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard label="Commits" value={summary.totalCommits}>
          {summary.analyzedCommits} analisados
          {summary.pendingCommits > 0 && ` · ${summary.pendingCommits} na fila`}
        </StatCard>

        <StatCard label="Breaking changes" value={summary.breakingChanges}>
          {percent(summary.breakingChanges, summary.analyzedCommits)} dos analisados
        </StatCard>

        <StatCard label="Linhas alteradas" value={summary.additions + summary.deletions}>
          <span className="text-emerald-400">+{summary.additions}</span>{' '}
          <span className="text-red-400">-{summary.deletions}</span> · {summary.changedFiles}{' '}
          arquivos
        </StatCard>

        <StatCard
          label="Falhas na analise"
          value={summary.failedCommits}
          valueClassName={summary.failedCommits > 0 ? 'text-red-400' : undefined}
        >
          {summary.failedCommits > 0 ? 'commits que precisam de atencao' : 'nenhuma falha'}
        </StatCard>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="text-sm">Commits por dia</CardTitle>
        </CardHeader>

        <CardContent>
          <ChartContainer config={commitsChartConfig} className="h-56 w-full">
            <AreaChart data={days} margin={{ left: -20, right: 8 }}>
              <defs>
                <linearGradient id="fillCommits" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor={primaryColor} stopOpacity={0.5} />
                  <stop offset="95%" stopColor={primaryColor} stopOpacity={0.05} />
                </linearGradient>
              </defs>
              <CartesianGrid vertical={false} />
              <XAxis
                dataKey="day"
                tickLine={false}
                axisLine={false}
                minTickGap={24}
                tickFormatter={formatDay}
              />
              <YAxis allowDecimals={false} tickLine={false} axisLine={false} />
              <ChartTooltip
                content={<ChartTooltipContent labelFormatter={(value) => formatDay(String(value))} />}
              />
              <Area
                dataKey="count"
                type="monotone"
                stroke={primaryColor}
                strokeWidth={2}
                fill="url(#fillCommits)"
              />
            </AreaChart>
          </ChartContainer>
        </CardContent>
      </Card>

      <div className="grid gap-4 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="text-sm">Por criticidade</CardTitle>
          </CardHeader>

          <CardContent>
            {data.byCriticality.length === 0 ? (
              <EmptyChart />
            ) : (
              <ChartContainer config={commitsChartConfig} className="h-48 w-full">
                <BarChart
                  data={data.byCriticality.map((x) => ({
                    ...x,
                    label: criticalityLabels[x.criticality],
                  }))}
                  margin={{ left: -20 }}
                >
                  <CartesianGrid vertical={false} />
                  <XAxis dataKey="label" tickLine={false} axisLine={false} />
                  <YAxis allowDecimals={false} tickLine={false} axisLine={false} />
                  <ChartTooltip content={<ChartTooltipContent hideIndicator />} />
                  <Bar dataKey="count" radius={4}>
                    {/* uma cor por nivel, a mesma dos badges da listagem */}
                    {data.byCriticality.map((x) => (
                      <Cell key={x.criticality} fill={criticalityColors[x.criticality]} />
                    ))}
                  </Bar>
                </BarChart>
              </ChartContainer>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="text-sm">Por tipo de mudanca</CardTitle>
          </CardHeader>

          <CardContent>
            {data.byChangeType.length === 0 ? (
              <EmptyChart />
            ) : (
              <ChartContainer config={commitsChartConfig} className="h-48 w-full">
                <BarChart data={data.byChangeType} layout="vertical" margin={{ left: 8 }}>
                  <CartesianGrid horizontal={false} />
                  <XAxis type="number" allowDecimals={false} tickLine={false} axisLine={false} />
                  <YAxis
                    type="category"
                    dataKey="changeType"
                    tickLine={false}
                    axisLine={false}
                    width={88}
                  />
                  <ChartTooltip content={<ChartTooltipContent hideIndicator />} />
                  <Bar dataKey="count" fill={primaryColor} radius={4} />
                </BarChart>
              </ChartContainer>
            )}
          </CardContent>
        </Card>

        <RankingCard
          title="Autores mais ativos"
          items={data.byAuthor.map((x) => ({ label: x.author, count: x.count }))}
        />

        <RankingCard
          title="Modulos mais alterados"
          items={data.byModule.map((x) => ({ label: x.module, count: x.count }))}
        />
      </div>
    </div>
  )
}

type StatCardProps = {
  label: string
  value: number
  valueClassName?: string
  children: React.ReactNode
}

function StatCard({ label, value, valueClassName, children }: StatCardProps) {
  return (
    <Card>
      <CardContent className="space-y-1">
        <p className="text-xs text-muted-foreground">{label}</p>
        <p className={cn('text-2xl font-semibold tracking-tight', valueClassName)}>
          {value.toLocaleString('pt-BR')}
        </p>
        <p className="text-xs text-muted-foreground">{children}</p>
      </CardContent>
    </Card>
  )
}

type RankingCardProps = {
  title: string
  items: { label: string; count: number }[]
}

/** Lista com barra proporcional ao maior valor. */
function RankingCard({ title, items }: RankingCardProps) {
  const max = Math.max(...items.map((x) => x.count), 1)

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-sm">{title}</CardTitle>
      </CardHeader>

      <CardContent>
        {items.length === 0 ? (
          <EmptyChart />
        ) : (
          <ul className="space-y-3">
            {items.map((item) => (
              <li key={item.label} className="space-y-1.5">
                <div className="flex justify-between text-sm">
                  <span className="truncate">{item.label}</span>
                  <span className="text-muted-foreground tabular-nums">{item.count}</span>
                </div>
                <div className="h-1.5 rounded-full bg-muted">
                  <div
                    className="h-full rounded-full bg-primary"
                    style={{ width: `${(item.count / max) * 100}%` }}
                  />
                </div>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  )
}

function EmptyChart() {
  return <p className="py-10 text-center text-sm text-muted-foreground">Sem dados no periodo.</p>
}

/** Meia-noite de (hoje - dias + 1), pra incluir o dia de hoje no periodo. */
function startOfPeriod(days: number) {
  const date = new Date()
  date.setHours(0, 0, 0, 0)
  date.setDate(date.getDate() - days + 1)
  return date
}

/** A API so devolve dias com commit; o grafico precisa dos dias vazios tambem. */
function fillMissingDays(byDay: CountByDay[], periodDays: number) {
  const counts = new Map(byDay.map((x) => [x.day, x.count]))
  const start = startOfPeriod(periodDays)

  return Array.from({ length: periodDays }, (_, i) => {
    const date = new Date(start)
    date.setDate(start.getDate() + i)
    const day = toIsoDay(date)
    return { day, count: counts.get(day) ?? 0 }
  })
}

function toIsoDay(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

/** "2026-10-23" vira "23/10". */
function formatDay(isoDay: string) {
  const [, month, day] = isoDay.split('-')
  return `${day}/${month}`
}

function percent(part: number, total: number) {
  if (total === 0) return '0%'
  return `${Math.round((part / total) * 100)}%`
}
