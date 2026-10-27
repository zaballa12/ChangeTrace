import { Info } from 'lucide-react'
import type { ChangeType, Criticality } from '@/api/types'
import {
  BreakingChangeBadge,
  ChangeTypeBadge,
  ConfidenceIndicator,
  CriticalityBadge,
} from '@/components/CommitBadges'
import { changeTypeDescriptions, criticalityDescriptions } from '@/lib/commit-classification'
import { buttonVariants } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog'

const changeTypes = Object.keys(changeTypeDescriptions) as ChangeType[]
const criticalities = Object.keys(criticalityDescriptions) as Criticality[]

/** Bloco da legenda: titulo e uma lista de linhas separadas por borda. */
function Secao({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <section className="space-y-2.5">
      <h3 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
        {titulo}
      </h3>
      <ul className="divide-y rounded-lg border">{children}</ul>
    </section>
  )
}

/** Linha da legenda: o indicador na coluna da esquerda, a explicacao na da direita. */
function Item({ indicador, children }: { indicador: React.ReactNode; children: React.ReactNode }) {
  return (
    <li className="grid grid-cols-[10rem_1fr] items-center gap-4 px-4 py-3">
      <div>{indicador}</div>
      <p className="text-sm leading-relaxed text-foreground/80">{children}</p>
    </li>
  )
}

/** Botao "Legenda" que abre a explicacao de cada tipo e nivel usado na analise. */
export function CommitLegend() {
  return (
    <Dialog>
      <DialogTrigger className={buttonVariants({ variant: 'outline', size: 'sm' })}>
        <Info />
        Legenda
      </DialogTrigger>

      {/* cabecalho fixo, so a lista rola */}
      <DialogContent className="flex max-h-[85vh] flex-col gap-0 p-0 sm:max-w-2xl">
        <DialogHeader className="border-b px-6 py-5 pr-12">
          <DialogTitle className="text-lg">Como os commits são classificados</DialogTitle>
          <DialogDescription>
            A IA atribui a cada commit um tipo e uma criticidade, além de indicar se ele quebra
            algo que já existia.
          </DialogDescription>
        </DialogHeader>

        <div className="min-h-0 space-y-6 overflow-y-auto px-6 py-5">
          <Secao titulo="Tipo de alteração">
            {changeTypes.map((type) => (
              <Item key={type} indicador={<ChangeTypeBadge value={type} />}>
                {changeTypeDescriptions[type]}
              </Item>
            ))}
          </Secao>

          <Secao titulo="Criticidade">
            {criticalities.map((level) => (
              <Item key={level} indicador={<CriticalityBadge value={level} />}>
                {criticalityDescriptions[level]}
              </Item>
            ))}
          </Secao>

          <Secao titulo="Outros indicadores">
            <Item indicador={<BreakingChangeBadge />}>
              Quebra uma integração, contrato ou fluxo que já existia. Só aparece quando há
              quebra.
            </Item>
            <Item indicador={<ConfidenceIndicator value={0.9} />}>
              Quanto a IA confia na própria análise: verde a partir de 80%, âmbar de 50% a 79% e
              vermelho abaixo disso.
            </Item>
          </Secao>
        </div>
      </DialogContent>
    </Dialog>
  )
}
