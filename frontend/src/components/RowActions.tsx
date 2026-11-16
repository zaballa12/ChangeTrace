import { Eye, Pencil, RefreshCw, Trash2 } from 'lucide-react'
import { Button } from '@/components/ui/button'

type RowActionsProps = {
  onView?: () => void
  onAnalyze?: () => void
  analyzeDisabled?: boolean
  onEdit?: () => void
  onDelete?: () => void
}

export function RowActions({ onView, onAnalyze, analyzeDisabled, onEdit, onDelete }: RowActionsProps) {
  return (
    // stopPropagation: em linha clicavel, o clique no botao nao dispara o clique da linha
    <div className="flex items-center gap-0.5" onClick={(e) => e.stopPropagation()}>
      {onView && (
        <Button variant="ghost" size="icon-sm" title="Abrir" aria-label="Abrir" onClick={onView}>
          <Eye />
        </Button>
      )}

      {onAnalyze && (
        <Button
          variant="ghost"
          size="icon-sm"
          title="Analisar"
          aria-label="Analisar"
          disabled={analyzeDisabled}
          onClick={onAnalyze}
        >
          <RefreshCw />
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
