import { apiGet, apiSend } from './client'
import type {
  CreateRepositoryRequest,
  Repository,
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
