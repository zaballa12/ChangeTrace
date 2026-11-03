import { apiGet } from './client'
import type { CommitDetail, CommitListItem, PagedResult } from './types'

export type ListCommitsParams = {
  repositoryId?: number
  page?: number
  pageSize?: number
  /** ISO 8601 */
  from?: string
  /** ISO 8601 */
  to?: string
  author?: string
  changeType?: string
  criticality?: string
  module?: string
  /** só os commits desta release */
  releaseId?: number
  /** só os em desenvolvimento (sem release) */
  unreleased?: 'true'
}

export function listCommits(params: ListCommitsParams, signal?: AbortSignal) {
  return apiGet<PagedResult<CommitListItem>>('/api/commits', params, signal)
}

export function getCommit(id: number, signal?: AbortSignal) {
  return apiGet<CommitDetail>(`/api/commits/${id}`, undefined, signal)
}
