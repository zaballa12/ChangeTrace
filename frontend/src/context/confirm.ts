import { createContext, useContext } from 'react'

export type ConfirmOptions = {
  title: string
  description?: string
  confirmLabel?: string
  cancelLabel?: string
  destructive?: boolean
}

export type ConfirmFn = (options: ConfirmOptions) => Promise<boolean>

export const ConfirmContext = createContext<ConfirmFn | null>(null)

/**
 * Modal de confirmação no lugar do confirm() do navegador.
 * Uso: `if (!(await confirmar({ title: '...' }))) return`
 * Só funciona abaixo do ConfirmProvider.
 */
export function useConfirm() {
  const confirm = useContext(ConfirmContext)

  if (!confirm) {
    throw new Error('useConfirm precisa estar dentro do ConfirmProvider.')
  }

  return confirm
}
