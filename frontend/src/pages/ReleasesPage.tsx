import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { FileText, Filter, GitBranch, Loader2, Plus, RefreshCw, Sparkles, TriangleAlert, X } from 'lucide-react'
import { toast } from 'sonner'
import {
  analyzeUnreleased,
  generateReleaseContent,
  getUnreleased,
  listReleases,
  type ListReleasesParams,
  type ReleaseListItem,
  type ReleaseStatus,
  type UnreleasedSummary,
} from '@/api/releases'
import type { PagedResult } from '@/api/types'
import { PrereleaseBadge, ReleaseStatusBadge } from '@/components/ReleaseBadges'
import { RowActions } from '@/components/RowActions'
import { SortableHead } from '@/components/SortableHead'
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
import { useAlert } from '@/context/alert'
import { toSortQuery, type Sort } from '@/lib/sort'

const TODAS = 'all'

type ReleaseFilterValues = {
  from: string
  to: string
  status: ReleaseStatus | ''
  search: string
}

const emptyFilters: ReleaseFilterValues = { from: '', to: '', status: '', search: '' }

const INTERVALO_ATUALIZACAO_MS = 5000

function montarParametros(
  repositoryId: number,
  pagina: number,
  filtros: ReleaseFilterValues,
  ordem: Sort,
): ListReleasesParams {
  return {
    repositoryId,
    page: pagina,
    pageSize: 20,
    // "De" comeca a meia-noite e "Ate" termina no fim do dia, no fuso do navegador
    from: filtros.from ? new Date(`${filtros.from}T00:00:00`).toISOString() : undefined,
    to: filtros.to ? new Date(`${filtros.to}T23:59:59.999`).toISOString() : undefined,
    status: filtros.status || undefined,
    search: filtros.search.trim() || undefined,
    ...toSortQuery(ordem),
  }
}

function gerandoConteudo(release: ReleaseListItem) {
  return release.contentStatus === 'Pending' || release.contentStatus === 'Processing'
}

export function ReleasesPage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  // key: trocar de repositorio remonta a tela, com filtros e pagina zerados
  return <ReleasesList key={current.id} repositoryId={current.id} />
}

