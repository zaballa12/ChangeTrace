import { apiGet, apiSend } from './client'
import type { RepositoryContext, UpdateRepositoryContextRequest } from './types'

export function getRepositoryContext(repositoryId: number) {
  return apiGet<RepositoryContext>(`/api/repositories/${repositoryId}/context`)
}

export function updateRepositoryContext(repositoryId: number, request: UpdateRepositoryContextRequest) {
  return apiSend<RepositoryContext>('PUT', `/api/repositories/${repositoryId}/context`, request)
}

/** Coloca na fila a revisão: a IA ajusta só o que ficou desatualizado, sem apagar nada. */
export function reviewRepositoryContext(repositoryId: number) {
  return apiSend<RepositoryContext>('POST', `/api/repositories/${repositoryId}/context/review`)
}

/** Apaga resumo e módulos: o próximo commit analisado mapeia o repositório de novo. */
export function remapRepository(repositoryId: number) {
  return apiSend<RepositoryContext>('POST', `/api/repositories/${repositoryId}/context/remap`)
}
