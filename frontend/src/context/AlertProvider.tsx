import { useCallback, useState } from 'react'
import { TriangleAlert } from 'lucide-react'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { AlertContext, type AlertOptions } from './alert'

type Aviso = {
  options: AlertOptions
  resolve: () => void
}

export function AlertProvider({ children }: { children: React.ReactNode }) {
  const [aviso, setAviso] = useState<Aviso | null>(null)

  // useCallback: a funcao nao muda entre renderizacoes, entao quem usa nao re-renderiza a toa
  const alertar = useCallback((options: AlertOptions) => {
    return new Promise<void>((resolve) => {
      setAviso({ options, resolve })
    })
  }, [])

  function fechar() {
    if (aviso) {
      aviso.resolve()
    }

    setAviso(null)
  }

  return (
    <AlertContext.Provider value={alertar}>
      {children}

      <Dialog
        open={aviso !== null}
        onOpenChange={(aberto) => {
          if (!aberto) fechar()
        }}
      >
        {aviso && (
          <DialogContent showCloseButton={false} className="sm:max-w-md">
            <DialogHeader>
              <DialogTitle className="flex items-center gap-2">
                <TriangleAlert className="size-5 shrink-0 text-amber-500" />
                {aviso.options.title}
              </DialogTitle>
              {aviso.options.description && (
                <DialogDescription>{aviso.options.description}</DialogDescription>
              )}
            </DialogHeader>

            <DialogFooter>
              <Button autoFocus onClick={fechar}>
                OK
              </Button>
            </DialogFooter>
          </DialogContent>
        )}
      </Dialog>
    </AlertContext.Provider>
  )
}
