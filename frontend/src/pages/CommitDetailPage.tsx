import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getCommit } from '@/api/commits'
import type { CommitDetail } from '@/api/types'
import {
  BreakingChangeBadge,
  ChangeTypeBadge,
  CommitStatusBadge,
  ConfidenceIndicator,
  CriticalityBadge,
} from '@/components/CommitBadges'
import { BackButton } from '@/components/BackButton'
import { ReleaseTagBadge } from '@/components/ReleaseBadges'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'

/** Rotulo e valor, do jeito que se repete nos cards. */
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
            <CommitStatusBadge value={commit.status} size="md" />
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
              <span>em desenvolvimento</span>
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
          {commit.analysis?.isBreakingChange && <BreakingChangeBadge size="md" />}
        </CardHeader>

        <CardContent>
          {/* commit ainda nao processado nao tem analise */}
          {commit.analysis === null ? (
            <p className="text-sm text-muted-foreground">
              Este commit ainda não foi analisado.
            </p>
          ) : (
            <div className="space-y-5">
              <p className="text-lg leading-relaxed">{commit.analysis.summary}</p>

              <div className="grid gap-4 sm:grid-cols-3">
                <Campo titulo="Tipo">
                  <ChangeTypeBadge value={commit.analysis.changeType} size="md" />
                </Campo>

                <Campo titulo="Criticidade">
                  <CriticalityBadge value={commit.analysis.criticality} size="md" />
                </Campo>

                <Campo titulo="Confiança">
                  <ConfidenceIndicator value={commit.analysis.confidence} />
                </Campo>
              </div>

              <Campo titulo="Módulos afetados">
                {commit.analysis.modules.length === 0 ? (
                  <span className="text-muted-foreground">-</span>
                ) : (
                  <div className="flex flex-wrap gap-1.5">
                    {commit.analysis.modules.map((modulo) => (
                      <Badge key={modulo} variant="secondary" className="h-6 px-2.5 text-sm">
                        {modulo}
                      </Badge>
                    ))}
                  </div>
                )}
              </Campo>

              <div className="grid gap-4 sm:grid-cols-2">
                <Campo titulo="Impacto funcional">
                  {commit.analysis.functionalImpact ?? '-'}
                </Campo>

                <Campo titulo="Impacto técnico">
                  {commit.analysis.technicalImpact ?? '-'}
                </Campo>
              </div>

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
                  <TableHead>Arquivo</TableHead>
                  <TableHead className="w-[120px]">Status</TableHead>
                  <TableHead className="w-[140px] text-right">Alterações</TableHead>
                </TableRow>
              </TableHeader>

              <TableBody>
                {commit.files.map((file) => (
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
