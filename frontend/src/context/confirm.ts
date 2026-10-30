import { createContext, useContext } from 'react'

export type ConfirmOptions = {
  /** pergunta principal, ex: "Excluir zaballa12/ChangeTrace?" */
  title: string
  /** explicação do que acontece, em uma ou duas frases */
  description?: string
  /** texto do botão de confirmar; padrão "Confirmar" */
  confirmLabel?: string
  /** texto do botão de cancelar; padrão "Cancelar" */
  cancelLabel?: string
  /** ação que apaga ou não tem volta: o botão de confirmar fica vermelho */
  destructive?: boolean
}

/** Abre a modal e resolve com true (confirmou) ou false (cancelou ou fechou). */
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
