import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { ExternalLink, List, Pencil, RefreshCw, Rocket, Trash2 } from 'lucide-react'
import { toast } from 'sonner'
import {
  analyzeRelease,
  deleteRelease,
  getRelease,
  publishRelease,
  type ReleaseCommit,
  type ReleaseDetail,
  type ReleaseSummary,
} from '@/api/releases'
import type { ChangeType } from '@/api/types'
import { BackButton } from '@/components/BackButton'
import { BarListCard, type BarListItem } from '@/components/BarListCard'
import {
  BreakingChangeBadge,
  ChangeTypeBadge,
  CommitStatusBadge,
  CriticalityBadge,
} from '@/components/CommitBadges'
import { PrereleaseBadge, ReleaseStatusBadge } from '@/components/ReleaseBadges'
import { Button, buttonVariants } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { useConfirm } from '@/context/confirm'

/** Ordem dos grupos do changelog: o que mais interessa a quem le vem primeiro. */
const ordemDosTipos: { type: ChangeType; title: string }[] = [
  { type: 'Feature', title: 'Funcionalidades' },
  { type: 'Improvement', title: 'Melhorias' },
  { type: 'Fix', title: 'Correções' },
  { type: 'Security', title: 'Segurança' },
  { type: 'Performance', title: 'Performance' },
  { type: 'Refactor', title: 'Refatorações' },
  { type: 'Chore', title: 'Manutenção' },
]

export function ReleaseDetailPage() {
  const { id } = useParams()

  // key: abrir outra release remonta a tela e busca de novo
  return <DetalheRelease key={id} id={Number(id)} />
}

function DetalheRelease({ id }: { id: number }) {
  const [release, setRelease] = useState<ReleaseDetail | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    // so ignora a resposta se a tela ja mudou; cancelar gerava excecao no backend
    let ignorar = false

    getRelease(id)
      .then((resposta) => {
        if (!ignorar) setRelease(resposta)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })
      .finally(() => {
        if (!ignorar) setCarregando(false)
      })

    return () => {
      ignorar = true
    }
  }, [id])

  if (carregando) {
    return <Skeleton className="h-96 w-full rounded-xl" />
  }

  if (erro || !release) {
    return (
      <div className="flex items-center gap-3">
        <BackButton to="/releases" label="Releases" />
        <p className="text-sm text-destructive">Erro ao carregar a release: {erro}</p>
      </div>
    )
  }

  const summary = release.summary

  function contar(type: ChangeType) {
    const item = summary.byChangeType.find((x) => x.changeType === type)

    if (item) {
      return item.count
    }

    return 0
  }

  return (
    <div className="space-y-5">
      <Cabecalho release={release} onAtualizada={setRelease} />

      <div className="grid gap-4 sm:grid-cols-3 lg:grid-cols-6">
        <Numero
          titulo="Commits"
          valor={summary.commits}
          detalhe={detalharCommits(summary)}
        />
        <Numero titulo="Funcionalidades" valor={contar('Feature')} />
        <Numero titulo="Melhorias" valor={contar('Improvement')} />
        <Numero titulo="Correções" valor={contar('Fix')} />
        <Numero
          titulo="Breaking changes"
          valor={summary.breakingChanges}
          destaque={summary.breakingChanges > 0}
        />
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

      {release.notes && (
        <Card>
          <CardHeader>
            <CardTitle className="text-base">Notas da versão</CardTitle>
          </CardHeader>
          <CardContent>
            <p className="text-sm leading-relaxed whitespace-pre-wrap">{release.notes}</p>
          </CardContent>
        </Card>
      )}

      <Changelog release={release} />
    </div>
  )
}

/** Voltar, versao, situacao, link pro GitHub e de onde o intervalo comeca. */
type CabecalhoProps = {
  release: ReleaseDetail
  /** chamado com a release ja alterada (publicada, commits na fila), pra tela atualizar */
  onAtualizada: (release: ReleaseDetail) => void
}

