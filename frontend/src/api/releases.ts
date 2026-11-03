import { apiGet } from './client'
import type { CountByAuthor, CountByChangeType, CountByCriticality, CountByModule } from './dashboard'
import type { ChangeType, CommitStatus, Criticality, PagedResult } from './types'

/** Rascunho existe só no ChangeTrace; publicada existe no GitHub. */
export type ReleaseStatus = 'Draft' | 'Published'

export type ReleaseListItem = {
  id: number
  tagName: string
  title: string | null
  status: ReleaseStatus
  isPrerelease: boolean
  createdAt: string
  publishedAt: string | null
  commits: number
  features: number
  improvements: number
  fixes: number
  breakingChanges: number
  /** commits ainda na fila de análise */
  pendingCommits: number
}

export type ReleaseSummary = {
  commits: number
  analyzedCommits: number
  pendingCommits: number
  failedCommits: number
  breakingChanges: number
  additions: number
  deletions: number
  changedFiles: number
  firstCommitAt: string | null
  /** do commit mais antigo até a publicação (rascunho: até agora) */
  cycleTimeDays: number | null
  byChangeType: CountByChangeType[]
  byCriticality: CountByCriticality[]
  topModules: CountByModule[]
  topAuthors: CountByAuthor[]
}

export type ReleaseCommit = {
  id: number
  commitSha: string
  message: string
  authorName: string | null
  commitTimestamp: string
  status: CommitStatus
  changeType: ChangeType | null
  criticality: Criticality | null
  isBreakingChange: boolean | null
  summary: string | null
}

export type ReleaseDetail = {
  id: number
  repositoryFullName: string
  tagName: string
  title: string | null
  notes: string | null
  status: ReleaseStatus
  isPrerelease: boolean
  authorLogin: string | null
  createdAt: string
  publishedAt: string | null
  /** página da release no GitHub; null no rascunho */
  gitHubUrl: string | null
  /** tag da release anterior: de onde começa o intervalo */
  previousTagName: string | null
  summary: ReleaseSummary
  commits: ReleaseCommit[]
}

/** O que ainda não saiu em nenhuma versão. */
export type UnreleasedSummary = {
  commits: number
  features: number
  improvements: number
  fixes: number
  breakingChanges: number
  pendingCommits: number
  latestCommitAt: string | null
}

export type ListReleasesParams = {
  repositoryId?: number
  page?: number
  pageSize?: number
  /** ISO 8601: publicadas a partir de */
  from?: string
  /** ISO 8601: publicadas até */
  to?: string
  status?: ReleaseStatus
  /** parte da tag ou do título */
  search?: string
}

export function listReleases(params: ListReleasesParams) {
  return apiGet<PagedResult<ReleaseListItem>>('/api/releases', params)
}

export function getRelease(id: number) {
  return apiGet<ReleaseDetail>(`/api/releases/${id}`)
}

export function getUnreleased(repositoryId: number) {
  return apiGet<UnreleasedSummary>('/api/releases/unreleased', { repositoryId })
}
