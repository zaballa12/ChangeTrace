import { createContext, useContext } from 'react'
import type { Repository } from '@/api/types'

export type CurrentRepositoryValue = {
  /** todos os repositorios cadastrados */
  repositories: Repository[]
  /** o repositorio em que o usuario esta trabalhando */
  current: Repository | null
  loading: boolean
  error: string | null
  select: (id: number) => void
  /** busca a lista de novo; chamar depois de criar, editar ou excluir */
  reload: () => Promise<void>
}

export const CurrentRepositoryContext = createContext<CurrentRepositoryValue | null>(null)

/** Le o repositorio atual. So funciona abaixo do CurrentRepositoryProvider. */
export function useCurrentRepository() {
  const value = useContext(CurrentRepositoryContext)

  if (!value) {
    throw new Error('useCurrentRepository precisa estar dentro do CurrentRepositoryProvider.')
  }

  return value
}
