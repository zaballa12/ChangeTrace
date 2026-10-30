import { useState } from 'react'
import { useNavigate } from 'react-router'
import { deleteRepository } from '@/api/repositories'
import type { Repository } from '@/api/types'
import { RepositoryIcon } from '@/components/RepositoryIcon'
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
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

/** Lista de repositorios. Cadastro e edicao abrem em tela propria (RepositoryFormPage). */
export function RepositoriesPage() {
  const navigate = useNavigate()
  const confirmar = useConfirm()

  // a lista vem do contexto: criar ou editar atualiza o cabecalho junto
  const {
    repositories: repositorios,
    loading: carregando,
    error: erroLista,
    reload: carregar,
  } = useCurrentRepository()
  const [erroAcao, setErro] = useState<string | null>(null)
  const erro = erroAcao ?? erroLista

  function editar(repositorio: Repository) {
    navigate(`/configuracoes/repositorios/${repositorio.id}`)
  }

  async function excluir(repositorio: Repository) {
    const confirmado = await confirmar({
      title: `Excluir ${repositorio.fullName}?`,
      description: 'Os commits, as análises e o contexto da IA deste repositório são apagados junto.',
      confirmLabel: 'Excluir',
      destructive: true,
    })

    if (!confirmado) {
      return
    }

    try {
      await deleteRepository(repositorio.id)
      await carregar()
    } catch (e) {
      setErro((e as Error).message)
    }
  }

  if (carregando) return <Skeleton className="h-64 w-full rounded-xl" />

  return (
    <div className="space-y-5">
      <div className="flex items-start justify-between">
        <h2 className="text-xl font-semibold tracking-tight">Repositórios</h2>

        <Button onClick={() => navigate('/configuracoes/repositorios/novo')}>Novo repositório</Button>
      </div>

      {erro && (
        <Card className="border-destructive/40">
          <CardContent className="text-sm text-destructive">{erro}</CardContent>
        </Card>
      )}

      <Card className="overflow-hidden py-0">
        <Table>
          <TableHeader>
            <TableRow className="hover:bg-transparent">
              <TableHead className="w-px" />
              <TableHead>Repositório</TableHead>
              <TableHead>Branch</TableHead>
              <TableHead>Situação</TableHead>
              <TableHead>Token</TableHead>
              <TableHead>Secret</TableHead>
              <TableHead>Provider</TableHead>
            </TableRow>
          </TableHeader>

          <TableBody>
            {repositorios.length === 0 && (
              <TableRow>
                <TableCell colSpan={7} className="h-24 text-center text-muted-foreground">
                  Nenhum repositório cadastrado.
                </TableCell>
              </TableRow>
            )}

            {repositorios.map((repositorio) => (
              <TableRow
                key={repositorio.id}
                className="cursor-pointer"
                onClick={() => editar(repositorio)}
              >
                <TableCell>
                  <RowActions
                    onEdit={() => editar(repositorio)}
                    onDelete={() => void excluir(repositorio)}
                  />
                </TableCell>

                <TableCell>
                  <div className="flex items-center gap-2.5">
                    <RepositoryIcon repository={repositorio} />
                    <span className="font-medium">{repositorio.fullName}</span>
                  </div>
                </TableCell>

                <TableCell className="font-mono text-xs text-muted-foreground">
                  {repositorio.settings?.branch ?? '-'}
                </TableCell>

                <TableCell>
                  {repositorio.settings?.isActive ? (
                    <Badge className="border-transparent bg-emerald-500/15 text-emerald-300">
                      Ativo
                    </Badge>
                  ) : (
                    <Badge variant="outline">Inativo</Badge>
                  )}
                </TableCell>

                {/* a API nunca devolve o segredo, so se esta preenchido */}
                <TableCell className="text-muted-foreground">
                  {repositorio.settings?.hasGitHubToken ? 'Configurado' : '-'}
                </TableCell>

                <TableCell className="text-muted-foreground">
                  {repositorio.settings?.hasGitHubWebhookSecret ? 'Configurado' : '-'}
                </TableCell>

                <TableCell className="text-muted-foreground">
                  {repositorio.settings?.aiProvider ?? '-'}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>
    </div>
  )
}