function Cabecalho({ release, onAtualizada }: CabecalhoProps) {
  const navigate = useNavigate()
  const confirmar = useConfirm()
  const [executando, setExecutando] = useState(false)

  const rascunho = release.status === 'Draft'

  async function publicar() {
    const confirmado = await confirmar({
      title: `Publicar a versão ${release.tagName} no GitHub?`,
      description:
        'A release é criada no GitHub. Se a tag ainda não existir, ela é criada no último commit do target.',
      confirmLabel: 'Publicar',
    })

    if (!confirmado) {
      return
    }

    setExecutando(true)

    try {
      const publicada = await publishRelease(release.id)
      onAtualizada(publicada)
      toast.success('Release publicada no GitHub.')
    } catch (e) {
      toast.error((e as Error).message)
    } finally {
      setExecutando(false)
    }
  }

  // nao analisados (importacao) e os que falharam
  const paraAnalisar = release.summary.notAnalyzedCommits + release.summary.failedCommits

  async function analisar() {
    const confirmado = await confirmar({
      title: `Analisar ${paraAnalisar} commit(s) da versão ${release.tagName}?`,
      description:
        'Os commits que ainda não foram analisados, ou que falharam, entram na fila de análise. Cada um leva de 1 a 3 minutos.',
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
      toast.error((e as Error).message)
    } finally {
      setExecutando(false)
    }
  }

  async function excluir() {
    let descricao = 'O rascunho é apagado do ChangeTrace. Os commits voltam pra Em desenvolvimento.'

    if (!rascunho) {
      descricao =
        'A release é apagada aqui e no GitHub. A tag continua existindo no GitHub. Os commits voltam pra Em desenvolvimento.'
    }

    const confirmado = await confirmar({
      title: `Excluir a release ${release.tagName}?`,
      description: descricao,
      confirmLabel: 'Excluir',
      destructive: true,
    })

    if (!confirmado) {
      return
    }

    setExecutando(true)

    try {
      await deleteRelease(release.id)
      toast.success('Release excluída.')
      navigate('/releases')
    } catch (e) {
      toast.error((e as Error).message)
      setExecutando(false)
    }
  }

  return (
    <div className="flex items-start gap-3">
      <BackButton to="/releases" label="Releases" />

      <div className="min-w-0 flex-1 space-y-2">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="flex flex-wrap items-center gap-3">
            <h2 className="font-mono text-2xl font-semibold tracking-tight">{release.tagName}</h2>
            {release.title && (
              <span className="text-xl text-muted-foreground">{release.title}</span>
            )}
            <ReleaseStatusBadge value={release.status} size="md" />
            {release.isPrerelease && <PrereleaseBadge size="md" />}
          </div>

          <div className="flex flex-wrap gap-2">
            <Link
              to={`/commits?releaseId=${release.id}&tag=${encodeURIComponent(release.tagName)}`}
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              <List />
              Ver commits
            </Link>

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
                variant="outline"
                size="sm"
                disabled={executando}
                onClick={() => void analisar()}
              >
                <RefreshCw />
                Analisar {paraAnalisar} commit(s)
              </Button>
            )}

            <Link
              to={`/releases/${release.id}/editar`}
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              <Pencil />
              Editar
            </Link>

            <Button
              variant="outline"
              size="sm"
              disabled={executando}
              onClick={() => void excluir()}
            >
              <Trash2 />
              Excluir
            </Button>

            {rascunho && (
              <Button size="sm" disabled={executando} onClick={() => void publicar()}>
                <Rocket />
                Publicar
              </Button>
            )}
          </div>
        </div>

        <p className="text-sm text-muted-foreground">
          {release.publishedAt
            ? `Publicada em ${new Date(release.publishedAt).toLocaleString('pt-BR')}`
            : `Rascunho criado em ${new Date(release.createdAt).toLocaleString('pt-BR')}`}
          {release.authorLogin && ` por ${release.authorLogin}`}
          {release.previousTagName && ` · desde ${release.previousTagName}`}
        </p>
      </div>
    </div>
  )
}

