import { useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { CircleCheck, History, Save, Trash2, Upload } from 'lucide-react'
import { toast } from 'sonner'
import {
  createRepository,
  deleteRepositoryIcon,
  getHistoryImportOptions,
  getRepositorySecrets,
  importRepositoryHistory,
  updateRepositorySettings,
  uploadRepositoryIcon,
} from '@/api/repositories'
import { aiProviders, exigeToken } from '@/api/types'
import type {
  AiProvider,
  HistoryImportOptions,
  ImportHistoryRequest,
  Repository,
} from '@/api/types'
import { BackButton } from '@/components/BackButton'
import { FieldHint } from '@/components/FieldHint'
import { RepositoryIcon } from '@/components/RepositoryIcon'
import { SecretInput } from '@/components/SecretInput'
import { Button } from '@/components/ui/button'
import {
  Card,
  CardAction,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '@/components/ui/card'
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
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

const LISTA = '/configuracoes/repositorios'

const hints = {
  repository:
    'Cole a URL do repositório no GitHub ou escreva no formato dono/nome, como zaballa12/ChangeTrace. O ChangeTrace confere no GitHub se ele existe e se o token tem acesso.',
  branch:
    'Só os pushes nessa branch entram na análise. Pushes em outras branches chegam e são ignorados. Em branco, usa a branch padrão do repositório.',
  active: 'Repositório inativo tem os pushes ignorados: nada entra na fila de análise.',
  gitHubToken:
    'Personal Access Token (fine-grained) usado para ler os commits, clonar o repositório e criar, editar ou excluir releases no GitHub. Obrigatório com provider de CLI. Crie em GitHub > Settings > Developer settings > Fine-grained tokens, só para este repositório, com a permissão Contents: Read and write.',
  gitHubWebhookSecret:
    'Senha combinada entre o GitHub e o ChangeTrace: o GitHub assina cada envio com ela e o ChangeTrace recusa o que não bater. No repositório do GitHub, em Settings > Webhooks, crie o webhook com a URL /api/github/webhook do ChangeTrace, Content type application/json, este mesmo secret e os eventos Pushes e Releases.',
  aiProvider:
    'Qual IA analisa os commits. Os de CLI rodam nesta máquina e exploram o código do repositório, que o ChangeTrace clona sozinho com o token; os de API recebem só o diff, pela internet.',
  icon: 'Imagem que identifica o repositório no cabeçalho e nas listagens.',
}

/** /configuracoes/repositorios/novo */
export function NewRepositoryPage() {
  const navigate = useNavigate()
  const { reload } = useCurrentRepository()

  return (
    <FormNovoRepositorio
      onCancelar={() => navigate(LISTA)}
      onSalvo={async (repositorio) => {
        // recarrega antes de navegar: a tela de edicao acha o repositorio na lista do contexto
        await reload()
        toast.success('Repositório criado.')
        navigate(`${LISTA}/${repositorio.id}`)
      }}
    />
  )
}

/** /configuracoes/repositorios/:id */
export function EditRepositoryPage() {
  const { id } = useParams()
  const { repositories, loading, reload } = useCurrentRepository()

  if (loading) {
    return <Skeleton className="h-96 w-full rounded-xl" />
  }

  // derivado da lista do contexto: depois de um reload ja vem com o icone atualizado
  const repositorio = repositories.find((x) => x.id === Number(id))

  if (!repositorio) {
    return (
      <div className="flex items-center gap-3">
        <BackButton to={LISTA} label="Repositórios" />
        <p className="text-sm text-muted-foreground">Repositório não encontrado.</p>
      </div>
    )
  }

  return (
    <FormEdicao
      // key troca quando o repositorio muda: o formulario recomeca do zero
      key={repositorio.id}
      repositorio={repositorio}
      // salvar mantem a tela aberta: so recarrega a lista e avisa
      onSalvo={() => {
        void reload()
        toast.success('Configurações salvas.')
      }}
      onIconeAlterado={() => void reload()}
    />
  )
}

type CabecalhoProps = {
  titulo: React.ReactNode
  salvando: boolean
  /** botao de descartar ao lado do Salvar; na edicao nao tem, o voltar ja cumpre o papel */
  onCancelar?: () => void
}

/** Topo das duas telas: voltar, titulo e os botoes. O Salvar envia o formulario da tela. */
function Cabecalho({ titulo, salvando, onCancelar }: CabecalhoProps) {
  return (
    <div className="flex items-center justify-between gap-4">
      <div className="flex min-w-0 items-center gap-3">
        <BackButton to={LISTA} label="Repositórios" />
        {titulo}
      </div>

      <div className="flex gap-2">
        {onCancelar && (
          <Button type="button" variant="outline" onClick={onCancelar}>
            Cancelar
          </Button>
        )}
        <Button type="submit" disabled={salvando}>
          <Save />
          {salvando ? 'Salvando...' : 'Salvar'}
        </Button>
      </div>
    </div>
  )
}

type SecaoProps = {
  titulo: string
  descricao: string
  children: React.ReactNode
}

/** Bloco da tela: titulo, uma frase sobre o assunto e os campos em duas colunas. */
function Secao({ titulo, descricao, children }: SecaoProps) {
  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">{titulo}</CardTitle>
        <CardDescription>{descricao}</CardDescription>
      </CardHeader>
      <CardContent>
        <div className="grid gap-5 sm:grid-cols-2">{children}</div>
      </CardContent>
    </Card>
  )
}

type FormNovoProps = {
  onCancelar: () => void
  onSalvo: (repositorio: Repository) => void | Promise<void>
}

function FormNovoRepositorio({ onCancelar, onSalvo }: FormNovoProps) {
  const [repository, setRepository] = useState('')
  const [branch, setBranch] = useState('')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [aiProvider, setAiProvider] = useState<AiProvider>('ClaudeCli')
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    // sem isso o navegador recarrega a pagina ao enviar o formulario
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      const criado = await createRepository({
        repository,
        branch: branch || undefined,
        gitHubToken: gitHubToken || undefined,
        gitHubWebhookSecret: gitHubWebhookSecret || undefined,
        aiProvider,
      })
      await onSalvo(criado)
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  return (
    <form className="space-y-5" onSubmit={(e) => void salvar(e)}>
      <Cabecalho
        titulo={<h2 className="text-xl font-semibold tracking-tight">Novo repositório</h2>}
        salvando={salvando}
        onCancelar={onCancelar}
      />

      {erro && <p className="text-sm text-destructive">{erro}</p>}

      <Secao
        titulo="Repositório"
        descricao="Qual repositório do GitHub acompanhar, qual branch monitorar e qual IA analisa os commits."
      >
        <div className="space-y-1.5 sm:col-span-2">
          <Label htmlFor="repository">
            Repositório <FieldHint>{hints.repository}</FieldHint>
          </Label>
          <Input
            id="repository"
            required
            placeholder="dono/nome ou https://github.com/dono/nome"
            value={repository}
            onChange={(e) => setRepository(e.target.value)}
          />
        </div>

        <div className="space-y-1.5">
          <Label htmlFor="branch">
            Branch monitorada <FieldHint>{hints.branch}</FieldHint>
          </Label>
          <Input
            id="branch"
            placeholder="Padrão do repositório"
            value={branch}
            onChange={(e) => setBranch(e.target.value)}
          />
        </div>

        <SeletorProvider id="provider" value={aiProvider} onChange={setAiProvider} />
      </Secao>

      <Secao
        titulo="Acesso ao GitHub"
        descricao="Credenciais pra ler o código e conferir que os webhooks vêm mesmo do GitHub."
      >
        <div className="space-y-1.5">
          <Label htmlFor="token">
            Token do GitHub <FieldHint>{hints.gitHubToken}</FieldHint>
          </Label>
          <SecretInput
            id="token"
            value={gitHubToken}
            onChange={setGitHubToken}
            required={exigeToken(aiProvider)}
          />
        </div>

        <div className="space-y-1.5">
          <Label htmlFor="secret">
            Secret do webhook <FieldHint>{hints.gitHubWebhookSecret}</FieldHint>
          </Label>
          <SecretInput id="secret" value={gitHubWebhookSecret} onChange={setGitHubWebhookSecret} />
        </div>
      </Secao>
    </form>
  )
}

type FormEdicaoProps = {
  repositorio: Repository
  onSalvo: () => void
  onIconeAlterado: () => void
}

function FormEdicao({ repositorio, onSalvo, onIconeAlterado }: FormEdicaoProps) {
  const settings = repositorio.settings

  const [branch, setBranch] = useState(settings?.branch ?? 'main')
  const [isActive, setIsActive] = useState(settings?.isActive ?? true)
  const [aiProvider, setAiProvider] = useState<AiProvider>(settings?.aiProvider ?? 'ClaudeCli')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [carregandoSegredos, setCarregandoSegredos] = useState(true)
  // so envia os segredos se eles foram carregados: senao, campo vazio apagaria o que esta salvo
  const [segredosCarregados, setSegredosCarregados] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  // os segredos nao vem na listagem: busca so quando a tela abre
  useEffect(() => {
    // so ignora a resposta se a tela fechou; cancelar gerava excecao no backend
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
    <form className="space-y-5" onSubmit={(e) => void salvar(e)}>
      <Cabecalho
        titulo={
          <div className="flex items-center gap-3">
            <RepositoryIcon repository={repositorio} size="size-9" />
            <h2 className="text-xl font-semibold tracking-tight">{repositorio.fullName}</h2>
          </div>
        }
        salvando={salvando}
      />

      {erro && <p className="text-sm text-destructive">{erro}</p>}

      <Secao
        titulo="Repositório"
        descricao="Como o repositório aparece, qual branch é monitorada e qual IA analisa os commits."
      >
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
      </Secao>

      <Secao
        titulo="Acesso ao GitHub"
        descricao="Credenciais pra ler o código e conferir que os webhooks vêm mesmo do GitHub."
      >
        <div className="space-y-1.5">
          <Label htmlFor="tokenEdit">
            Token do GitHub <FieldHint>{hints.gitHubToken}</FieldHint>
          </Label>
          <SecretInput
            id="tokenEdit"
            value={gitHubToken}
            onChange={setGitHubToken}
            disabled={carregandoSegredos}
            required={exigeToken(aiProvider)}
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
      </Secao>

      <ImportarHistorico repositorio={repositorio} onImportado={onIconeAlterado} />
    </form>
  )
}

type ImportarHistoricoProps = {
  repositorio: Repository
  onImportado: () => void
}

/**
 * Importacao inicial, uma vez por repositorio. Com releases publicadas no GitHub, traz as
 * ultimas N versoes (cada uma completa) e o que ainda esta em desenvolvimento; sem releases,
 * os commits dos ultimos meses. Depois de importado, o bloco so mostra o resultado.
 */
function ImportarHistorico({ repositorio, onImportado }: ImportarHistoricoProps) {
  const confirmar = useConfirm()
  const jaImportado = repositorio.historyImportedAt !== null

  const [opcoes, setOpcoes] = useState<HistoryImportOptions | null>(null)
  const [carregandoOpcoes, setCarregandoOpcoes] = useState(!jaImportado)
  const [versoes, setVersoes] = useState('3')
  const [meses, setMeses] = useState('3')
  const [importando, setImportando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  // pergunta ao GitHub se o repositorio tem releases: decide entre versoes e meses
  useEffect(() => {
    if (jaImportado) {
      return
    }

    let ignorar = false

    getHistoryImportOptions(repositorio.id)
      .then((resposta) => {
        if (!ignorar) setOpcoes(resposta)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })
      .finally(() => {
        if (!ignorar) setCarregandoOpcoes(false)
      })

    return () => {
      ignorar = true
    }
  }, [repositorio.id, jaImportado])

  const porVersoes = opcoes !== null && opcoes.publishedReleases > 0

  async function importar() {
    let titulo = `Importar os commits dos últimos ${meses} meses?`
    let descricao =
      'Os commits entram na fila de análise como "em desenvolvimento". A importação só pode ser feita uma vez por repositório.'

    if (porVersoes) {
      titulo = `Importar as últimas ${versoes} versões?`
      descricao =
        'Cada versão vem com todos os commits dela, e o que veio depois da última entra como "em desenvolvimento". Tudo entra na fila de análise. A importação só pode ser feita uma vez por repositório.'
    }

    const confirmado = await confirmar({ title: titulo, description: descricao, confirmLabel: 'Importar' })

    if (!confirmado) {
      return
    }

    setImportando(true)
    setErro(null)

    try {
      let pedido: ImportHistoryRequest = { months: Number(meses) }

      if (porVersoes) {
        pedido = { releases: Number(versoes) }
      }

      const atualizado = await importRepositoryHistory(repositorio.id, pedido)
      toast.success(`${atualizado.historyImportedCommits ?? 0} commit(s) na fila de análise.`)
      onImportado()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setImportando(false)
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">Importação inicial</CardTitle>
        <CardDescription>
          Traz o passado do repositório pra fila de análise. Pode ser feita uma vez por
          repositório.
        </CardDescription>
        {jaImportado && (
          <CardAction>
            <CircleCheck className="size-6 text-emerald-500" aria-label="Importação feita" />
          </CardAction>
        )}
      </CardHeader>

      <CardContent>
        {jaImportado ? (
          <ResultadoImportacao repositorio={repositorio} />
        ) : carregandoOpcoes ? (
          <p className="text-sm text-muted-foreground">Verificando as releases no GitHub...</p>
        ) : (
          <div className="space-y-3">
            <p className="text-sm text-muted-foreground">
              {porVersoes
                ? `O repositório tem ${opcoes?.publishedReleases} release(s) publicada(s) no GitHub: cada versão importada vem com todos os commits dela.`
                : 'O repositório não tem releases publicadas no GitHub: os commits do período entram como "em desenvolvimento".'}
            </p>

            <div className="flex flex-wrap items-end gap-3">
              {porVersoes ? (
                <div className="w-52 space-y-1.5">
                  <Label htmlFor="versoesHistorico">Versões</Label>
                  <Select value={versoes} onValueChange={(v) => setVersoes(v as string)}>
                    <SelectTrigger id="versoesHistorico" className="w-full">
                      <SelectValue>{(v: string) => `Últimas ${v} versões`}</SelectValue>
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="3">Últimas 3 versões</SelectItem>
                      <SelectItem value="5">Últimas 5 versões</SelectItem>
                      <SelectItem value="10">Últimas 10 versões</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
              ) : (
                <div className="w-52 space-y-1.5">
                  <Label htmlFor="periodoHistorico">Período</Label>
                  <Select value={meses} onValueChange={(v) => setMeses(v as string)}>
                    <SelectTrigger id="periodoHistorico" className="w-full">
                      <SelectValue>{(v: string) => `Últimos ${v} meses`}</SelectValue>
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="3">Últimos 3 meses</SelectItem>
                      <SelectItem value="6">Últimos 6 meses</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
              )}

              <Button
                type="button"
                variant="outline"
                disabled={importando || (erro !== null && opcoes === null)}
                onClick={() => void importar()}
              >
                <History />
                {importando ? 'Importando...' : 'Importar'}
              </Button>
            </div>
          </div>
        )}

        {erro && <p className="mt-3 text-sm text-destructive">{erro}</p>}
      </CardContent>
    </Card>
  )
}

/** O que foi importado: por versoes ou por meses. */
function ResultadoImportacao({ repositorio }: { repositorio: Repository }) {
  let origem = `dos últimos ${repositorio.historyImportMonths} meses`

  if (repositorio.historyImportReleases !== null) {
    origem = `das últimas ${repositorio.historyImportReleases} versões`
  }

  return (
    <p className="text-sm">
      Importado em {new Date(repositorio.historyImportedAt!).toLocaleString('pt-BR')}:{' '}
      <span className="font-medium">{repositorio.historyImportedCommits} commit(s)</span> {origem}.
    </p>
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
        Provider IA <FieldHint>{hints.aiProvider}</FieldHint>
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
              {!provider.implementado && <span className="text-muted-foreground"> (em breve)</span>}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  )
}
