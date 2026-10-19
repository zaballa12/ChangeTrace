import { useEffect, useState } from 'react'
import {
  createRepository,
  deleteRepository,
  listRepositories,
  updateRepositorySettings,
} from '@/api/repositories'
import type { Repository } from '@/api/types'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'

export function RepositoriesPage() {
  const [repositorios, setRepositorios] = useState<Repository[]>([])
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  const [criando, setCriando] = useState(false)
  const [editando, setEditando] = useState<Repository | null>(null)

  async function carregar() {
    setCarregando(true)
    setErro(null)

    try {
      setRepositorios(await listRepositories())
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setCarregando(false)
    }
  }

  useEffect(() => {
    void carregar()
  }, [])

  async function excluir(repositorio: Repository) {
    if (!confirm(`Excluir ${repositorio.fullName}? Os commits e analises vao junto.`)) return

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
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Repositorios</h2>
          <p className="text-sm text-muted-foreground">
            Repositorios acompanhados e como cada um e processado.
          </p>
        </div>

        <Button onClick={() => setCriando(true)}>Novo repositorio</Button>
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
              <TableHead>Repositorio</TableHead>
              <TableHead>Branch</TableHead>
              <TableHead>Situacao</TableHead>
              <TableHead>Token</TableHead>
              <TableHead>Secret</TableHead>
              <TableHead>Clone local</TableHead>
              <TableHead>Provider</TableHead>
              <TableHead className="w-[180px]" />
            </TableRow>
          </TableHeader>

          <TableBody>
            {repositorios.length === 0 && (
              <TableRow>
                <TableCell colSpan={8} className="h-24 text-center text-muted-foreground">
                  Nenhum repositorio cadastrado.
                </TableCell>
              </TableRow>
            )}

            {repositorios.map((repositorio) => (
              <TableRow key={repositorio.id}>
                <TableCell className="font-medium">{repositorio.fullName}</TableCell>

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

                <TableCell className="font-mono text-xs text-muted-foreground">
                  {repositorio.settings?.localRepositoryPath ?? '-'}
                </TableCell>

                <TableCell className="text-muted-foreground">
                  {repositorio.settings?.aiProvider ?? '-'}
                </TableCell>

                <TableCell className="text-right">
                  <Button variant="outline" size="sm" onClick={() => setEditando(repositorio)}>
                    Configurar
                  </Button>
                  <Button
                    variant="ghost"
                    size="sm"
                    className="ml-2 text-destructive hover:text-destructive"
                    onClick={() => void excluir(repositorio)}
                  >
                    Excluir
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>

      {criando && (
        <FormNovoRepositorio
          onCancelar={() => setCriando(false)}
          onSalvo={() => {
            setCriando(false)
            void carregar()
          }}
        />
      )}

      {editando && (
        <FormConfiguracoes
          repositorio={editando}
          onCancelar={() => setEditando(null)}
          onSalvo={() => {
            setEditando(null)
            void carregar()
          }}
        />
      )}
    </div>
  )
}

type FormNovoProps = {
  onCancelar: () => void
  onSalvo: () => void
}

function FormNovoRepositorio({ onCancelar, onSalvo }: FormNovoProps) {
  const [gitHubRepositoryId, setGitHubRepositoryId] = useState('')
  const [owner, setOwner] = useState('')
  const [name, setName] = useState('')
  const [branch, setBranch] = useState('main')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [localRepositoryPath, setLocalRepositoryPath] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    // sem isso o navegador recarrega a pagina ao enviar o formulario
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await createRepository({
        gitHubRepositoryId: Number(gitHubRepositoryId),
        owner,
        name,
        branch,
        gitHubToken: gitHubToken || undefined,
        gitHubWebhookSecret: gitHubWebhookSecret || undefined,
        localRepositoryPath: localRepositoryPath || undefined,
      })
      onSalvo()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  return (
    <Card className="max-w-2xl">
      <CardHeader>
        <CardTitle className="text-sm">Novo repositorio</CardTitle>
      </CardHeader>

      <CardContent>
        <form className="space-y-4" onSubmit={(e) => void salvar(e)}>
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <Label htmlFor="githubId">GitHub repository id</Label>
              <Input
                id="githubId"
                required
                type="number"
                value={gitHubRepositoryId}
                onChange={(e) => setGitHubRepositoryId(e.target.value)}
              />
              <p className="text-xs text-muted-foreground">
                Em api.github.com/repos/owner/nome, campo "id".
              </p>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="branch">Branch monitorada</Label>
              <Input id="branch" value={branch} onChange={(e) => setBranch(e.target.value)} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="owner">Owner</Label>
              <Input
                id="owner"
                required
                value={owner}
                onChange={(e) => setOwner(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="name">Nome</Label>
              <Input
                id="name"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="token">Token do GitHub</Label>
              <Input
                id="token"
                type="password"
                value={gitHubToken}
                onChange={(e) => setGitHubToken(e.target.value)}
              />
              <p className="text-xs text-muted-foreground">Opcional em repositorio publico.</p>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="secret">Secret do webhook</Label>
              <Input
                id="secret"
                type="password"
                value={gitHubWebhookSecret}
                onChange={(e) => setGitHubWebhookSecret(e.target.value)}
              />
            </div>

            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="path">Caminho do clone local</Label>
              <Input
                id="path"
                value={localRepositoryPath}
                onChange={(e) => setLocalRepositoryPath(e.target.value)}
              />
              <p className="text-xs text-muted-foreground">
                Usado pelos providers de analise por CLI.
              </p>
            </div>
          </div>

          {erro && <p className="text-sm text-destructive">{erro}</p>}

          <div className="flex gap-2">
            <Button type="submit" disabled={salvando}>
              {salvando ? 'Salvando...' : 'Salvar'}
            </Button>
            <Button type="button" variant="outline" onClick={onCancelar}>
              Cancelar
            </Button>
          </div>
        </form>
      </CardContent>
    </Card>
  )
}

type FormConfiguracoesProps = {
  repositorio: Repository
  onCancelar: () => void
  onSalvo: () => void
}

function FormConfiguracoes({ repositorio, onCancelar, onSalvo }: FormConfiguracoesProps) {
  const settings = repositorio.settings

  const [branch, setBranch] = useState(settings?.branch ?? 'main')
  const [isActive, setIsActive] = useState(settings?.isActive ?? true)
  const [localRepositoryPath, setLocalRepositoryPath] = useState(
    settings?.localRepositoryPath ?? '',
  )
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await updateRepositorySettings(repositorio.id, {
        branch,
        isActive,
        localRepositoryPath,
        aiProvider: settings?.aiProvider ?? 'ClaudeCli',
        // campo em branco nao e enviado: a API mantem o segredo atual
        gitHubToken: gitHubToken || undefined,
        gitHubWebhookSecret: gitHubWebhookSecret || undefined,
      })
      onSalvo()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  return (
    <Card className="max-w-2xl">
      <CardHeader>
        <CardTitle className="text-sm">Configuracoes de {repositorio.fullName}</CardTitle>
      </CardHeader>

      <CardContent>
        <form className="space-y-4" onSubmit={(e) => void salvar(e)}>
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <Label htmlFor="branchEdit">Branch monitorada</Label>
              <Input
                id="branchEdit"
                required
                value={branch}
                onChange={(e) => setBranch(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="ativo">Situacao</Label>
              <label className="flex h-9 items-center gap-2 text-sm">
                <input
                  id="ativo"
                  type="checkbox"
                  className="size-4 accent-primary"
                  checked={isActive}
                  onChange={(e) => setIsActive(e.target.checked)}
                />
                Ativo
              </label>
            </div>

            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="pathEdit">Caminho do clone local</Label>
              <Input
                id="pathEdit"
                value={localRepositoryPath}
                onChange={(e) => setLocalRepositoryPath(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="tokenEdit">Token do GitHub</Label>
              <Input
                id="tokenEdit"
                type="password"
                placeholder={settings?.hasGitHubToken ? 'Configurado — preencha para trocar' : ''}
                value={gitHubToken}
                onChange={(e) => setGitHubToken(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="secretEdit">Secret do webhook</Label>
              <Input
                id="secretEdit"
                type="password"
                placeholder={
                  settings?.hasGitHubWebhookSecret ? 'Configurado — preencha para trocar' : ''
                }
                value={gitHubWebhookSecret}
                onChange={(e) => setGitHubWebhookSecret(e.target.value)}
              />
            </div>
          </div>

          {erro && <p className="text-sm text-destructive">{erro}</p>}

          <div className="flex gap-2">
            <Button type="submit" disabled={salvando}>
              {salvando ? 'Salvando...' : 'Salvar'}
            </Button>
            <Button type="button" variant="outline" onClick={onCancelar}>
              Cancelar
            </Button>
          </div>
        </form>
      </CardContent>
    </Card>
  )
}