type NumeroProps = {
  titulo: string
  valor: number | string
  detalhe?: string
  /** pinta o valor de vermelho, como um alerta */
  destaque?: boolean
}

/** Cartao de um numero do mini dashboard. */
function Numero({ titulo, valor, detalhe, destaque }: NumeroProps) {
  return (
    <Card>
      <CardContent className="space-y-1">
        <p className="text-xs text-muted-foreground">{titulo}</p>
        <p className={destaque ? 'text-2xl font-semibold text-red-400' : 'text-2xl font-semibold'}>
          {valor}
        </p>
        {detalhe && <p className="text-xs text-muted-foreground">{detalhe}</p>}
      </CardContent>
    </Card>
  )
}

/** Commits agrupados: breaking primeiro, depois por tipo, por ultimo os que esperam analise. */
function Changelog({ release }: { release: ReleaseDetail }) {
  const breaking: ReleaseCommit[] = []
  const aguardando: ReleaseCommit[] = []
  const porTipo = new Map<ChangeType, ReleaseCommit[]>()

  for (const commit of release.commits) {
    if (commit.isBreakingChange) {
      breaking.push(commit)
    } else if (commit.changeType === null) {
      aguardando.push(commit)
    } else {
      const lista = porTipo.get(commit.changeType) ?? []
      lista.push(commit)
      porTipo.set(commit.changeType, lista)
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">Changelog ({release.commits.length})</CardTitle>
      </CardHeader>

      <CardContent className="space-y-6">
        {release.commits.length === 0 && (
          <p className="text-sm text-muted-foreground">Nenhum commit vinculado a esta release.</p>
        )}

        <GrupoChangelog titulo="Breaking changes" commits={breaking} />

        {ordemDosTipos.map((grupo) => (
          <GrupoChangelog
            key={grupo.type}
            titulo={grupo.title}
            commits={porTipo.get(grupo.type) ?? []}
          />
        ))}

        <GrupoChangelog titulo="Aguardando análise" commits={aguardando} />
      </CardContent>
    </Card>
  )
}

function GrupoChangelog({ titulo, commits }: { titulo: string; commits: ReleaseCommit[] }) {
  if (commits.length === 0) {
    return null
  }

  return (
    <section className="space-y-2">
      <h3 className="text-xs font-semibold tracking-wider text-muted-foreground uppercase">
        {titulo} ({commits.length})
      </h3>

      <ul className="divide-y rounded-lg border">
        {commits.map((commit) => (
          <li key={commit.id}>
            <Link
              to={`/commits/${commit.id}`}
              className="flex items-start gap-3 px-4 py-3 transition-colors hover:bg-muted/50"
            >
              <div className="flex shrink-0 flex-wrap gap-1.5 pt-0.5">
                {commit.changeType && <ChangeTypeBadge value={commit.changeType} />}
                {commit.criticality && <CriticalityBadge value={commit.criticality} />}
                {commit.isBreakingChange && <BreakingChangeBadge />}
                {commit.changeType === null && <CommitStatusBadge value={commit.status} />}
              </div>

              <div className="min-w-0 flex-1">
                {/* o resumo da IA explica melhor; sem analise, fica a mensagem do commit */}
                <p className="text-sm">{commit.summary ?? commit.message.split('\n')[0]}</p>
                <p className="mt-0.5 text-xs text-muted-foreground">
                  <span className="font-mono">{commit.commitSha.slice(0, 7)}</span>
                  {commit.authorName && ` · ${commit.authorName}`}
                  {` · ${new Date(commit.commitTimestamp).toLocaleDateString('pt-BR')}`}
                </p>
              </div>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
}

/** "34 dias", "1 dia", "menos de 1 dia". */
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

/** Linha de baixo do cartao de commits: analisados, na fila, nao analisados e falhas. */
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
