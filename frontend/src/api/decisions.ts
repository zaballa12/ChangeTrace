import { apiGet, apiSend } from './client'

export type Decision = {
  id: number
  decidedAt: string
  title: string
  description: string | null
  module: string | null
  // preenchidos quando a decisao veio da analise de um commit
  commitId: number | null
  commitSha: string | null
  releaseTag: string | null
}

export type SaveDecisionRequest = {
  decidedAt: string
  title: string
  description: string | null
  module: string | null
}

export function listDecisions(repositoryId: number) {
  return apiGet<Decision[]>('/api/decisions', { repositoryId })
}

export function createDecision(repositoryId: number, body: SaveDecisionRequest) {
  return apiSend<Decision>('POST', `/api/decisions?repositoryId=${repositoryId}`, body)
}

export function updateDecision(id: number, body: SaveDecisionRequest) {
  return apiSend<Decision>('PUT', `/api/decisions/${id}`, body)
}

export function deleteDecision(id: number) {
  return apiSend<void>('DELETE', `/api/decisions/${id}`)
}
