import { useState } from 'react'
import { ExternalLink, RefreshCw } from 'lucide-react'
import { toast } from 'sonner'
import {
  analyzeRelease,
  getRelease,
  type ReleaseDetail,
  type ReleaseSummary,
} from '@/api/releases'
import type { ChangeType } from '@/api/types'
import { BarListCard, type BarListItem } from '@/components/BarListCard'
import { ChangeTypeBadge, CriticalityBadge } from '@/components/CommitBadges'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { useAlert } from '@/context/alert'
import { useConfirm } from '@/context/confirm'

type ReleaseSummaryPanelProps = {
  release: ReleaseDetail
  onAtualizada: (release: ReleaseDetail) => void
}

// a parte de "ver" da release: numeros e graficos dos commits dela
export function ReleaseSummaryPanel({ release, onAtualizada }: ReleaseSummaryPanelProps) {
  const alertar = useAlert()
  const confirmar = useConfirm()
  const [executando, setExecutando] = useState(false)

  const summary = release.summary

  // nao analisados (importacao) e os que falharam
  const paraAnalisar = summary.notAnalyzedCommits + summary.failedCommits

  function contar(type: ChangeType) {
    const item = summary.byChangeType.find((x) => x.changeType === type)

    if (item) {
      return item.count
    }

    return 0
  }

  async function analisar() {
    const confirmado = await confirmar({
      title: `Analisar ${paraAnalisar} commit(s) da versão ${release.tagName}?`,
      description:
        'Os commits que ainda não foram analisados, ou que falharam, entram na fila de análise.',
      confirmLabel: 'Analisar',
    })

    if (!confirmado) {
      return
    }

    setExecutando(true)

    try {
      const resposta = await analyzeRelease(release.id)
      onAtualizada(await getRelease(release.id))
      toast.success(`${resposta.queued} commit(s) na fila de análise.`)
    } catch (e) {
      await alertar({
        title: 'Não foi possível mandar para análise',
        description: (e as Error).message,
      })
    } finally {
      setExecutando(false)
    }
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm text-muted-foreground">
          {release.publishedAt
            ? `Publicada em ${new Date(release.publishedAt).toLocaleString('pt-BR')}`
            : `Rascunho criado em ${new Date(release.createdAt).toLocaleString('pt-BR')}`}
          {release.authorLogin && ` por ${release.authorLogin}`}
        </p>

        <div className="flex flex-wrap gap-2">
          {release.gitHubUrl && (
            <a
              href={release.gitHubUrl}
              target="_blank"
              rel="noreferrer"
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              <ExternalLink />
              Ver no GitHub
            </a>
          )}

          {paraAnalisar > 0 && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={executando}
              onClick={() => void analisar()}
            >
              <RefreshCw />
              Analisar {paraAnalisar} commit(s)
            </Button>
          )}
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-3 lg:grid-cols-5">
        <Numero titulo="Commits" valor={summary.commits} detalhe={detalharCommits(summary)} />
        <Numero titulo="Funcionalidades" valor={contar('Feature')} />
        <Numero titulo="Melhorias" valor={contar('Improvement')} />
        <Numero titulo="Correções" valor={contar('Fix')} />
        <Numero
          titulo="Tempo de ciclo"
          valor={formatarDias(summary.cycleTimeDays)}
          detalhe={
            summary.firstCommitAt
              ? `desde ${new Date(summary.firstCommitAt).toLocaleDateString('pt-BR')}`
              : undefined
          }
        />
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        <BarListCard
          title="Por tipo"
          items={summary.byChangeType.map(
            (x): BarListItem => ({
              key: x.changeType,
              label: <ChangeTypeBadge value={x.changeType} />,
              count: x.count,
            }),
          )}
          emptyText="Nenhum commit analisado ainda."
        />
        <BarListCard
          title="Por criticidade"
          items={summary.byCriticality.map(
            (x): BarListItem => ({
              key: x.criticality,
              label: <CriticalityBadge value={x.criticality} />,
              count: x.count,
            }),
          )}
          emptyText="Nenhum commit analisado ainda."
        />
        <BarListCard
          title="Módulos mais alterados"
          items={summary.topModules.map(
            (x): BarListItem => ({ key: x.module, label: x.module, count: x.count }),
          )}
          emptyText="Nenhum módulo identificado ainda."
        />
        <BarListCard
          title="Autores"
          items={summary.topAuthors.map(
            (x): BarListItem => ({ key: x.author, label: x.author, count: x.count }),
          )}
        />
      </div>
    </div>
  )
}

type NumeroProps = {
  titulo: string
  valor: number | string
  detalhe?: string
}

function Numero({ titulo, valor, detalhe }: NumeroProps) {
  return (
    <Card>
      <CardContent className="space-y-1">
        <p className="text-xs text-muted-foreground">{titulo}</p>
        <p className="text-2xl font-semibold">{valor}</p>
        {detalhe && <p className="text-xs text-muted-foreground">{detalhe}</p>}
      </CardContent>
    </Card>
  )
}

function formatarDias(dias: number | null) {
  if (dias === null) {
    return '-'
  }

  if (dias < 1) {
    return 'menos de 1 dia'
  }

  const inteiro = Math.round(dias)

  if (inteiro === 1) {
    return '1 dia'
  }

  return `${inteiro} dias`
}

function detalharCommits(summary: ReleaseSummary) {
  const partes = [`${summary.analyzedCommits} analisados`]

  if (summary.pendingCommits > 0) {
    partes.push(`${summary.pendingCommits} na fila`)
  }

  if (summary.notAnalyzedCommits > 0) {
    partes.push(`${summary.notAnalyzedCommits} não analisados`)
  }

  if (summary.failedCommits > 0) {
    partes.push(`${summary.failedCommits} com falha`)
  }

  return partes.join(' · ')
}
