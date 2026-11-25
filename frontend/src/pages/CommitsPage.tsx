import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { X } from 'lucide-react'
import { toast } from 'sonner'
import { analyzeCommit, listCommits } from '@/api/commits'
import type { CommitListItem, PagedResult } from '@/api/types'
import {
  ChangeTypeBadge,
  CommitStatusBadge,
  CriticalityBadge,
  TicketBadge,
} from '@/components/CommitBadges'
import { CommitFilters } from '@/components/CommitFilters'
import { CommitLegend } from '@/components/CommitLegend'
import { DevelopmentBadge, ReleaseTagBadge } from '@/components/ReleaseBadges'
import { RowActions } from '@/components/RowActions'
import { SortableHead } from '@/components/SortableHead'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { useCurrentRepository } from '@/context/current-repository'
import { useAlert } from '@/context/alert'
import {
  emptyCommitFilters,
  toCommitQuery,
  type CommitFilterValues,
} from '@/lib/commit-filters'
import { toSortQuery, type Sort } from '@/lib/sort'

export function CommitsPage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  // key: trocar de repositorio remonta a lista, e a paginacao volta pra 1 sozinha
  return <CommitsList key={current.id} repositoryId={current.id} />
}

function CommitsList({ repositoryId }: { repositoryId: number }) {
  const alertar = useAlert()
  const navigate = useNavigate()

  // "Ver commits" da tela de releases chega com ?releaseId=&tag= ou ?unreleased=true
  const [searchParams, setSearchParams] = useSearchParams()
  const releaseIdParam = searchParams.get('releaseId')
  const releaseTag = searchParams.get('tag')
  const unreleased = searchParams.get('unreleased') === 'true'

  let releaseId: number | undefined = undefined

  if (releaseIdParam) {
    releaseId = Number(releaseIdParam)
  }

  const [resultado, setResultado] = useState<PagedResult<CommitListItem> | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [pagina, setPagina] = useState(1)
  const [filtros, setFiltros] = useState<CommitFilterValues>(emptyCommitFilters)
  const [ordem, setOrdem] = useState<Sort>(null)
  const [enviandoId, setEnviandoId] = useState<number | null>(null)

  useEffect(() => {
    // nao cancela a requisicao: so ignora a resposta se a tela ja mudou.
    // cancelar gerava OperationCanceledException no backend a cada montagem
    let ignorar = false

    setCarregando(true)
    setErro(null)

    listCommits({
      repositoryId,
      page: pagina,
      pageSize: 20,
      ...toCommitQuery(filtros),
      ...toSortQuery(ordem),
      releaseId,
      unreleased: unreleased ? 'true' : undefined,
    })
      .then((resultado) => {
        if (!ignorar) setResultado(resultado)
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
  }, [repositoryId, pagina, filtros, ordem, releaseId, unreleased])

  // ordem nova comeca da primeira pagina, igual filtro novo
  function ordenar(novaOrdem: Sort) {
    setOrdem(novaOrdem)
    setPagina(1)
  }

  // manda pra fila e so troca o status da linha, sem recarregar a lista
  async function analisar(commit: CommitListItem) {
    setEnviandoId(commit.id)

    try {
      const atualizado = await analyzeCommit(commit.id)

      setResultado((atual) => {
        if (atual === null) return atual

        return {
          ...atual,
          items: atual.items.map((item) =>
            item.id === commit.id ? { ...item, status: atualizado.status } : item,
          ),
        }
      })

      toast.success('Commit na fila de análise.')
    } catch (e) {
      await alertar({
        title: 'Não foi possível mandar para análise',
        description: (e as Error).message,
      })
    } finally {
      setEnviandoId(null)
    }
  }

  function limparFiltroDeVersao() {
    setSearchParams({})
    setPagina(1)
  }

  return (
    <div className="space-y-5">
      <div className="flex items-start justify-between gap-3">
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Commits</h2>
          <p className="text-sm text-muted-foreground">
            Histórico de mudanças analisadas pelo ChangeTrace.
          </p>
        </div>

        <CommitLegend />
      </div>

      <CommitFilters
        applied={filtros}
        onApply={(novosFiltros) => {
          setFiltros(novosFiltros)
          // filtro novo comeca da primeira pagina
          setPagina(1)
        }}
      />

      {(releaseId !== undefined || unreleased) && (
        <div className="flex items-center gap-2 text-sm">
          <span className="text-muted-foreground">Mostrando só:</span>
          {unreleased ? (
            <span className="font-medium">commits em desenvolvimento</span>
          ) : (
            <ReleaseTagBadge tag={releaseTag ?? `release ${releaseId}`} />
          )}
          <Button variant="ghost" size="sm" onClick={limparFiltroDeVersao}>
            <X />
            Mostrar todos
          </Button>
        </div>
      )}

      {carregando && <Skeleton className="h-64 w-full rounded-xl" />}

      {erro && (
        <Card className="border-destructive/40">
          <CardContent className="text-sm text-destructive">
            Erro ao carregar commits: {erro}
          </CardContent>
        </Card>
      )}

      {!carregando && !erro && resultado && (
        <>
          <Card className="overflow-hidden py-0">
            <Table>
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="w-px" />
                  <TableHead className="w-[90px]">SHA</TableHead>
                  <TableHead>Versão</TableHead>
                  <TableHead>Ticket</TableHead>
                  <SortableHead label="Mensagem" column="message" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Autor" column="author" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Data" column="date" sort={ordem} onSort={ordenar} />
                  <SortableHead
                    label="Alterações"
                    column="changes"
                    sort={ordem}
                    onSort={ordenar}
                    className="text-right"
                  />
                  <SortableHead label="Tipo" column="type" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Criticidade" column="criticality" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Status" column="status" sort={ordem} onSort={ordenar} />
                </TableRow>
              </TableHeader>

              <TableBody>
                {resultado.items.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={11} className="h-24 text-center text-muted-foreground">
                      Nenhum commit encontrado.
                    </TableCell>
                  </TableRow>
                )}

                {resultado.items.map((commit) => (
                  <TableRow
                    key={commit.id}
                    className="cursor-pointer"
                    onClick={() => navigate(`/commits/${commit.id}`)}
                  >
                    <TableCell>
                      <RowActions
                        onView={() => navigate(`/commits/${commit.id}`)}
                        onAnalyze={() => void analisar(commit)}
                        // so na fila bloqueia: "analisando" pode ter travado e o botao destrava
                        analyzeDisabled={enviandoId === commit.id || commit.status === 'Pending'}
                      />
                    </TableCell>

                    <TableCell className="font-mono text-xs text-muted-foreground">
                      {commit.commitSha.slice(0, 7)}
                    </TableCell>

                    <TableCell className="whitespace-nowrap">
                      {commit.releaseTag ? (
                        <ReleaseTagBadge tag={commit.releaseTag} />
                      ) : (
                        <DevelopmentBadge />
                      )}
                    </TableCell>

                    <TableCell className="space-x-1 whitespace-nowrap">
                      {commit.tickets?.split(', ').map((ticket) => (
                        <TicketBadge key={ticket} ticket={ticket} />
                      ))}
                    </TableCell>

                    <TableCell className="max-w-md truncate font-medium">
                      {commit.message.split('\n')[0]}
                    </TableCell>

                    <TableCell className="text-muted-foreground">
                      {commit.authorName ?? '-'}
                    </TableCell>

                    <TableCell className="whitespace-nowrap text-muted-foreground">
                      {new Date(commit.commitTimestamp).toLocaleString('pt-BR')}
                    </TableCell>

                    <TableCell className="text-right font-mono text-xs whitespace-nowrap">
                      <span className="text-emerald-400">+{commit.additions}</span>{' '}
                      <span className="text-red-400">-{commit.deletions}</span>
                    </TableCell>

                    {/* analise so existe depois do commit ser processado */}
                    <TableCell>
                      {commit.changeType ? (
                        <ChangeTypeBadge value={commit.changeType} />
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
                    </TableCell>

                    <TableCell>
                      {commit.criticality ? (
                        <CriticalityBadge value={commit.criticality} />
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
                    </TableCell>

                    <TableCell>
                      <CommitStatusBadge value={commit.status} />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Card>

          <div className="flex items-center gap-3 text-sm text-muted-foreground">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setPagina((p) => p - 1)}
              disabled={pagina <= 1}
            >
              Anterior
            </Button>

            <span>
              Página {resultado.page} de {Math.max(resultado.totalPages, 1)} ·{' '}
              {resultado.totalItems} commits
            </span>

            <Button
              variant="outline"
              size="sm"
              onClick={() => setPagina((p) => p + 1)}
              disabled={pagina >= resultado.totalPages}
            >
              Próxima
            </Button>
          </div>
        </>
      )}
    </div>
  )
}
