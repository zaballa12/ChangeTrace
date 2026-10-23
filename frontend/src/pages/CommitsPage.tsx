import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { listCommits } from '@/api/commits'
import type { CommitListItem, Criticality, PagedResult } from '@/api/types'
import { RowActions } from '@/components/RowActions'
import { Badge } from '@/components/ui/badge'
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
import { cn } from '@/lib/utils'

/** Cor do badge por nivel de criticidade. */
const corCriticidade: Record<Criticality, string> = {
  Low: 'border-transparent bg-slate-500/15 text-slate-300',
  Medium: 'border-transparent bg-amber-500/15 text-amber-300',
  High: 'border-transparent bg-orange-500/15 text-orange-300',
  Critical: 'border-transparent bg-red-500/15 text-red-300',
}

export function CommitsPage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositorio selecionado.</p>
  }

  // key: trocar de repositorio remonta a lista, e a paginacao volta pra 1 sozinha
  return <CommitsList key={current.id} repositoryId={current.id} />
}

function CommitsList({ repositoryId }: { repositoryId: number }) {
  const navigate = useNavigate()

  const [resultado, setResultado] = useState<PagedResult<CommitListItem> | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [pagina, setPagina] = useState(1)

  useEffect(() => {
    const controller = new AbortController()

    setCarregando(true)
    setErro(null)

    listCommits({ repositoryId, page: pagina, pageSize: 20 }, controller.signal)
      .then(setResultado)
      .catch((e: Error) => {
        if (e.name !== 'AbortError') setErro(e.message)
      })
      .finally(() => setCarregando(false))

    return () => controller.abort()
  }, [repositoryId, pagina])

  return (
    <div className="space-y-5">
      <div>
        <h2 className="text-xl font-semibold tracking-tight">Commits</h2>
        <p className="text-sm text-muted-foreground">
          Historico de mudancas analisadas pelo ChangeTrace.
        </p>
      </div>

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
                  <TableHead>Mensagem</TableHead>
                  <TableHead>Autor</TableHead>
                  <TableHead>Data</TableHead>
                  <TableHead className="text-right">Alteracoes</TableHead>
                  <TableHead>Tipo</TableHead>
                  <TableHead>Criticidade</TableHead>
                  <TableHead>Status</TableHead>
                </TableRow>
              </TableHeader>

              <TableBody>
                {resultado.items.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={9} className="h-24 text-center text-muted-foreground">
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
                      <RowActions onView={() => navigate(`/commits/${commit.id}`)} />
                    </TableCell>

                    <TableCell className="font-mono text-xs text-muted-foreground">
                      {commit.commitSha.slice(0, 7)}
                    </TableCell>

                    <TableCell className="max-w-md truncate font-medium">
                      {commit.message.split('\n')[0]}
                      {commit.isBreakingChange && (
                        <Badge className="ml-2 border-transparent bg-red-500/15 text-red-300">
                          breaking
                        </Badge>
                      )}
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
                        <Badge variant="outline">{commit.changeType}</Badge>
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
                    </TableCell>

                    <TableCell>
                      {commit.criticality ? (
                        <Badge className={cn(corCriticidade[commit.criticality])}>
                          {commit.criticality}
                        </Badge>
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
                    </TableCell>

                    <TableCell className="text-muted-foreground">{commit.status}</TableCell>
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
              Pagina {resultado.page} de {Math.max(resultado.totalPages, 1)} ·{' '}
              {resultado.totalItems} commits
            </span>

            <Button
              variant="outline"
              size="sm"
              onClick={() => setPagina((p) => p + 1)}
              disabled={pagina >= resultado.totalPages}
            >
              Proxima
            </Button>
          </div>
        </>
      )}
    </div>
  )
}
