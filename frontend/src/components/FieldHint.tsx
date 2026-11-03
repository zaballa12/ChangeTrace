import { useState, type ReactNode } from 'react'
import { Lightbulb } from 'lucide-react'
import type { Tooltip as TooltipPrimitive } from '@base-ui/react/tooltip'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'

/**
 * Lampadazinha ao lado do rotulo com a explicacao do campo. Passar o mouse mostra;
 * clicar fixa aberta ate clicar fora ou na lampada de novo.
 */
export function FieldHint({ children }: { children: ReactNode }) {
  const [fixada, setFixada] = useState(false)
  const [mouseEmCima, setMouseEmCima] = useState(false)

  function mudarAbertura(aberta: boolean, detalhes: TooltipPrimitive.Root.ChangeEventDetails) {
    if (detalhes.reason === 'trigger-hover' || detalhes.reason === 'trigger-focus') {
      setMouseEmCima(aberta)
      return
    }

    // o clique na lampada e tratado no onClick
    if (detalhes.reason === 'trigger-press') {
      return
    }

    // clique fora ou Esc
    if (!aberta) {
      setFixada(false)
      setMouseEmCima(false)
    }
  }

  function alternar() {
    if (fixada) {
      setFixada(false)
      setMouseEmCima(false)
    } else {
      setFixada(true)
    }
  }

  return (
    <Tooltip open={fixada || mouseEmCima} onOpenChange={mudarAbertura}>
      <TooltipTrigger
        // type=button: dentro de formulario, um botao sem type faria submit
        type="button"
        aria-label="Ajuda"
        closeOnClick={false}
        onClick={alternar}
        className={
          fixada
            ? 'inline-flex cursor-pointer text-amber-300 transition-colors'
            : 'inline-flex cursor-pointer text-muted-foreground transition-colors hover:text-amber-300'
        }
      >
        <Lightbulb className="size-3.5" />
      </TooltipTrigger>

      <TooltipContent className="max-w-72 leading-relaxed">{children}</TooltipContent>
    </Tooltip>
  )
}
