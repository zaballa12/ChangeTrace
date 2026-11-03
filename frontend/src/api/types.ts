// Espelha os DTOs do backend. Se mudar lá, muda aqui.

/** NotAnalyzed: veio da importacao do historico e so vai pra fila quando alguem pedir */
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

/**
 * Rotulo de cada provider, se ja existe implementacao no backend
 * e se ele roda por CLI (le o codigo do repositorio).
 */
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
  /** release em que o commit saiu; null = em desenvolvimento */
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
  /** indicadores: null nas analises antigas, que nao tinham */
  changesDatabase: boolean | null
  changesApi: boolean | null
  addsDependency: boolean | null
  changesConfig: boolean | null
  hasTests: boolean | null
  /** de 1 (trivial) a 5 (muito alto) */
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
  /** release em que o commit saiu; null = em desenvolvimento */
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
  /** caminho do icone, ou null quando nao ha imagem enviada */
  iconUrl: string | null
  settings: RepositorySettings | null
  /** quando o histórico foi importado; null se ainda não foi (só pode ser feito uma vez) */
  historyImportedAt: string | null
  /** quantas releases vieram na importação */
  historyImportReleases: number | null
  historyImportedCommits: number | null
}

export type RepositorySecrets = {
  gitHubToken: string | null
  gitHubWebhookSecret: string | null
}

export type CreateRepositoryRequest = {
  /** "dono/nome" ou a URL do GitHub */
  repository: string
  /** vazio usa a branch padrao do repositorio */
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

/**
 * O que a IA sabe do repositório antes de analisar cada commit.
 * Sem resumo e sem módulos, o próximo commit analisado mapeia o repositório.
 */
export type RepositoryContext = {
  summary: string | null
  additionalInstructions: string | null
  modules: RepositoryModule[]
  updatedAt: string
  mappingStatus: MappingStatus
  /** motivo da falha quando mappingStatus é Failed */
  mappingError: string | null
}

/** Situação do mapeamento. Pending é a fila do worker; Done é mapeado. */
export type MappingStatus = 'Pending' | 'Running' | 'Done' | 'Failed'

/** Substitui o contexto inteiro: módulo fora da lista é removido. */
export type UpdateRepositoryContextRequest = {
  summary: string | null
  additionalInstructions: string | null
  modules: RepositoryModule[]
}

/** O que a importação vai trazer, pra mostrar antes de confirmar. */
export type HistoryImportPreview = {
  /** releases publicadas no GitHub */
  releases: number
  /** commits da branch monitorada, sem merges */
  commits: number
  /** commits depois da última release (sem release nenhuma: todos) */
  developmentCommits: number
}

export type ImportHistoryRequest = {
  /** manda pra fila os commits em desenvolvimento; o resto fica "não analisado" */
  analyzeDevelopment: boolean
}

/** Quantos commits foram pra fila de análise. */
export type QueueAnalysisResponse = {
  queued: number
}
