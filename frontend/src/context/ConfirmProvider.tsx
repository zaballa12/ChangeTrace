import { useCallback, useState } from 'react'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { cn } from '@/lib/utils'
import { ConfirmContext, type ConfirmOptions } from './confirm'

type Pedido = {
  options: ConfirmOptions
  /** devolve a resposta pra quem chamou o confirmar() */
  resolve: (confirmado: boolean) => void
}

/**
 * Uma modal de confirmação só, pra aplicação inteira. Quem precisa perguntar
 * chama useConfirm() e espera a resposta; a modal e montada aqui.
 */
export function ConfirmProvider({ children }: { children: React.ReactNode }) {
  const [pedido, setPedido] = useState<Pedido | null>(null)

  // useCallback: a funcao nao muda entre renderizacoes, entao quem usa nao re-renderiza a toa
  const confirmar = useCallback((options: ConfirmOptions) => {
    return new Promise<boolean>((resolve) => {
      setPedido({ options, resolve })
    })
  }, [])

  function responder(confirmado: boolean) {
    if (pedido) {
      pedido.resolve(confirmado)
    }

    setPedido(null)
  }

  return (
    <ConfirmContext.Provider value={confirmar}>
      {children}

      <Dialog
        open={pedido !== null}
        // fechar pelo Esc ou clicando fora conta como cancelar
        onOpenChange={(aberto) => {
          if (!aberto) responder(false)
        }}
      >
        {pedido && (
          <DialogContent showCloseButton={false} className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle>{pedido.options.title}</DialogTitle>
              {pedido.options.description && (
                <DialogDescription>{pedido.options.description}</DialogDescription>
              )}
            </DialogHeader>

            <DialogFooter>
              <Button variant="outline" onClick={() => responder(false)}>
                {pedido.options.cancelLabel ?? 'Cancelar'}
              </Button>
              <Button
                autoFocus
                className={cn(
                  pedido.options.destructive &&
                    'bg-destructive text-white hover:bg-destructive/90',
                )}
                onClick={() => responder(true)}
              >
                {pedido.options.confirmLabel ?? 'Confirmar'}
              </Button>
            </DialogFooter>
          </DialogContent>
        )}
      </Dialog>
    </ConfirmContext.Provider>
  )
}
