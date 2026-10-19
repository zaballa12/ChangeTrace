import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getCommit } from '@/api/commits'
import type { CommitDetail } from '@/api/types'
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
    <div className="space-y-1">
      <p className="text-xs text-muted-foreground">{titulo}</p>
      <div className="text-sm">{children}</div>
    </div>
  )
}

export function CommitDetailPage() {
  const { id } = useParams()

  const [commit, setCommit] = useState<CommitDetail | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    setCarregando(true)
    setErro(null)

    getCommit(Number(id), controller.signal)
      .then(setCommit)
      .catch((e: Error) => {
        if (e.name !== 'AbortError') setErro(e.message)
      })
      .finally(() => setCarregando(false))

    return () => controller.abort()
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

  if (!commit) return <p className="text-sm text-muted-foreground">Commit nao encontrado.</p>

  return (
    <div className="space-y-5">
      <div className="space-y-2">
        <Link
          to="/commits"
          className="text-sm text-muted-foreground transition-colors hover:text-foreground"
        >
          &larr; Commits
        </Link>

        <h2 className="text-xl font-semibold tracking-tight">
          {commit.message.split('\n')[0]}
        </h2>

        <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
          <span className="font-mono text-xs">{commit.commitSha.slice(0, 10)}</span>
          <span>·</span>
          <span>{commit.repositoryFullName}</span>
          <span>·</span>
          <span>{commit.authorName ?? 'autor desconhecido'}</span>
          <span>·</span>
          <span>{new Date(commit.commitTimestamp).toLocaleString('pt-BR')}</span>
          <Badge variant="outline">{commit.status}</Badge>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <Card>
          <CardContent>
            <Campo titulo="Linhas adicionadas">
              <span className="font-mono text-emerald-400">+{commit.additions}</span>
            </Campo>
          </CardContent>
        </Card>

        <Card>
          <CardContent>
            <Campo titulo="Linhas removidas">
              <span className="font-mono text-red-400">-{commit.deletions}</span>
            </Campo>
          </CardContent>
        </Card>

        <Card>
          <CardContent>
            <Campo titulo="Arquivos alterados">
              <span className="font-mono">{commit.changedFilesCount}</span>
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
        <CardHeader>
          <CardTitle className="text-sm">Analise</CardTitle>
        </CardHeader>

        <CardContent>
          {/* commit ainda nao processado nao tem analise */}
          {commit.analysis === null ? (
            <p className="text-sm text-muted-foreground">
              Este commit ainda nao foi analisado.
            </p>
          ) : (
            <div className="space-y-5">
              <p className="text-sm">{commit.analysis.summary}</p>

              <div className="grid gap-4 sm:grid-cols-4">
                <Campo titulo="Tipo">
                  <Badge variant="outline">{commit.analysis.changeType}</Badge>
                </Campo>

                <Campo titulo="Criticidade">
                  <Badge variant="outline">{commit.analysis.criticality}</Badge>
                </Campo>

                <Campo titulo="Breaking change">
                  {commit.analysis.isBreakingChange ? 'Sim' : 'Nao'}
                </Campo>

                <Campo titulo="Confianca">
                  {Math.round(commit.analysis.confidence * 100)}%
                </Campo>
              </div>

              <Campo titulo="Modulos afetados">
                {commit.analysis.modules.length === 0 ? (
                  <span className="text-muted-foreground">-</span>
                ) : (
                  <div className="flex flex-wrap gap-1.5">
                    {commit.analysis.modules.map((modulo) => (
                      <Badge key={modulo} variant="secondary">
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

                <Campo titulo="Impacto tecnico">
                  {commit.analysis.technicalImpact ?? '-'}
                </Campo>
              </div>

              <p className="text-xs text-muted-foreground">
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
          <CardTitle className="text-sm">Arquivos alterados ({commit.files.length})</CardTitle>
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
                  <TableHead className="w-[140px] text-right">Alteracoes</TableHead>
                </TableRow>
              </TableHeader>

              <TableBody>
                {commit.files.map((file) => (
                  <TableRow key={file.fileName}>
                    <TableCell className="font-mono text-xs">{file.fileName}</TableCell>
                    <TableCell className="text-muted-foreground">{file.status}</TableCell>
                    <TableCell className="text-right font-mono text-xs">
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
          <CardTitle className="text-sm">Anotacoes ({commit.annotations.length})</CardTitle>
        </CardHeader>

        <CardContent>
          {commit.annotations.length === 0 ? (
            <p className="text-sm text-muted-foreground">Nenhuma anotacao.</p>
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
