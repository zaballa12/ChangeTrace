import { apiGet, apiSend } from './client'
import type { CountByAuthor, CountByChangeType, CountByCriticality, CountByModule } from './dashboard'
import type {
  ChangeType,
  CommitStatus,
  Criticality,
  PagedResult,
  QueueAnalysisResponse,
} from './types'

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
  pendingCommits: number
}

export type ReleaseSummary = {
  commits: number
  analyzedCommits: number
  pendingCommits: number
  failedCommits: number
  notAnalyzedCommits: number
  breakingChanges: number
  firstCommitAt: string | null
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
  target: string | null
  title: string | null
  notes: string | null
  status: ReleaseStatus
  isPrerelease: boolean
  authorLogin: string | null
  createdAt: string
  publishedAt: string | null
  gitHubUrl: string | null
  previousTagName: string | null
  summary: ReleaseSummary
  commits: ReleaseCommit[]
}

export type UnreleasedSummary = {
  commits: number
  features: number
  improvements: number
  fixes: number
  breakingChanges: number
  pendingCommits: number
  notAnalyzedCommits: number
  latestCommitAt: string | null
}

export type ListReleasesParams = {
  repositoryId?: number
  page?: number
  pageSize?: number
  from?: string
  to?: string
  status?: ReleaseStatus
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

export function listTags(repositoryId: number) {
  return apiGet<string[]>('/api/releases/tags', { repositoryId })
}

export type ReleasePreviewCommit = {
  commitSha: string
  message: string
  authorName: string | null
  commitTimestamp: string
  changeType: ChangeType | null
  alreadyInReleaseTag: string | null
}

export type ReleasePreview = {
  /** a tag já existe no GitHub: o target é ignorado */
  tagExists: boolean
  headRef: string
  commits: ReleasePreviewCommit[]
}

export function previewRelease(repositoryId: number, tagName: string, target: string | null) {
  return apiSend<ReleasePreview>('POST', '/api/releases/preview', { repositoryId, tagName, target })
}

export type SaveReleaseRequest = {
  tagName: string
  target: string | null
  title: string | null
  notes: string | null
  isPrerelease: boolean
}

/** Cria um rascunho: fica só no ChangeTrace até ser publicado. */
export function createRelease(repositoryId: number, request: SaveReleaseRequest) {
  return apiSend<ReleaseDetail>('POST', '/api/releases', { repositoryId, ...request })
}

/** Rascunho: tudo muda. Publicada: título, notas e pré-release vão pro GitHub. */
export function updateRelease(id: number, request: SaveReleaseRequest) {
  return apiSend<ReleaseDetail>('PUT', `/api/releases/${id}`, request)
}

export function publishRelease(id: number) {
  return apiSend<ReleaseDetail>('POST', `/api/releases/${id}/publish`)
}

/** Exclui a release, aqui e no GitHub. A tag continua existindo. */
export function deleteRelease(id: number) {
  return apiSend<void>('DELETE', `/api/releases/${id}`)
}

export function analyzeRelease(id: number) {
  return apiSend<QueueAnalysisResponse>('POST', `/api/releases/${id}/analyze`)
}

export function analyzeUnreleased(repositoryId: number) {
  return apiSend<QueueAnalysisResponse>(
    'POST',
    `/api/releases/unreleased/analyze?repositoryId=${repositoryId}`,
  )
}
