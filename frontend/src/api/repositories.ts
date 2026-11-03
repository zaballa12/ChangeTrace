import { apiGet, apiSend, apiUpload } from './client'
import type {
  CreateRepositoryRequest,
  HistoryImportOptions,
  ImportHistoryRequest,
  Repository,
  RepositorySecrets,
  RepositorySettings,
  UpdateRepositorySettingsRequest,
} from './types'

export function listRepositories(signal?: AbortSignal) {
  return apiGet<Repository[]>('/api/repositories', undefined, signal)
}

export function createRepository(request: CreateRepositoryRequest) {
  return apiSend<Repository>('POST', '/api/repositories', request)
}

export function deleteRepository(id: number) {
  return apiSend<void>('DELETE', `/api/repositories/${id}`)
}

export function updateRepositorySettings(id: number, request: UpdateRepositorySettingsRequest) {
  return apiSend<RepositorySettings>('PUT', `/api/repositories/${id}/settings`, request)
}

export function uploadRepositoryIcon(id: number, file: File) {
  return apiUpload<Repository>(`/api/repositories/${id}/icon`, file)
}

export function deleteRepositoryIcon(id: number) {
  return apiSend<void>('DELETE', `/api/repositories/${id}/icon`)
}

/** Segredos em texto. So a tela de edicao chama, pra mostrar e copiar. */
export function getRepositorySecrets(id: number, signal?: AbortSignal) {
  return apiGet<RepositorySecrets>(`/api/repositories/${id}/secrets`, undefined, signal)
}

/** Quantas releases publicadas o repositório tem no GitHub: decide como importar. */
export function getHistoryImportOptions(id: number) {
  return apiGet<HistoryImportOptions>(`/api/repositories/${id}/history-import/options`)
}

/** Importação inicial (por versões ou por meses). Só pode ser feita uma vez. */
export function importRepositoryHistory(id: number, request: ImportHistoryRequest) {
  return apiSend<Repository>('POST', `/api/repositories/${id}/history-import`, request)
}