function ReleasesList({ repositoryId }: { repositoryId: number }) {
  const alertar = useAlert()
  const navigate = useNavigate()

  const [resultado, setResultado] = useState<PagedResult<ReleaseListItem> | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [pagina, setPagina] = useState(1)
  const [filtros, setFiltros] = useState<ReleaseFilterValues>(emptyFilters)
  const [ordem, setOrdem] = useState<Sort>(null)
  const [enviandoId, setEnviandoId] = useState<number | null>(null)

  useEffect(() => {
    // so ignora a resposta se a tela ja mudou; cancelar gerava excecao no backend
    let ignorar = false

    listReleases(montarParametros(repositoryId, pagina, filtros, ordem))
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
  }, [repositoryId, pagina, filtros, ordem])

  const algumaGerando = resultado !== null && resultado.items.some(gerandoConteudo)

  // enquanto alguma release esta gerando conteudo, a lista se atualiza sozinha
  useEffect(() => {
    if (!algumaGerando) {
      return
    }

    const timer = setInterval(() => {
      listReleases(montarParametros(repositoryId, pagina, filtros, ordem))
        .then(setResultado)
        .catch(() => {
          // falha passageira: tenta de novo no proximo intervalo
        })
    }, INTERVALO_ATUALIZACAO_MS)

    return () => {
      clearInterval(timer)
    }
  }, [algumaGerando, repositoryId, pagina, filtros, ordem])

  async function gerarConteudo(release: ReleaseListItem) {
    setEnviandoId(release.id)

    try {
      await generateReleaseContent(release.id)
      setResultado(await listReleases(montarParametros(repositoryId, pagina, filtros, ordem)))
      toast.success(`Gerando o conteúdo da versão ${release.tagName}.`)
    } catch (e) {
      await alertar({
        title: 'Não foi possível gerar o conteúdo',
        description: (e as Error).message,
      })
    } finally {
      setEnviandoId(null)
    }
  }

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

  // ordem nova comeca da primeira pagina, igual filtro novo
  function ordenar(novaOrdem: Sort) {
    setCarregando(true)
    setErro(null)
    setOrdem(novaOrdem)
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
                  <SortableHead label="Versão" column="version" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Título" column="title" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Situação" column="status" sort={ordem} onSort={ordenar} />
                  <SortableHead label="Publicada em" column="publishedAt" sort={ordem} onSort={ordenar} />
                  <SortableHead
                    label="Commits"
                    column="commits"
                    sort={ordem}
                    onSort={ordenar}
                    className="text-right"
                  />
                  <SortableHead
                    label="Funcionalidades"
                    column="features"
                    sort={ordem}
                    onSort={ordenar}
                    className="text-right"
                  />
                  <SortableHead
                    label="Melhorias"
                    column="improvements"
                    sort={ordem}
                    onSort={ordenar}
                    className="text-right"
                  />
                  <SortableHead
                    label="Correções"
                    column="fixes"
                    sort={ordem}
                    onSort={ordenar}
                    className="text-right"
                  />
                </TableRow>
              </TableHeader>

              <TableBody>
                {resultado.items.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={9} className="h-24 text-center text-muted-foreground">
                      Nenhuma release encontrada.
                    </TableCell>
                  </TableRow>
                )}

                {resultado.items.map((release) => (
                  <TableRow key={release.id} className="cursor-pointer" onClick={() => abrir(release)}>
                    {/* acoes sempre na primeira coluna; stopPropagation: o clique nao abre a release */}
                    <TableCell>
                      <div className="flex items-center gap-0.5" onClick={(e) => e.stopPropagation()}>
                        <RowActions onView={() => abrir(release)} />
                        <BotaoConteudo
                          release={release}
                          enviando={enviandoId === release.id}
                          onGerar={() => void gerarConteudo(release)}
                          onAbrir={() => navigate(`/releases/${release.id}/conteudo`)}
                        />
                      </div>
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

type BotaoConteudoProps = {
  release: ReleaseListItem
  enviando: boolean
  onGerar: () => void
  onAbrir: () => void
}

function BotaoConteudo({ release, enviando, onGerar, onAbrir }: BotaoConteudoProps) {
  // rascunho nao tem commits vinculados: o backend calcula o intervalo e valida ao gerar
  const rascunho = release.status === 'Draft'

  if (!rascunho && release.commits === 0) {
    return null
  }

  if (gerandoConteudo(release)) {
    return (
      <Button variant="ghost" size="icon-sm" title="Gerando conteúdo..." aria-label="Gerando conteúdo" disabled>
        <Loader2 className="animate-spin" />
      </Button>
    )
  }

  if (release.contentStatus === 'Done') {
    return (
      <Button variant="ghost" size="icon-sm" title="Ver conteúdo" aria-label="Ver conteúdo" onClick={onAbrir}>
        <FileText />
      </Button>
    )
  }

  // a tela de conteudo mostra o erro e deixa tentar de novo
  if (release.contentStatus === 'Failed') {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        title="A geração do conteúdo falhou: ver erro"
        aria-label="Ver erro da geração do conteúdo"
        className="text-destructive hover:text-destructive"
        onClick={onAbrir}
      >
        <TriangleAlert />
      </Button>
    )
  }

  if (!rascunho && release.unanalyzedCommits > 0) {
    return (
      // o title fica no span: botao desabilitado nao mostra dica em todo navegador
      <span title={`${release.unanalyzedCommits} commit(s) sem análise. Analise todos para gerar o conteúdo.`}>
        <Button variant="ghost" size="icon-sm" aria-label="Gerar conteúdo" disabled>
          <Sparkles />
        </Button>
      </span>
    )
  }

  return (
    <Button
      variant="ghost"
      size="icon-sm"
      title="Gerar conteúdo"
      aria-label="Gerar conteúdo"
      disabled={enviando}
      onClick={onGerar}
    >
      <Sparkles />
    </Button>
  )
}

function CartaoEmDesenvolvimento({ repositoryId }: { repositoryId: number }) {
  const alertar = useAlert()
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
      await alertar({
        title: 'Não foi possível mandar para análise',
        description: (e as Error).message,
      })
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

function FiltrosReleases({ applied, onApply }: FiltrosReleasesProps) {
  // rascunho: o que esta nos campos so vira filtro ao clicar em Filtrar
  const [draft, setDraft] = useState(applied)

  // sempre um objeto novo: filtro igual ao anterior tambem refaz a busca
  function aplicar(evento: React.FormEvent) {
    evento.preventDefault()
    onApply({ ...draft })
  }

  function limpar() {
    setDraft(emptyFilters)
    onApply({ ...emptyFilters })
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
