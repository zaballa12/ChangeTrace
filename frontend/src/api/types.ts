// Espelha os DTOs do backend. Se mudar lá, muda aqui.

export type CommitStatus = 'Pending' | 'Processing' | 'Analyzed' | 'Skipped' | 'Failed'

export type ChangeType =
  | 'Feature'
  | 'Improvement'
  | 'Fix'
  | 'Refactor'
  | 'Performance'
  | 'Security'
  | 'Chore'

export type Criticality = 'Low' | 'Medium' | 'High' | 'Critical'

export type AiProvider = 'ClaudeCli'

export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

/**
 * Os campos de análise são nulos enquanto o commit não foi analisado
 * (status Pending ou Failed).
 */
export type CommitListItem = {
  id: number
  commitSha: string
  message: string
  authorName: string | null
  commitTimestamp: string
  additions: number
  deletions: number
  changedFilesCount: number
  status: CommitStatus
  repositoryFullName: string
  changeType: ChangeType | null
  criticality: Criticality | null
  isBreakingChange: boolean | null
  summary: string | null
}

export type CommitFile = {
  fileName: string
  status: string
  additions: number
  deletions: number
  changes: number
  previousFileName: string | null
}

export type CommitAnalysis = {
  summary: string
  changeType: ChangeType
  criticality: Criticality
  functionalImpact: string | null
  technicalImpact: string | null
  isBreakingChange: boolean
  confidence: number
  provider: AiProvider
  model: string | null
  analyzedAt: string
  modules: string[]
}

export type CommitAnnotation = {
  id: number
  content: string
  author: string | null
  createdAt: string
  updatedAt: string | null
}

export type CommitDetail = {
  id: number
  commitSha: string
  message: string
  authorName: string | null
  authorEmail: string | null
  commitTimestamp: string
  commitUrl: string | null
  additions: number
  deletions: number
  changedFilesCount: number
  status: CommitStatus
  createdAt: string
  startedAt: string | null
  processedAt: string | null
  errorMessage: string | null
  repositoryFullName: string
  files: CommitFile[]
  analysis: CommitAnalysis | null
  annotations: CommitAnnotation[]
}

export type RepositorySettings = {
  branch: string
  isActive: boolean
  hasGitHubToken: boolean
  hasGitHubWebhookSecret: boolean
  localRepositoryPath: string | null
  aiProvider: AiProvider
  aiModel: string | null
  updatedAt: string
}

export type Repository = {
  id: number
  gitHubRepositoryId: number
  owner: string
  name: string
  fullName: string
  createdAt: string
  settings: RepositorySettings | null
}

export type CreateRepositoryRequest = {
  gitHubRepositoryId: number
  owner: string
  name: string
  branch?: string
  gitHubToken?: string
  gitHubWebhookSecret?: string
  localRepositoryPath?: string
  aiProvider?: AiProvider
  aiModel?: string
}

export type UpdateRepositorySettingsRequest = {
  branch: string
  isActive: boolean
  /** nulo/omitido mantém o valor atual; string vazia limpa */
  gitHubToken?: string
  gitHubWebhookSecret?: string
  localRepositoryPath?: string
  aiProvider: AiProvider
  aiModel?: string
}
