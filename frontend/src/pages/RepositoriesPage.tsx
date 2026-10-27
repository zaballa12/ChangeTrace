import { useEffect, useRef, useState } from 'react'
import {
  createRepository,
  deleteRepository,
  deleteRepositoryIcon,
  getRepositorySecrets,
  updateRepositorySettings,
  uploadRepositoryIcon,
} from '@/api/repositories'
import { aiProviders, usaCloneLocal } from '@/api/types'
import type { AiProvider, Repository } from '@/api/types'
import { Trash2, Upload } from 'lucide-react'
import { toast } from 'sonner'
import { RepositoryIcon } from '@/components/RepositoryIcon'
import { FieldHint } from '@/components/FieldHint'
import { RowActions } from '@/components/RowActions'
import { SecretInput } from '@/components/SecretInput'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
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
import { useCurrentRepository } from '@/context/current-repository'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'

const hints = {
  gitHubRepositoryId:
    'Número que o GitHub usa para identificar o repositório. É por ele que o ChangeTrace reconhece de onde veio cada webhook. Aparece em api.github.com/repos/dono/nome, no campo "id".',
  branch:
    'Só os pushes nessa branch entram na análise. Pushes em outras branches chegam e são ignorados.',
  active: 'Repositório inativo tem os pushes ignorados: nada entra na fila de análise.',
  gitHubToken:
    'Personal Access Token usado para ler os commits pela API do GitHub. Obrigatório em repositório privado; no público, sem token o limite é de 60 consultas por hora. Crie em GitHub > Settings > Developer settings > Personal access tokens, só com permissão de leitura.',
  gitHubWebhookSecret:
    'Senha combinada entre o GitHub e o ChangeTrace. O GitHub assina cada envio com ela e o ChangeTrace confere a assinatura, recusando o que não bater. Use o mesmo valor cadastrado no webhook, em Settings > Webhooks do repositório no GitHub.',
  aiProvider:
    'Qual IA analisa os commits. Os de CLI rodam nesta máquina e exploram o código clonado; os de API recebem só o diff, pela internet.',
  localRepositoryPath:
    'Pasta onde o repositório está clonado nesta máquina. O provider de CLI roda dentro dela para ler o código e entender o contexto da mudança.',
  icon: 'Imagem que identifica o repositório no cabeçalho e nas listagens.',
}

export function RepositoriesPage() {
  // a lista vem do contexto: criar ou editar aqui atualiza o cabecalho junto
  const {
    repositories: repositorios,
    loading: carregando,
    error: erroLista,
    reload: carregar,
  } = useCurrentRepository()
  const [erroAcao, setErro] = useState<string | null>(null)
  const erro = erroAcao ?? erroLista

  const [criando, setCriando] = useState(false)
  const [editandoId, setEditandoId] = useState<number | null>(null)

  // derivado da lista: depois de um reload ja vem com o icone atualizado
  const editando = repositorios.find((x) => x.id === editandoId) ?? null

  async function excluir(repositorio: Repository) {
    if (!confirm(`Excluir ${repositorio.fullName}? Os commits e análises vão junto.`)) return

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
          <h2 className="text-xl font-semibold tracking-tight">Repositórios</h2>
          <p className="text-sm text-muted-foreground">
            Repositórios acompanhados e como cada um é processado.
          </p>
        </div>

        <Button onClick={() => setCriando(true)}>Novo repositório</Button>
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
              <TableHead>Clone local</TableHead>
              <TableHead>Provider</TableHead>
            </TableRow>
          </TableHeader>

          <TableBody>
            {repositorios.length === 0 && (
              <TableRow>
                <TableCell colSpan={9} className="h-24 text-center text-muted-foreground">
                  Nenhum repositório cadastrado.
                </TableCell>
              </TableRow>
            )}

            {repositorios.map((repositorio) => (
              <TableRow key={repositorio.id}>
                <TableCell>
                  <RowActions
                    onEdit={() => setEditandoId(repositorio.id)}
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

                <TableCell className="font-mono text-xs text-muted-foreground">
                  {repositorio.settings?.localRepositoryPath ?? '-'}
                </TableCell>

                <TableCell className="text-muted-foreground">
                  {repositorio.settings?.aiProvider ?? '-'}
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
            toast.success('Repositório criado.')
          }}
        />
      )}

      {editando && (
        <FormConfiguracoes
          // key troca quando o repositorio muda: o formulario recomeca do zero
          key={editando.id}
          repositorio={editando}
          onCancelar={() => setEditandoId(null)}
          // salvar mantem o formulario aberto: so recarrega a lista e avisa
          onSalvo={() => {
            void carregar()
            toast.success('Configurações salvas.')
          }}
          // so recarrega: o formulario continua aberto e ja recebe o icone novo
          onIconeAlterado={() => void carregar()}
        />
      )}
    </div>
  )
}

