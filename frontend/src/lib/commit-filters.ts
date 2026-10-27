import type { ChangeType, Criticality } from '@/api/types'

/** Filtros como o usuario digitou: datas em "AAAA-MM-DD", campo vazio = sem filtro. */
export type CommitFilterValues = {
  from: string
  to: string
  author: string
  changeType: ChangeType | ''
  criticality: Criticality | ''
  module: string
}

export const emptyCommitFilters: CommitFilterValues = {
  from: '',
  to: '',
  author: '',
  changeType: '',
  criticality: '',
  module: '',
}

/** Converte o que o usuario digitou nos parametros da API. */
export function toCommitQuery(filters: CommitFilterValues) {
  return {
    // "De" comeca a meia-noite e "Ate" termina no fim do dia, no fuso do navegador
    from: filters.from ? new Date(`${filters.from}T00:00:00`).toISOString() : undefined,
    to: filters.to ? new Date(`${filters.to}T23:59:59.999`).toISOString() : undefined,
    author: filters.author.trim() || undefined,
    changeType: filters.changeType || undefined,
    criticality: filters.criticality || undefined,
    module: filters.module.trim() || undefined,
  }
}
