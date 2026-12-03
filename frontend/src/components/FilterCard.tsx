import { useState } from 'react'
import { ChevronRight, Filter, X } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { cn } from '@/lib/utils'

type FilterCardProps = {
  // o que esta filtrando, mostrado no cabecalho quando o card esta recolhido
  chips: string[]
  onApply: () => void
  onClear: () => void
  children: React.ReactNode
}

export function FilterCard({ chips, onApply, onClear, children }: FilterCardProps) {
  const [open, setOpen] = useState(true)

  function apply(event: React.FormEvent) {
    event.preventDefault()
    onApply()
    setOpen(false)
  }

  return (
    <Card className="gap-0 py-0">
      <button
        type="button"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
        className="flex items-center gap-2.5 px-4 py-3 text-left text-sm font-medium"
      >
        <Filter className="size-4 text-muted-foreground" />
        Filtros

        {!open && chips.length > 0 && (
          <span className="flex flex-wrap gap-1.5">
            {chips.map((chip) => (
              <Badge key={chip} variant="secondary" className="font-normal">
                {chip}
              </Badge>
            ))}
          </span>
        )}

        <ChevronRight
          className={cn(
            'ml-auto size-4 text-muted-foreground transition-transform duration-200',
            open && 'rotate-90',
          )}
        />
      </button>

      {open && (
        <CardContent className="border-t py-4">
          <form onSubmit={apply} className="space-y-4">
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">{children}</div>

            <div className="flex gap-2">
              <Button type="submit">
                <Filter />
                Filtrar
              </Button>
              <Button type="button" variant="ghost" onClick={onClear}>
                <X />
                Limpar
              </Button>
            </div>
          </form>
        </CardContent>
      )}
    </Card>
  )
}
