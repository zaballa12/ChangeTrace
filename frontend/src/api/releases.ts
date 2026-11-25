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

export type ReleaseContentStatus = 'Pending' | 'Processing' | 'Done' | 'Failed'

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
  pendingCommits: number
  unanalyzedCommits: number
  contentStatus: ReleaseContentStatus | null
  // preenchidos quando a release e um hotfix de outra versao
  parentReleaseId: number | null
  parentTagName: string | null
}

export type ReleaseSummary = {
  commits: number
  analyzedCommits: number
  pendingCommits: number
  failedCommits: number
  notAnalyzedCommits: number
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
  parentReleaseId: number | null
  hotfixes: ReleaseHotfix[]
  summary: ReleaseSummary
  commits: ReleaseCommit[]
}

export type ReleaseHotfix = {
  id: number
  tagName: string
  status: ReleaseStatus
  publishedAt: string | null
  commits: number
  fixes: number
}

export type UnreleasedSummary = {
  commits: number
  features: number
  improvements: number
  fixes: number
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
  sortBy?: string
  sortDesc?: 'true'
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
  parentReleaseId: number | null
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

export type ReleaseContentSection = 'Feature' | 'Improvement' | 'Fix' | 'Internal'

export type ReleaseContentAudience = 'Customer' | 'Internal'

export type ReleaseContentItemCommit = {
  id: number
  commitSha: string
  message: string
  tickets: string | null
}

export type ReleaseContentItem = {
  id: number
  number: number
  section: ReleaseContentSection
  audience: ReleaseContentAudience
  module: string | null
  title: string
  customerText: string | null
  technicalText: string
  isHighlight: boolean
  commits: ReleaseContentItemCommit[]
}

export type ReleaseContentAttentionCommit = {
  id: number
  commitSha: string
  message: string
  changesDatabase: boolean
  changesApi: boolean
  changesConfig: boolean
  addsDependency: boolean
}

export type ReleaseContent = {
  tagName: string
  status: ReleaseContentStatus | null
  error: string | null
  generatedAt: string | null
  items: ReleaseContentItem[]
  attentionCommits: ReleaseContentAttentionCommit[]
}

export function getReleaseContent(id: number) {
  return apiGet<ReleaseContent>(`/api/releases/${id}/content`)
}

export type ReleaseContentItemEdit = {
  title: string
  description: string
  isHighlight: boolean
}

export function updateReleaseContentItem(id: number, itemId: number, body: ReleaseContentItemEdit) {
  return apiSend<void>('PUT', `/api/releases/${id}/content/items/${itemId}`, body)
}

export function generateReleaseContent(id: number) {
  return apiSend<void>('POST', `/api/releases/${id}/content`)
}
