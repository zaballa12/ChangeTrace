import { apiSend } from './client'
import type { Decision } from './decisions'
import type { ChangeType, Criticality } from './types'

// o que a IA entendeu da pergunta; o que vier preenchido virou filtro da busca
export type HistoryFilter = {
  module: string | null
  from: string | null
  to: string | null
  releaseTag: string | null
  changeType: ChangeType | null
  minCriticality: Criticality | null
  subject: string | null
}

// commit usado como fonte da resposta
export type HistoryCommitSource = {
  commitId: number
  commitSha: string
  commitTimestamp: string
  releaseTag: string | null
  changeType: ChangeType
  criticality: Criticality
  modules: string[]
  summary: string
}

// uma mudanca da resposta; os ids apontam pras fontes (commits e decisions)
export type HistoryAnswerItem = {
  title: string
  text: string | null
  detail: string | null
  commitIds: number[]
  decisionIds: number[]
}

// items: as mudancas principais, da mais importante pra menos.
// others: as menores, so com titulo, quando a resposta e grande
export type HistoryAnswer = {
  summary: string
  filter: HistoryFilter
  items: HistoryAnswerItem[]
  others: HistoryAnswerItem[]
  commits: HistoryCommitSource[]
  decisions: Decision[]
}

export function askHistory(repositoryId: number, question: string) {
  return apiSend<HistoryAnswer>('POST', `/api/history/ask?repositoryId=${repositoryId}`, {
    question,
  })
}
