import { Eye, Pencil, Trash2 } from 'lucide-react'
import { Button } from '@/components/ui/button'

type RowActionsProps = {
  onView?: () => void
  onEdit?: () => void
  onDelete?: () => void
}

/**
 * Coluna de acoes das listagens. Fica sempre na primeira coluna da tabela;
 * so aparecem os botoes cujas acoes foram passadas.
 */
export function RowActions({ onView, onEdit, onDelete }: RowActionsProps) {
  return (
    // stopPropagation: em linha clicavel, o clique no botao nao dispara o clique da linha
    <div className="flex items-center gap-0.5" onClick={(e) => e.stopPropagation()}>
      {onView && (
        <Button variant="ghost" size="icon-sm" title="Abrir" aria-label="Abrir" onClick={onView}>
          <Eye />
        </Button>
      )}

      {onEdit && (
        <Button variant="ghost" size="icon-sm" title="Editar" aria-label="Editar" onClick={onEdit}>
          <Pencil />
        </Button>
      )}

      {onDelete && (
        <Button
          variant="ghost"
          size="icon-sm"
          title="Excluir"
          aria-label="Excluir"
          className="text-destructive hover:text-destructive"
          onClick={onDelete}
        >
          <Trash2 />
        </Button>
      )}
    </div>
  )
}
