import { apiGet, apiSend } from './client'
import type { RepositoryContext, UpdateRepositoryContextRequest } from './types'

export function getRepositoryContext(repositoryId: number) {
  return apiGet<RepositoryContext>(`/api/repositories/${repositoryId}/context`)
}

export function updateRepositoryContext(repositoryId: number, request: UpdateRepositoryContextRequest) {
  return apiSend<RepositoryContext>('PUT', `/api/repositories/${repositoryId}/context`, request)
}

/** Apaga resumo e módulos: o próximo commit analisado mapeia o repositório de novo. */
export function remapRepository(repositoryId: number) {
  return apiSend<RepositoryContext>('POST', `/api/repositories/${repositoryId}/context/remap`)
}
