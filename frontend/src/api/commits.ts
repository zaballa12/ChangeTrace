import { apiGet, apiSend } from './client'
import type { CommitDetail, CommitListItem, PagedResult } from './types'

export type ListCommitsParams = {
  repositoryId?: number
  page?: number
  pageSize?: number
  from?: string
  to?: string
  author?: string
  changeType?: string
  criticality?: string
  module?: string
  status?: string
  releaseId?: number
  unreleased?: 'true'
  sortBy?: string
  sortDesc?: 'true'
}

export function listCommits(params: ListCommitsParams, signal?: AbortSignal) {
  return apiGet<PagedResult<CommitListItem>>('/api/commits', params, signal)
}

export function getCommit(id: number, signal?: AbortSignal) {
  return apiGet<CommitDetail>(`/api/commits/${id}`, undefined, signal)
}

/** Manda o commit pra fila de análise, mesmo que já tenha sido analisado. */
export function analyzeCommit(id: number) {
  return apiSend<CommitDetail>('POST', `/api/commits/${id}/analyze`)
}
