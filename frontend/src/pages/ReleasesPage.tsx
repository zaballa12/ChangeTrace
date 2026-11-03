import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { Filter, GitBranch, Plus, RefreshCw, TriangleAlert, X } from 'lucide-react'
import { toast } from 'sonner'
import {
  analyzeUnreleased,
  getUnreleased,
  listReleases,
  type ReleaseListItem,
  type ReleaseStatus,
  type UnreleasedSummary,
} from '@/api/releases'
import type { PagedResult } from '@/api/types'
import { PrereleaseBadge, ReleaseStatusBadge } from '@/components/ReleaseBadges'
import { RowActions } from '@/components/RowActions'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import { Skeleton } from '@/components/ui/skeleton'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

const TODAS = 'all'

/** Filtros como o usuario digitou: datas em "AAAA-MM-DD", campo vazio = sem filtro. */
type ReleaseFilterValues = {
  from: string
  to: string
  status: ReleaseStatus | ''
  search: string
}

const emptyFilters: ReleaseFilterValues = { from: '', to: '', status: '', search: '' }

export function ReleasesPage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  // key: trocar de repositorio remonta a tela, com filtros e pagina zerados
  return <ReleasesList key={current.id} repositoryId={current.id} />
}

function ReleasesList({ repositoryId }: { repositoryId: number }) {
  const navigate = useNavigate()

  const [resultado, setResultado] = useState<PagedResult<ReleaseListItem> | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [pagina, setPagina] = useState(1)
  const [filtros, setFiltros] = useState<ReleaseFilterValues>(emptyFilters)

  useEffect(() => {
    // so ignora a resposta se a tela ja mudou; cancelar gerava excecao no backend
    let ignorar = false

    listReleases({
      repositoryId,
      page: pagina,
      pageSize: 20,
      // "De" comeca a meia-noite e "Ate" termina no fim do dia, no fuso do navegador
      from: filtros.from ? new Date(`${filtros.from}T00:00:00`).toISOString() : undefined,
      to: filtros.to ? new Date(`${filtros.to}T23:59:59.999`).toISOString() : undefined,
      status: filtros.status || undefined,
      search: filtros.search.trim() || undefined,
    })
      .then((resposta) => {
        if (!ignorar) setResultado(resposta)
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
  }, [repositoryId, pagina, filtros])

  // o carregamento recomeca aqui, no clique, e nao dentro do efeito
  function mudarPagina(novaPagina: number) {
    setCarregando(true)
    setErro(null)
    setPagina(novaPagina)
  }

  function aplicarFiltros(novosFiltros: ReleaseFilterValues) {
    setCarregando(true)
    setErro(null)
    setFiltros(novosFiltros)
    // filtro novo comeca da primeira pagina
    setPagina(1)
  }

  function abrir(release: ReleaseListItem) {
    navigate(`/releases/${release.id}`)
  }

  return (
    <div className="space-y-5">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Releases</h2>
          <p className="text-sm text-muted-foreground">
            Versões do repositório, espelhadas das Releases do GitHub.
          </p>
        </div>

        <Button onClick={() => navigate('/releases/nova')}>
          <Plus />
          Nova release
        </Button>
      </div>

      <CartaoEmDesenvolvimento repositoryId={repositoryId} />

      <FiltrosReleases applied={filtros} onApply={aplicarFiltros} />

      {carregando && <Skeleton className="h-64 w-full rounded-xl" />}

      {erro && (
        <Card className="border-destructive/40">
          <CardContent className="text-sm text-destructive">
            Erro ao carregar releases: {erro}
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
                  <TableHead>Versão</TableHead>
                  <TableHead>Título</TableHead>
                  <TableHead>Situação</TableHead>
                  <TableHead>Publicada em</TableHead>
                  <TableHead className="text-right">Commits</TableHead>
                  <TableHead className="text-right">Funcionalidades</TableHead>
                  <TableHead className="text-right">Melhorias</TableHead>
                  <TableHead className="text-right">Correções</TableHead>
                  <TableHead className="text-center">Breaking</TableHead>
                </TableRow>
              </TableHeader>

              <TableBody>
                {resultado.items.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={10} className="h-24 text-center text-muted-foreground">
                      Nenhuma release encontrada.
                    </TableCell>
                  </TableRow>
                )}

                {resultado.items.map((release) => (
                  <TableRow key={release.id} className="cursor-pointer" onClick={() => abrir(release)}>
                    <TableCell>
                      <RowActions onView={() => abrir(release)} />
                    </TableCell>

                    <TableCell>
                      <div className="flex items-center gap-2">
                        <span className="font-mono font-medium">{release.tagName}</span>
                        {release.isPrerelease && <PrereleaseBadge />}
                      </div>
                    </TableCell>

                    <TableCell className="max-w-xs truncate">
                      {release.title ?? <span className="text-muted-foreground">-</span>}
                    </TableCell>

                    <TableCell>
                      <ReleaseStatusBadge value={release.status} />
                    </TableCell>

                    <TableCell className="whitespace-nowrap text-muted-foreground">
                      {release.publishedAt
                        ? new Date(release.publishedAt).toLocaleDateString('pt-BR')
                        : '-'}
                    </TableCell>

                    <TableCell className="text-right tabular-nums">
                      {release.commits}
                      {release.pendingCommits > 0 && (
                        <span
                          className="ml-1 text-xs text-muted-foreground"
                          title="Commits ainda na fila de análise"
                        >
                          ({release.pendingCommits} na fila)
                        </span>
                      )}
                    </TableCell>

                    <TableCell className="text-right tabular-nums">{release.features}</TableCell>
                    <TableCell className="text-right tabular-nums">{release.improvements}</TableCell>
                    <TableCell className="text-right tabular-nums">{release.fixes}</TableCell>

                    <TableCell className="text-center">
                      {release.breakingChanges > 0 ? (
                        <span
                          className="inline-flex items-center gap-1 font-semibold text-red-400"
                          title="Breaking changes nesta versão"
                        >
                          <TriangleAlert className="size-4" />
                          {release.breakingChanges}
                        </span>
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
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
              onClick={() => mudarPagina(pagina - 1)}
              disabled={pagina <= 1}
            >
              Anterior
            </Button>

            <span>
              Página {resultado.page} de {Math.max(resultado.totalPages, 1)} ·{' '}
              {resultado.totalItems} releases
            </span>

            <Button
              variant="outline"
              size="sm"
              onClick={() => mudarPagina(pagina + 1)}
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

/** Cartao fixo no topo: o que ainda nao saiu em nenhuma versao. */
function CartaoEmDesenvolvimento({ repositoryId }: { repositoryId: number }) {
  const navigate = useNavigate()
  const confirmar = useConfirm()
  const [resumo, setResumo] = useState<UnreleasedSummary | null>(null)
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    let ignorar = false

    getUnreleased(repositoryId)
      .then((resposta) => {
        if (!ignorar) setResumo(resposta)
      })
      .catch(() => {
        // o cartao e um complemento: se falhar, a lista continua funcionando
      })

    return () => {
      ignorar = true
    }
  }, [repositoryId])

  if (!resumo) {
    return null
  }

  const naoAnalisados = resumo.notAnalyzedCommits

  async function analisar() {
    const confirmado = await confirmar({
      title: `Analisar ${naoAnalisados} commit(s) em desenvolvimento?`,
      description:
        'Os commits em desenvolvimento que ainda não foram analisados, ou que falharam, entram na fila de análise. Cada um leva de 1 a 3 minutos.',
      confirmLabel: 'Analisar',
    })

    if (!confirmado) {
      return
    }

    setEnviando(true)

    try {
      const resposta = await analyzeUnreleased(repositoryId)
      setResumo(await getUnreleased(repositoryId))
      toast.success(`${resposta.queued} commit(s) na fila de análise.`)
    } catch (e) {
      toast.error((e as Error).message)
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Card className="border-primary/40">
      <CardContent className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <GitBranch className="mt-0.5 size-5 shrink-0 text-primary" />
          <div className="space-y-1">
            <p className="font-medium">Em desenvolvimento</p>
            <p className="text-sm text-muted-foreground">
              {resumo.commits} commit(s) que ainda não saíram em nenhuma versão ·{' '}
              {resumo.features} funcionalidade(s) · {resumo.improvements} melhoria(s) ·{' '}
              {resumo.fixes} correção(ões)
              {resumo.breakingChanges > 0 && ` · ${resumo.breakingChanges} breaking change(s)`}
              {resumo.latestCommitAt &&
                ` · último em ${new Date(resumo.latestCommitAt).toLocaleDateString('pt-BR')}`}
              {naoAnalisados > 0 && ` · ${naoAnalisados} não analisado(s)`}
            </p>
          </div>
        </div>

        <div className="flex gap-2">
          {naoAnalisados > 0 && (
            <Button variant="outline" size="sm" disabled={enviando} onClick={() => void analisar()}>
              <RefreshCw />
              Analisar
            </Button>
          )}

          <Button variant="outline" size="sm" onClick={() => navigate('/commits?unreleased=true')}>
            Ver commits
          </Button>
        </div>
      </CardContent>
    </Card>
  )
}

type FiltrosReleasesProps = {
  applied: ReleaseFilterValues
  onApply: (filters: ReleaseFilterValues) => void
}

/** Barra de filtros: periodo de publicacao, situacao e busca por tag ou titulo. */
function FiltrosReleases({ applied, onApply }: FiltrosReleasesProps) {
  // rascunho: o que esta nos campos so vira filtro ao clicar em Filtrar
  const [draft, setDraft] = useState(applied)

  function aplicar(evento: React.FormEvent) {
    evento.preventDefault()
    onApply(draft)
  }

  function limpar() {
    setDraft(emptyFilters)
    onApply(emptyFilters)
  }

  return (
    <Card>
      <CardContent>
        <form className="flex flex-wrap items-end gap-3" onSubmit={aplicar}>
          <div className="space-y-1.5">
            <Label htmlFor="releaseFrom">Publicada de</Label>
            <Input
              id="releaseFrom"
              type="date"
              value={draft.from}
              onChange={(e) => setDraft({ ...draft, from: e.target.value })}
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="releaseTo">Até</Label>
            <Input
              id="releaseTo"
              type="date"
              value={draft.to}
              onChange={(e) => setDraft({ ...draft, to: e.target.value })}
            />
          </div>

          <div className="w-44 space-y-1.5">
            <Label htmlFor="releaseStatus">Situação</Label>
            <Select
              value={draft.status || TODAS}
              onValueChange={(v) => {
                let status: ReleaseStatus | '' = ''

                if (v !== TODAS) {
                  status = v as ReleaseStatus
                }

                setDraft({ ...draft, status })
              }}
            >
              <SelectTrigger id="releaseStatus" className="w-full">
                <SelectValue>
                  {(v: string) => {
                    if (v === 'Draft') return 'Rascunho'
                    if (v === 'Published') return 'Publicada'
                    return 'Todas'
                  }}
                </SelectValue>
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={TODAS}>Todas</SelectItem>
                <SelectItem value="Draft">Rascunho</SelectItem>
                <SelectItem value="Published">Publicada</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div className="min-w-56 flex-1 space-y-1.5">
            <Label htmlFor="releaseSearch">Busca</Label>
            <Input
              id="releaseSearch"
              placeholder="Tag ou título"
              value={draft.search}
              onChange={(e) => setDraft({ ...draft, search: e.target.value })}
            />
          </div>

          <div className="flex gap-2">
            <Button type="submit">
              <Filter />
              Filtrar
            </Button>
            <Button type="button" variant="ghost" onClick={limpar}>
              <X />
              Limpar
            </Button>
          </div>
        </form>
      </CardContent>
    </Card>
  )
}
