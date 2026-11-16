import { createContext, useContext } from 'react'

export type AlertOptions = {
  title: string
  description?: string
}

export type AlertFn = (options: AlertOptions) => Promise<void>

export const AlertContext = createContext<AlertFn | null>(null)

/**
 * Modal de aviso, so com OK: erros e bloqueios que a pessoa precisa ler.
 * Uso: `await alertar({ title: '...', description: '...' })`
 * Só funciona abaixo do AlertProvider.
 */
export function useAlert() {
  const alert = useContext(AlertContext)

  if (!alert) {
    throw new Error('useAlert precisa estar dentro do AlertProvider.')
  }

  return alert
}
