import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import {
  Database,
  FlaskConical,
  MapPin,
  RefreshCw,
  Package,
  Plug,
  Settings,
  TriangleAlert,
  type LucideIcon,
} from 'lucide-react'
import { toast } from 'sonner'
import { analyzeCommit, getCommit } from '@/api/commits'
import type { CommitAnalysis, CommitDetail, CommitFile } from '@/api/types'
import {
  ChangeTypeBadge,
  CommitStatusBadge,
  ConfidenceIndicator,
  CriticalityBadge,
} from '@/components/CommitBadges'
import { BackButton } from '@/components/BackButton'
import { SortableHead } from '@/components/SortableHead'
import { DevelopmentBadge, ReleaseTagBadge } from '@/components/ReleaseBadges'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { useAlert } from '@/context/alert'
import {
  Table,
  TableBody,
  TableCell,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { sortRows, type Sort } from '@/lib/sort'

function valorDoArquivo(file: CommitFile, coluna: string) {
  if (coluna === 'file') return file.fileName
  if (coluna === 'status') return file.status
  if (coluna === 'changes') return file.additions + file.deletions
  return null
}

function Campo({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <div className="space-y-1.5">
      <p className="text-sm text-muted-foreground">{titulo}</p>
      <div className="text-base">{children}</div>
    </div>
  )
}

export function CommitDetailPage() {
  const { id } = useParams()

  const [commit, setCommit] = useState<CommitDetail | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [ordemArquivos, setOrdemArquivos] = useState<Sort>(null)

  useEffect(() => {
    // so ignora a resposta se o id mudou; cancelar gerava excecao no backend
    let ignorar = false

    setCarregando(true)
    setErro(null)

    getCommit(Number(id))
      .then((commit) => {
        if (!ignorar) setCommit(commit)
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

  if (carregando) return <Skeleton className="h-96 w-full rounded-xl" />

  if (erro) {
    return (
      <Card className="border-destructive/40">
        <CardContent className="text-sm text-destructive">
          Erro ao carregar o commit: {erro}
        </CardContent>
      </Card>
    )
  }

  if (!commit) return <p className="text-sm text-muted-foreground">Commit não encontrado.</p>

  return (
    <div className="tamanho-original space-y-5">
      {/* voltar a esquerda; titulo e detalhes alinhados ao lado dele */}
      <div className="flex items-start gap-3">
        <BackButton to="/commits" label="Commits" />

        <div className="min-w-0 flex-1 space-y-2">
          {/* status a direita do titulo: na linha de detalhes o badge ficava mais alto que o texto */}
          <div className="flex items-center justify-between gap-4">
            <h2 className="text-2xl font-semibold tracking-tight">
              {commit.message.split('\n')[0]}
            </h2>
            <div className="flex shrink-0 items-center gap-2">
              <CommitStatusBadge value={commit.status} size="md" />
              <BotaoAnalisar commit={commit} onAnalisado={setCommit} />
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
            <span className="font-mono text-xs">{commit.commitSha.slice(0, 10)}</span>
            <span>·</span>
            <span>{commit.repositoryFullName}</span>
            <span>·</span>
            <span>{commit.authorName ?? 'autor desconhecido'}</span>
            <span>·</span>
            <span>{new Date(commit.commitTimestamp).toLocaleString('pt-BR')}</span>
            <span>·</span>
            {commit.releaseId && commit.releaseTag ? (
              <Link to={`/releases/${commit.releaseId}`} title="Abrir a release">
                <ReleaseTagBadge tag={commit.releaseTag} />
              </Link>
            ) : (
              <DevelopmentBadge />
            )}
          </div>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <Card>
          <CardContent>
            <Campo titulo="Linhas adicionadas">
              <span className="font-mono text-2xl font-semibold text-emerald-400">+{commit.additions}</span>
            </Campo>
          </CardContent>
        </Card>

        <Card>
          <CardContent>
            <Campo titulo="Linhas removidas">
              <span className="font-mono text-2xl font-semibold text-red-400">-{commit.deletions}</span>
            </Campo>
          </CardContent>
        </Card>

        <Card>
          <CardContent>
            <Campo titulo="Arquivos alterados">
              <span className="font-mono text-2xl font-semibold">{commit.changedFilesCount}</span>
            </Campo>
          </CardContent>
        </Card>
      </div>

      {commit.errorMessage && (
        <Card className="border-destructive/40">
          <CardHeader>
            <CardTitle className="text-sm">Erro no processamento</CardTitle>
          </CardHeader>
          <CardContent>
            <pre className="text-xs whitespace-pre-wrap text-destructive">
              {commit.errorMessage}
            </pre>
          </CardContent>
        </Card>
      )}

      <Card>
        <CardHeader className="flex flex-row items-center justify-between">
          <CardTitle className="text-base">Análise</CardTitle>
        </CardHeader>

        <CardContent>
          {/* commit ainda nao processado nao tem analise */}
          {commit.analysis === null ? (
            <p className="text-sm text-muted-foreground">
              Este commit ainda não foi analisado.
            </p>
          ) : (
            <div className="space-y-6">
              <div className="space-y-2">
                <p className="text-xl leading-relaxed">{commit.analysis.summary}</p>

                {commit.analysis.location && (
                  <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
                    <MapPin className="size-4 shrink-0" />
                    Onde fica: <span className="text-foreground">{commit.analysis.location}</span>
                  </p>
                )}
              </div>

              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                <Bloco titulo="Tipo">
                  <ChangeTypeBadge value={commit.analysis.changeType} size="md" />
                </Bloco>

                <Bloco titulo="Criticidade">
                  <CriticalityBadge value={commit.analysis.criticality} size="md" />
                </Bloco>

                <Bloco titulo="Confiança">
                  <ConfidenceIndicator value={commit.analysis.confidence} />
                </Bloco>

                {commit.analysis.reviewEffort !== null && (
                  <Bloco titulo="Esforço de revisão">
                    <EsforcoRevisao value={commit.analysis.reviewEffort} />
                  </Bloco>
                )}
              </div>

              <div className="grid gap-4 lg:grid-cols-2">
                <Bloco titulo="Módulos afetados">
                  {commit.analysis.modules.length === 0 ? (
                    <span className="text-muted-foreground">-</span>
                  ) : (
                    <div className="flex flex-wrap gap-2">
                      {commit.analysis.modules.map((modulo) => (
                        <Badge key={modulo} variant="secondary" className="h-7 px-3 text-sm">
                          {modulo}
                        </Badge>
                      ))}
                    </div>
                  )}
                </Bloco>

                {commit.analysis.reviewEffort !== null && (
                  <Bloco titulo="Impacto técnico">
                    <Indicadores analysis={commit.analysis} />
                  </Bloco>
                )}
              </div>

              {/* analises antigas nao tem topicos: mostram o texto corrido de antes */}
              {commit.analysis.reviewEffort === null ? (
                <div className="grid gap-4 lg:grid-cols-2">
                  <Bloco titulo="Impacto funcional">
                    <p className="leading-relaxed">{commit.analysis.functionalImpact ?? '-'}</p>
                  </Bloco>

                  <Bloco titulo="Impacto técnico">
                    <p className="leading-relaxed">{commit.analysis.technicalImpact ?? '-'}</p>
                  </Bloco>
                </div>
              ) : (
                <Topicos analysis={commit.analysis} />
              )}

              <p className="text-sm text-muted-foreground">
                Analisado por {commit.analysis.provider}
                {commit.analysis.model && ` / ${commit.analysis.model}`} em{' '}
                {new Date(commit.analysis.analyzedAt).toLocaleString('pt-BR')}
              </p>
            </div>
          )}
        </CardContent>
      </Card>

      <Card className="overflow-hidden">
        <CardHeader>
          <CardTitle className="text-base">Arquivos alterados ({commit.files.length})</CardTitle>
        </CardHeader>

        <CardContent className="px-0">
          {commit.files.length === 0 ? (
            <p className="px-6 text-sm text-muted-foreground">Nenhum arquivo registrado.</p>
          ) : (
            <Table>
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <SortableHead
                    label="Arquivo"
                    column="file"
                    sort={ordemArquivos}
                    onSort={setOrdemArquivos}
                  />
                  <SortableHead
                    label="Status"
                    column="status"
                    sort={ordemArquivos}
                    onSort={setOrdemArquivos}
                    className="w-[120px]"
                  />
                  <SortableHead
                    label="Alterações"
                    column="changes"
                    sort={ordemArquivos}
                    onSort={setOrdemArquivos}
                    className="w-[140px] text-right"
                  />
                </TableRow>
              </TableHeader>

              <TableBody>
                {sortRows(commit.files, ordemArquivos, valorDoArquivo).map((file) => (
                  <TableRow key={file.fileName}>
                    <TableCell className="font-mono text-sm">{file.fileName}</TableCell>
                    <TableCell className="text-muted-foreground">{file.status}</TableCell>
                    <TableCell className="text-right font-mono text-sm">
                      <span className="text-emerald-400">+{file.additions}</span>{' '}
                      <span className="text-red-400">-{file.deletions}</span>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Anotações ({commit.annotations.length})</CardTitle>
        </CardHeader>

        <CardContent>
          {commit.annotations.length === 0 ? (
            <p className="text-sm text-muted-foreground">Nenhuma anotação.</p>
          ) : (
            <ul className="divide-y">
              {commit.annotations.map((anotacao) => (
                <li key={anotacao.id} className="py-3 first:pt-0 last:pb-0">
                  <p className="text-sm">{anotacao.content}</p>
                  <p className="mt-1 text-xs text-muted-foreground">
                    {anotacao.author ?? 'sem autor'} ·{' '}
                    {new Date(anotacao.createdAt).toLocaleString('pt-BR')}
                  </p>
                </li>
              ))}
            </ul>
          )}
        </CardContent>
      </Card>
    </div>
  )
}

function Bloco({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <div className="space-y-3 rounded-lg border bg-muted/30 p-4">
      <p className="text-sm font-medium text-muted-foreground">{titulo}</p>
      <div className="text-base">{children}</div>
    </div>
  )
}

type Indicador = {
  ativo: boolean | null
  icone: LucideIcon
  texto: string
}

function Indicadores({ analysis }: { analysis: CommitAnalysis }) {
  const indicadores: Indicador[] = [
    { ativo: analysis.changesDatabase, icone: Database, texto: 'Altera banco' },
    { ativo: analysis.changesApi, icone: Plug, texto: 'Altera API/contrato' },
    { ativo: analysis.addsDependency, icone: Package, texto: 'Nova dependência' },
    { ativo: analysis.changesConfig, icone: Settings, texto: 'Altera configuração' },
    { ativo: analysis.hasTests, icone: FlaskConical, texto: 'Tem testes' },
  ]

  const ativos = indicadores.filter((x) => x.ativo === true)

  if (ativos.length === 0) {
    return <span className="text-muted-foreground">Nenhum.</span>
  }

  return (
    <div className="flex flex-wrap gap-2">
      {ativos.map((indicador) => (
        <Badge key={indicador.texto} variant="outline" className="h-7 gap-1.5 px-3 text-sm">
          <indicador.icone className="size-4" />
          {indicador.texto}
        </Badge>
      ))}
    </div>
  )
}

function Topicos({ analysis }: { analysis: CommitAnalysis }) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <Bloco titulo="Mudanças funcionais">
        {analysis.userChanges.length === 0 ? (
          <span className="text-muted-foreground">Nenhuma mudança funcional.</span>
        ) : (
          <ul className="list-disc space-y-2 pl-5 leading-relaxed">
            {analysis.userChanges.map((topico) => (
              <li key={topico}>{topico}</li>
            ))}
          </ul>
        )}
      </Bloco>

      <Bloco titulo="Pontos de atenção">
        {analysis.attentionPoints.length === 0 ? (
          <span className="text-muted-foreground">Nenhum ponto de atenção.</span>
        ) : (
          <ul className="space-y-2 leading-relaxed">
            {analysis.attentionPoints.map((topico) => (
              <li key={topico} className="flex gap-2">
                <TriangleAlert className="mt-1 size-4 shrink-0 text-amber-500" />
                <span>{topico}</span>
              </li>
            ))}
          </ul>
        )}
      </Bloco>
    </div>
  )
}

const rotulosEsforco = ['Trivial', 'Baixo', 'Moderado', 'Alto', 'Muito alto']

function EsforcoRevisao({ value }: { value: number }) {
  const barras = [1, 2, 3, 4, 5]

  return (
    <div className="flex items-center gap-2" title={`${value} de 5`}>
      <div className="flex gap-0.5">
        {barras.map((barra) => (
          <span
            key={barra}
            className={
              barra <= value ? 'h-4 w-2.5 rounded-sm bg-primary' : 'h-4 w-2.5 rounded-sm bg-muted'
            }
          />
        ))}
      </div>
      <span className="font-medium">{rotulosEsforco[value - 1]}</span>
    </div>
  )
}

type BotaoAnalisarProps = {
  commit: CommitDetail
  onAnalisado: (commit: CommitDetail) => void
}

/** Manda o commit pra fila, mesmo ja analisado: a analise nova substitui a antiga. */
function BotaoAnalisar({ commit, onAnalisado }: BotaoAnalisarProps) {
  const alertar = useAlert()
  const [enviando, setEnviando] = useState(false)

  // so na fila bloqueia: "analisando" pode ter travado (backend parado no meio) e o botao destrava
  const naFila = commit.status === 'Pending'

  let texto = 'Analisar'

  if (commit.analysis !== null) {
    texto = 'Analisar de novo'
  }

  async function analisar() {
    setEnviando(true)

    try {
      const atualizado = await analyzeCommit(commit.id)
      onAnalisado(atualizado)
      toast.success('Commit na fila de análise.')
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
    <Button
      variant="outline"
      size="sm"
      disabled={enviando || naFila}
      onClick={() => void analisar()}
    >
      <RefreshCw />
      {texto}
    </Button>
  )
}