type CampoIconeProps = {
  repositorio: Repository
  onAlterado: () => void
}

/** Upload e remocao do icone. So aparece depois que o repositorio existe. */
function CampoIcone({ repositorio, onAlterado }: CampoIconeProps) {
  // referencia ao input escondido, pra abrir a escolha de arquivo por um botao nosso
  const inputRef = useRef<HTMLInputElement>(null)
  const [enviando, setEnviando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  async function enviar(evento: React.ChangeEvent<HTMLInputElement>) {
    const file = evento.target.files?.[0]
    if (!file) return

    setEnviando(true)
    setErro(null)

    try {
      await uploadRepositoryIcon(repositorio.id, file)
      onAlterado()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setEnviando(false)
      // limpa o input: sem isso, escolher o mesmo arquivo de novo nao dispara nada
      evento.target.value = ''
    }
  }

  async function remover() {
    try {
      await deleteRepositoryIcon(repositorio.id)
      onAlterado()
    } catch (e) {
      setErro((e as Error).message)
    }
  }

  return (
    <div className="space-y-1.5 sm:col-span-2">
      <Label>
        Ícone <FieldHint>{hints.icon}</FieldHint>
      </Label>

      <div className="flex items-center gap-4">
        {/* clicar no proprio icone tambem abre a escolha de arquivo */}
        <button
          type="button"
          title="Trocar imagem"
          disabled={enviando}
          onClick={() => inputRef.current?.click()}
          className="group relative rounded-md"
        >
          <RepositoryIcon repository={repositorio} size="size-14" />
          <span className="absolute inset-0 flex items-center justify-center rounded-md bg-black/50 opacity-0 transition-opacity group-hover:opacity-100">
            <Upload className="size-4 text-white" />
          </span>
        </button>

        <div className="space-y-1.5">
          <div className="flex gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={enviando}
              onClick={() => inputRef.current?.click()}
            >
              <Upload />
              {enviando ? 'Enviando...' : repositorio.iconUrl ? 'Trocar imagem' : 'Enviar imagem'}
            </Button>

            {repositorio.iconUrl && (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="text-destructive hover:text-destructive"
                onClick={() => void remover()}
              >
                <Trash2 />
                Remover
              </Button>
            )}
          </div>

          <p className="text-xs text-muted-foreground">PNG, JPEG ou WebP, até 1 MB.</p>
        </div>

        {/* o input nativo fica escondido; os botoes acima abrem ele */}
        <input
          ref={inputRef}
          type="file"
          accept="image/png,image/jpeg,image/webp"
          className="hidden"
          onChange={(e) => void enviar(e)}
        />
      </div>
      {erro && <p className="text-sm text-destructive">{erro}</p>}
    </div>
  )
}

type SeletorProviderProps = {
  id: string
  value: AiProvider
  onChange: (value: AiProvider) => void
}

/** Lista os providers do enum; os sem implementacao ficam marcados. */
function SeletorProvider({ id, value, onChange }: SeletorProviderProps) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>
        Provider de análise <FieldHint>{hints.aiProvider}</FieldHint>
      </Label>

      <Select value={value} onValueChange={(v) => onChange(v as AiProvider)}>
        <SelectTrigger id={id} className="w-full">
          {/* sem isso o Base UI mostra o valor cru ("GeminiApi") em vez do rotulo */}
          <SelectValue>
            {(valor: AiProvider) => aiProviders.find((x) => x.value === valor)?.label ?? valor}
          </SelectValue>
        </SelectTrigger>

        <SelectContent>
          {aiProviders.map((provider) => (
            <SelectItem key={provider.value} value={provider.value}>
              {provider.label}
              {!provider.implementado && (
                <span className="text-muted-foreground"> (em breve)</span>
              )}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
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
  const [aiProvider, setAiProvider] = useState<AiProvider>('ClaudeCli')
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
        aiProvider,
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
        <CardTitle className="text-sm">Novo repositório</CardTitle>
      </CardHeader>

      <CardContent>
        <form className="space-y-4" onSubmit={(e) => void salvar(e)}>
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <Label htmlFor="githubId">
                GitHub repository id <FieldHint>{hints.gitHubRepositoryId}</FieldHint>
              </Label>
              <Input
                id="githubId"
                required
                type="number"
                value={gitHubRepositoryId}
                onChange={(e) => setGitHubRepositoryId(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="branch">
                Branch monitorada <FieldHint>{hints.branch}</FieldHint>
              </Label>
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
              <Label htmlFor="token">
                Token do GitHub <FieldHint>{hints.gitHubToken}</FieldHint>
              </Label>
              <SecretInput id="token" value={gitHubToken} onChange={setGitHubToken} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="secret">
                Secret do webhook <FieldHint>{hints.gitHubWebhookSecret}</FieldHint>
              </Label>
              <SecretInput
                id="secret"
                value={gitHubWebhookSecret}
                onChange={setGitHubWebhookSecret}
              />
            </div>

            <SeletorProvider id="provider" value={aiProvider} onChange={setAiProvider} />

            {/* so provider de CLI precisa do repositorio clonado na maquina */}
            {usaCloneLocal(aiProvider) && (
              <div className="space-y-1.5 sm:col-span-2">
                <Label htmlFor="path">
                  Caminho do clone local <FieldHint>{hints.localRepositoryPath}</FieldHint>
                </Label>
                <Input
                  id="path"
                  value={localRepositoryPath}
                  onChange={(e) => setLocalRepositoryPath(e.target.value)}
                />
              </div>
            )}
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
  onIconeAlterado: () => void
}

function FormConfiguracoes({
  repositorio,
  onCancelar,
  onSalvo,
  onIconeAlterado,
}: FormConfiguracoesProps) {
  const settings = repositorio.settings

  const [branch, setBranch] = useState(settings?.branch ?? 'main')
  const [isActive, setIsActive] = useState(settings?.isActive ?? true)
  const [localRepositoryPath, setLocalRepositoryPath] = useState(
    settings?.localRepositoryPath ?? '',
  )
  const [aiProvider, setAiProvider] = useState<AiProvider>(settings?.aiProvider ?? 'ClaudeCli')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [carregandoSegredos, setCarregandoSegredos] = useState(true)
  // so envia os segredos se eles foram carregados: senao, campo vazio apagaria o que esta salvo
  const [segredosCarregados, setSegredosCarregados] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  // os segredos nao vem na listagem: busca so quando o formulario abre
  useEffect(() => {
    // so ignora a resposta se o formulario fechou; cancelar gerava excecao no backend
    let ignorar = false

    getRepositorySecrets(repositorio.id)
      .then((secrets) => {
        if (ignorar) return
        setGitHubToken(secrets.gitHubToken ?? '')
        setGitHubWebhookSecret(secrets.gitHubWebhookSecret ?? '')
        setSegredosCarregados(true)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })
      .finally(() => {
        if (!ignorar) setCarregandoSegredos(false)
      })

    return () => {
      ignorar = true
    }
  }, [repositorio.id])

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await updateRepositorySettings(repositorio.id, {
        branch,
        isActive,
        localRepositoryPath,
        aiProvider,
        // o campo tem o valor real: o que estiver nele e o que fica (vazio limpa).
        // se a busca falhou, undefined faz a API manter o que ja esta gravado
        gitHubToken: segredosCarregados ? gitHubToken : undefined,
        gitHubWebhookSecret: segredosCarregados ? gitHubWebhookSecret : undefined,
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
        <CardTitle className="text-sm">Configurações de {repositorio.fullName}</CardTitle>
      </CardHeader>

      <CardContent>
        <form className="space-y-4" onSubmit={(e) => void salvar(e)}>
          <div className="grid gap-4 sm:grid-cols-2">
            <CampoIcone repositorio={repositorio} onAlterado={onIconeAlterado} />

            <div className="space-y-1.5">
              <Label htmlFor="branchEdit">
                Branch monitorada <FieldHint>{hints.branch}</FieldHint>
              </Label>
              <Input
                id="branchEdit"
                required
                value={branch}
                onChange={(e) => setBranch(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="ativo">
                Situação <FieldHint>{hints.active}</FieldHint>
              </Label>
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

            <SeletorProvider id="providerEdit" value={aiProvider} onChange={setAiProvider} />

            {usaCloneLocal(aiProvider) && (
              <div className="space-y-1.5">
                <Label htmlFor="pathEdit">
                  Caminho do clone local <FieldHint>{hints.localRepositoryPath}</FieldHint>
                </Label>
                <Input
                  id="pathEdit"
                  value={localRepositoryPath}
                  onChange={(e) => setLocalRepositoryPath(e.target.value)}
                />
              </div>
            )}

            <div className="space-y-1.5">
              <Label htmlFor="tokenEdit">
                Token do GitHub <FieldHint>{hints.gitHubToken}</FieldHint>
              </Label>
              <SecretInput
                id="tokenEdit"
                value={gitHubToken}
                onChange={setGitHubToken}
                disabled={carregandoSegredos}
                placeholder={carregandoSegredos ? 'Carregando...' : 'Não configurado'}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="secretEdit">
                Secret do webhook <FieldHint>{hints.gitHubWebhookSecret}</FieldHint>
              </Label>
              <SecretInput
                id="secretEdit"
                value={gitHubWebhookSecret}
                onChange={setGitHubWebhookSecret}
                disabled={carregandoSegredos}
                placeholder={carregandoSegredos ? 'Carregando...' : 'Não configurado'}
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
