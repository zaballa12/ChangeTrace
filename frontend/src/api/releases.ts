import { apiGet, apiSend } from './client'
import type { CountByAuthor, CountByChangeType, CountByCriticality, CountByModule } from './dashboard'
import type {
  ChangeType,
  CommitStatus,
  Criticality,
  PagedResult,
  QueueAnalysisResponse,
} from './types'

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
  /** vieram da importação e ainda não foram pra fila */
  notAnalyzedCommits: number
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
  /** branch ou commit onde a tag nasce; só importa no rascunho */
  target: string | null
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
  /** vieram da importação e ainda não foram pra fila */
  notAnalyzedCommits: number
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

/** Tags que já existem no GitHub, pra escolher ao criar a release. */
export function listTags(repositoryId: number) {
  return apiGet<string[]>('/api/releases/tags', { repositoryId })
}

export type ReleasePreviewCommit = {
  commitSha: string
  message: string
  authorName: string | null
  commitTimestamp: string
  /** tipo, se o commit já foi analisado */
  changeType: ChangeType | null
  /** release em que o commit já está: ele não muda de release */
  alreadyInReleaseTag: string | null
}

export type ReleasePreview = {
  /** a tag já existe no GitHub: o target é ignorado */
  tagExists: boolean
  /** onde o intervalo termina: a tag, se existe; senão o target */
  headRef: string
  commits: ReleasePreviewCommit[]
}

/** Quais commits entrariam numa release com esta tag, antes de publicar. */
export function previewRelease(repositoryId: number, tagName: string, target: string | null) {
  return apiSend<ReleasePreview>('POST', '/api/releases/preview', { repositoryId, tagName, target })
}

export type SaveReleaseRequest = {
  tagName: string
  /** branch onde a tag nasce, se ela ainda não existir; vazio = branch de desenvolvimento */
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

/** Publica o rascunho no GitHub. */
export function publishRelease(id: number) {
  return apiSend<ReleaseDetail>('POST', `/api/releases/${id}/publish`)
}

/** Exclui a release, aqui e no GitHub. A tag continua existindo. */
export function deleteRelease(id: number) {
  return apiSend<void>('DELETE', `/api/releases/${id}`)
}

/** Manda pra fila os commits da release não analisados ou que falharam. */
export function analyzeRelease(id: number) {
  return apiSend<QueueAnalysisResponse>('POST', `/api/releases/${id}/analyze`)
}

/** Manda pra fila os commits em desenvolvimento não analisados ou que falharam. */
export function analyzeUnreleased(repositoryId: number) {
  return apiSend<QueueAnalysisResponse>(
    'POST',
    `/api/releases/unreleased/analyze?repositoryId=${repositoryId}`,
  )
}
