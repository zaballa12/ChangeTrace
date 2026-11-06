// Espelha os DTOs do backend. Se mudar lá, muda aqui.

export type CommitStatus =
  | 'Pending'
  | 'Processing'
  | 'Analyzed'
  | 'Skipped'
  | 'Failed'
  | 'NotAnalyzed'

export type ChangeType =
  | 'Feature'
  | 'Improvement'
  | 'Fix'
  | 'Refactor'
  | 'Performance'
  | 'Security'
  | 'Chore'

export type Criticality = 'Low' | 'Medium' | 'High' | 'Critical'

export type AiProvider =
  | 'ClaudeCli'
  | 'CodexCli'
  | 'ClaudeApi'
  | 'OpenAiApi'
  | 'GeminiApi'

export const aiProviders: {
  value: AiProvider
  label: string
  implementado: boolean
  cli: boolean
}[] = [
  { value: 'ClaudeCli', label: 'Claude Code CLI', implementado: true, cli: true },
  { value: 'CodexCli', label: 'Codex CLI', implementado: false, cli: true },
  { value: 'ClaudeApi', label: 'Claude API', implementado: false, cli: false },
  { value: 'OpenAiApi', label: 'OpenAI API', implementado: false, cli: false },
  { value: 'GeminiApi', label: 'Gemini API', implementado: false, cli: false },
]

/** Provider de CLI exige o token do GitHub: o ChangeTrace clona o repositorio com ele. */
export function exigeToken(provider: AiProvider) {
  return aiProviders.find((x) => x.value === provider)?.cli ?? false
}

export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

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
  releaseId: number | null
  releaseTag: string | null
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
  /** texto corrido das analises antigas; as novas usam userChanges e attentionPoints */
  functionalImpact: string | null
  technicalImpact: string | null
  userChanges: string[]
  attentionPoints: string[]
  changesDatabase: boolean | null
  changesApi: boolean | null
  addsDependency: boolean | null
  changesConfig: boolean | null
  hasTests: boolean | null
  reviewEffort: number | null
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
  releaseId: number | null
  releaseTag: string | null
  files: CommitFile[]
  analysis: CommitAnalysis | null
  annotations: CommitAnnotation[]
}

export type RepositorySettings = {
  branch: string
  isActive: boolean
  hasGitHubToken: boolean
  hasGitHubWebhookSecret: boolean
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
  iconUrl: string | null
  settings: RepositorySettings | null
  historyImportedAt: string | null
  historyImportReleases: number | null
  historyImportedCommits: number | null
}

export type RepositorySecrets = {
  gitHubToken: string | null
  gitHubWebhookSecret: string | null
}

export type CreateRepositoryRequest = {
  repository: string
  branch?: string
  gitHubToken?: string
  gitHubWebhookSecret?: string
  aiProvider?: AiProvider
  aiModel?: string
}

export type UpdateRepositorySettingsRequest = {
  branch: string
  isActive: boolean
  /** nulo/omitido mantém o valor atual; string vazia limpa */
  gitHubToken?: string
  gitHubWebhookSecret?: string
  aiProvider: AiProvider
  aiModel?: string
}

export type RepositoryModule = {
  name: string
  description: string | null
  paths: string[]
}

export type RepositoryContext = {
  summary: string | null
  additionalInstructions: string | null
  modules: RepositoryModule[]
  updatedAt: string
  mappingStatus: MappingStatus
  mappingError: string | null
}

export type MappingStatus = 'Pending' | 'Running' | 'Done' | 'Failed'

/** Substitui o contexto inteiro: módulo fora da lista é removido. */
export type UpdateRepositoryContextRequest = {
  summary: string | null
  additionalInstructions: string | null
  modules: RepositoryModule[]
}

export type HistoryImportPreview = {
  releases: number
  commits: number
  developmentCommits: number
}

export type ImportHistoryRequest = {
  analyzeDevelopment: boolean
}

export type QueueAnalysisResponse = {
  queued: number
}
