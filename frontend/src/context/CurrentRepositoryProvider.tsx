import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { listRepositories } from '@/api/repositories'
import type { Repository } from '@/api/types'
import { CurrentRepositoryContext } from './current-repository'

/** chave no localStorage: o repositorio escolhido continua o mesmo ao recarregar a pagina */
const STORAGE_KEY = 'changetrace:currentRepositoryId'

function readStoredId() {
  try {
    const stored = localStorage.getItem(STORAGE_KEY)
    return stored ? Number(stored) : null
  } catch {
    return null
  }
}

/**
 * Guarda qual repositorio esta "logado". Tudo que fica abaixo dele
 * (cabecalho, telas) le o mesmo valor pelo useCurrentRepository().
 */
export function CurrentRepositoryProvider({ children }: { children: ReactNode }) {
  const [repositories, setRepositories] = useState<Repository[]>([])
  const [selectedId, setSelectedId] = useState<number | null>(readStoredId)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const reload = useCallback(async () => {
    try {
      setRepositories(await listRepositories())
      setError(null)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setLoading(false)
    }
  }, [])

  // primeira carga: o estado so muda quando a resposta chega, nunca direto no efeito
  useEffect(() => {
    listRepositories()
      .then((list) => {
        setRepositories(list)
        setError(null)
      })
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  function select(id: number) {
    setSelectedId(id)

    try {
      localStorage.setItem(STORAGE_KEY, String(id))
    } catch {
      // sem localStorage a escolha so vale ate recarregar a pagina
    }
  }

  // derivado, nao guardado: se o escolhido foi excluido, cai no primeiro da lista
  const current = repositories.find((x) => x.id === selectedId) ?? repositories[0] ?? null

  return (
    <CurrentRepositoryContext.Provider
      value={{ repositories, current, loading, error, select, reload }}
    >
      {children}
    </CurrentRepositoryContext.Provider>
  )
}
