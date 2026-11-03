import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'

export type BarListItem = {
  /** chave unica da linha */
  key: string
  /** o que aparece a esquerda: texto ou um badge */
  label: React.ReactNode
  count: number
}

type BarListCardProps = {
  title: string
  items: BarListItem[]
  /** texto quando nao ha itens */
  emptyText?: string
}

/** Cartao com uma lista e uma barra proporcional ao maior valor de cada linha. */
export function BarListCard({ title, items, emptyText = 'Sem dados.' }: BarListCardProps) {
  let max = 1

  for (const item of items) {
    if (item.count > max) {
      max = item.count
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-sm">{title}</CardTitle>
      </CardHeader>

      <CardContent>
        {items.length === 0 ? (
          <p className="py-6 text-center text-sm text-muted-foreground">{emptyText}</p>
        ) : (
          <ul className="space-y-3">
            {items.map((item) => (
              <li key={item.key} className="space-y-1.5">
                <div className="flex items-center justify-between gap-3 text-sm">
                  <span className="min-w-0 truncate">{item.label}</span>
                  <span className="text-muted-foreground tabular-nums">{item.count}</span>
                </div>
                <div className="h-1.5 rounded-full bg-muted">
                  <div
                    className="h-full rounded-full bg-primary"
                    style={{ width: `${(item.count / max) * 100}%` }}
                  />
                </div>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  )
}
