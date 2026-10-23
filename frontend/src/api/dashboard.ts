import { apiGet } from './client'
import type { ChangeType, Criticality } from './types'

export type DashboardSummary = {
  totalCommits: number
  analyzedCommits: number
  pendingCommits: number
  failedCommits: number
  breakingChanges: number
  additions: number
  deletions: number
  changedFiles: number
}

export type CountByCriticality = { criticality: Criticality; count: number }
export type CountByChangeType = { changeType: ChangeType; count: number }
export type CountByAuthor = { author: string; count: number }
export type CountByModule = { module: string; count: number }
/** day vem como "2026-10-23" */
export type CountByDay = { day: string; count: number }

/** Recorte comum a todos os endpoints do dashboard. */
export type DashboardFilter = {
  repositoryId: number
  from: string
  to?: string
}

export function getSummary(filter: DashboardFilter, signal?: AbortSignal) {
  return apiGet<DashboardSummary>('/api/dashboard/summary', filter, signal)
}

export function getByCriticality(filter: DashboardFilter, signal?: AbortSignal) {
  return apiGet<CountByCriticality[]>('/api/dashboard/by-criticality', filter, signal)
}

export function getByChangeType(filter: DashboardFilter, signal?: AbortSignal) {
  return apiGet<CountByChangeType[]>('/api/dashboard/by-change-type', filter, signal)
}

export function getByAuthor(filter: DashboardFilter, signal?: AbortSignal) {
  return apiGet<CountByAuthor[]>('/api/dashboard/by-author', { ...filter, top: 5 }, signal)
}

export function getByModule(filter: DashboardFilter, signal?: AbortSignal) {
  return apiGet<CountByModule[]>('/api/dashboard/by-module', { ...filter, top: 5 }, signal)
}

/** Fuso do navegador, ex: "America/Sao_Paulo". */
const browserTimeZone = Intl.DateTimeFormat().resolvedOptions().timeZone

export function getByDay(filter: DashboardFilter, signal?: AbortSignal) {
  // o backend agrupa os dias nesse fuso: sem ele, commit das 22h cairia no dia seguinte (UTC)
  return apiGet<CountByDay[]>(
    '/api/dashboard/by-day',
    { ...filter, timeZone: browserTimeZone },
    signal,
  )
}
