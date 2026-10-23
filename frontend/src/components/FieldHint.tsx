import type { ReactNode } from 'react'
import { Lightbulb } from 'lucide-react'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'

/** Lampadazinha ao lado do rotulo: passar o mouse mostra a explicacao do campo. */
export function FieldHint({ children }: { children: ReactNode }) {
  return (
    <Tooltip>
      <TooltipTrigger
        // type=button: dentro de formulario, um botao sem type faria submit
        type="button"
        aria-label="Ajuda"
        className="inline-flex text-muted-foreground transition-colors hover:text-amber-300"
      >
        <Lightbulb className="size-3.5" />
      </TooltipTrigger>

      <TooltipContent className="max-w-72 leading-relaxed">{children}</TooltipContent>
    </Tooltip>
  )
}
