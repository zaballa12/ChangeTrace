import { apiGet } from './client'
import type { CommitDetail, CommitListItem, PagedResult } from './types'

export type ListCommitsParams = {
  page?: number
  pageSize?: number
  author?: string
  criticality?: string
}

export function listCommits(params: ListCommitsParams, signal?: AbortSignal) {
  return apiGet<PagedResult<CommitListItem>>('/api/commits', params, signal)
}

export function getCommit(id: number, signal?: AbortSignal) {
  return apiGet<CommitDetail>(`/api/commits/${id}`, undefined, signal)
}
