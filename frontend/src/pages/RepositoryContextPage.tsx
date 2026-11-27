import { useEffect, useRef, useState } from 'react'
import {
  Clock,
  Loader2,
  Plus,
  RotateCcw,
  Save,
  ScanSearch,
  Trash2,
  TriangleAlert,
} from 'lucide-react'
import { toast } from 'sonner'
import {
  getRepositoryContext,
  remapRepository,
  reviewRepositoryContext,
  updateRepositoryContext,
} from '@/api/repository-context'
import type { RepositoryContext } from '@/api/types'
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
import { Skeleton } from '@/components/ui/skeleton'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { Textarea } from '@/components/ui/textarea'
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

type ModuloForm = {
  key: number
  name: string
  description: string
  paths: string
}

export function RepositoryContextPage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  // key: trocar de repositorio remonta a tela e carrega o contexto do novo
  return (
    <ContextoRepositorio key={current.id} repositoryId={current.id} fullName={current.fullName} />
  )
}

function ContextoRepositorio({ repositoryId, fullName }: { repositoryId: number; fullName: string }) {
  const confirmar = useConfirm()
  const [contexto, setContexto] = useState<RepositoryContext | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  const [summary, setSummary] = useState('')
  const [instrucoes, setInstrucoes] = useState('')
  const [modulos, setModulos] = useState<ModuloForm[]>([])

  // chave estavel pra cada linha: o indice mudaria ao remover uma do meio
  const proximaChave = useRef(0)

  function preencher(ctx: RepositoryContext) {
    setContexto(ctx)
    setSummary(ctx.summary ?? '')
    setInstrucoes(ctx.additionalInstructions ?? '')
    setModulos(
      ctx.modules.map((x) => ({
        key: proximaChave.current++,
        name: x.name,
        description: x.description ?? '',
        paths: x.paths.join(', '),
      })),
    )
  }

  useEffect(() => {
    let ignorar = false

    getRepositoryContext(repositoryId)
      .then((ctx) => {
        if (!ignorar) preencher(ctx)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })

    return () => {
      ignorar = true
    }
  }, [repositoryId])

  function alterarModulo(key: number, campo: keyof Omit<ModuloForm, 'key'>, valor: string) {
    setModulos((atuais) => atuais.map((x) => (x.key === key ? { ...x, [campo]: valor } : x)))
  }

  function adicionarModulo() {
    setModulos((atuais) => [
      ...atuais,
      { key: proximaChave.current++, name: '', description: '', paths: '' },
    ])
  }

  function removerModulo(key: number) {
    setModulos((atuais) => atuais.filter((x) => x.key !== key))
  }

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      preencher(
        await updateRepositoryContext(repositoryId, {
          summary: summary || null,
          additionalInstructions: instrucoes || null,
          modules: modulos.map((x) => ({
            name: x.name,
            description: x.description || null,
            paths: x.paths.split(/[,\n]/).map((p) => p.trim()).filter(Boolean),
          })),
        }),
      )
      toast.success('Contexto salvo.')
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  async function mapear() {
    const temConteudo = contexto?.summary || contexto?.modules.length

    // sem conteudo nao ha nada a perder: mapeia direto
    if (temConteudo) {
      const confirmado = await confirmar({
        title: 'Mapear o repositório de novo?',
        description:
          'O resumo e os módulos atuais são apagados e a IA gera de novo. As instruções adicionais são mantidas.',
        confirmLabel: 'Mapear de novo',
        destructive: true,
      })

      if (!confirmado) {
        return
      }
    }

    try {
      preencher(await remapRepository(repositoryId))
      toast.success('Mapeamento na fila. Leva alguns minutos.')
    } catch (e) {
      setErro((e as Error).message)
    }
  }

  async function revisar() {
    try {
      preencher(await reviewRepositoryContext(repositoryId))
      toast.success('Revisão na fila. Leva alguns minutos.')
    } catch (e) {
      setErro((e as Error).message)
    }
  }

  if (!contexto) {
    return erro ? (
      <p className="text-sm text-destructive">Erro ao carregar o contexto: {erro}</p>
    ) : (
      <Skeleton className="h-96 w-full rounded-xl" />
    )
  }

  // vazio no banco, nao no formulario: o rotulo do botao so muda depois de salvar
  const vazio = !contexto.summary && contexto.modules.length === 0
  // so na fila bloqueia: "rodando" pode ter travado (backend parado no meio) e o botao destrava
  const naFila = contexto.mappingStatus === 'Pending'
  const mapeando = naFila || contexto.mappingStatus === 'Running'
  const revisaoNaFila = contexto.reviewStatus === 'Pending'

  return (
    <form className="space-y-5" onSubmit={(e) => void salvar(e)}>
      <div className="flex items-start justify-between gap-4">
        <div className="space-y-1">
          <h2 className="text-xl font-semibold tracking-tight">Contexto da IA</h2>
          <p className="text-sm text-muted-foreground">
            O que a IA sabe sobre {fullName} antes de analisar cada commit.
          </p>
          {/* o mapeamento tambem conta: ele olha o codigo inteiro */}
          {contexto.reviewedAt && (
            <p className="text-xs text-muted-foreground">
              Revisado pela IA em {new Date(contexto.reviewedAt).toLocaleString('pt-BR')}
            </p>
          )}
        </div>

        <div className="flex gap-2">
          {/* revisar precisa de contexto pra ajustar; durante o mapeamento ele ainda nao existe */}
          <Button
            type="button"
            variant="outline"
            disabled={vazio || mapeando || revisaoNaFila}
            onClick={() => void revisar()}
          >
            <ScanSearch />
            Revisar
          </Button>
          {/* ja na fila: clicar de novo nao muda nada */}
          <Button
            type="button"
            variant="outline"
            disabled={naFila}
            onClick={() => void mapear()}
          >
            <RotateCcw />
            {vazio ? 'Mapear agora' : 'Mapear de novo'}
          </Button>
          <Button type="submit" disabled={salvando}>
            <Save />
            {salvando ? 'Salvando...' : 'Salvar'}
          </Button>
        </div>
      </div>

      <SituacaoMapeamento contexto={contexto} />
      <SituacaoRevisao contexto={contexto} />

      {erro && <p className="text-sm text-destructive">{erro}</p>}

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Resumo do sistema</CardTitle>
          <CardDescription>
            O que o sistema faz, para quem, a stack e como o código está organizado.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <Textarea
            className="min-h-48"
            value={summary}
            onChange={(e) => setSummary(e.target.value)}
          />
        </CardContent>
      </Card>

      <Card className="gap-0">
        <CardHeader className="pb-4">
          <CardTitle className="text-base">Módulos ({modulos.length})</CardTitle>
          <CardDescription>
            Lista oficial. A IA classifica cada commit só com estes nomes; o que não se encaixar
            em nenhum entra como "Outros".
          </CardDescription>
          <CardAction>
            <Button type="button" variant="outline" size="sm" onClick={adicionarModulo}>
              <Plus />
              Adicionar módulo
            </Button>
          </CardAction>
        </CardHeader>

        <CardContent className="px-0">
          <Table>
            <TableHeader>
              <TableRow className="hover:bg-transparent">
                <TableHead className="w-52">Nome</TableHead>
                <TableHead>Descrição</TableHead>
                <TableHead className="w-72">Pastas</TableHead>
                <TableHead className="w-px" />
              </TableRow>
            </TableHeader>

            <TableBody>
              {modulos.length === 0 && (
                <TableRow className="hover:bg-transparent">
                  <TableCell colSpan={4} className="h-20 text-center text-muted-foreground">
                    Nenhum módulo.
                  </TableCell>
                </TableRow>
              )}

              {modulos.map((modulo) => (
                <TableRow key={modulo.key} className="hover:bg-transparent">
                  <TableCell>
                    <Input
                      required
                      aria-label="Nome do módulo"
                      value={modulo.name}
                      onChange={(e) => alterarModulo(modulo.key, 'name', e.target.value)}
                    />
                  </TableCell>
                  <TableCell>
                    <Input
                      aria-label="Descrição do módulo"
                      value={modulo.description}
                      onChange={(e) => alterarModulo(modulo.key, 'description', e.target.value)}
                    />
                  </TableCell>
                  <TableCell>
                    <Input
                      aria-label="Pastas do módulo"
                      placeholder="src/auth, src/login"
                      className="font-mono text-xs"
                      value={modulo.paths}
                      onChange={(e) => alterarModulo(modulo.key, 'paths', e.target.value)}
                    />
                  </TableCell>
                  <TableCell>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Remover ${modulo.name || 'módulo'}`}
                      className="text-muted-foreground hover:text-destructive"
                      onClick={() => removerModulo(modulo.key)}
                    >
                      <Trash2 />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Instruções adicionais</CardTitle>
          <CardDescription>
            Regras específicas deste projeto que a IA deve seguir em toda análise.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <Textarea
            className="min-h-32"
            placeholder={
              'Ex.: Mudança no módulo Faturamento é sempre no mínimo Alta.\n' +
              'Ex.: Arquivos em /legacy estão sendo descontinuados; trate como Chore.'
            }
            value={instrucoes}
            onChange={(e) => setInstrucoes(e.target.value)}
          />
        </CardContent>
      </Card>
    </form>
  )
}

function SituacaoRevisao({ contexto }: { contexto: RepositoryContext }) {
  if (contexto.reviewStatus === null || contexto.reviewStatus === 'Done') {
    return null
  }

  if (contexto.reviewStatus === 'Failed') {
    return (
      <Card className="border-destructive/40">
        <CardContent className="flex items-start gap-3">
          <TriangleAlert className="mt-0.5 size-5 shrink-0 text-destructive" />
          <div className="min-w-0 space-y-1">
            <p className="font-medium">A revisão falhou</p>
            <p className="text-sm break-words text-muted-foreground">{contexto.reviewError}</p>
            <p className="text-sm text-muted-foreground">
              O contexto continua como estava. Clique em Revisar para tentar de novo.
            </p>
          </div>
        </CardContent>
      </Card>
    )
  }

  const rodando = contexto.reviewStatus === 'Running'

  return (
    <Card className="border-primary/40">
      <CardContent className="flex items-start gap-3">
        {rodando ? (
          <Loader2 className="mt-0.5 size-5 shrink-0 animate-spin text-primary" />
        ) : (
          <Clock className="mt-0.5 size-5 shrink-0 text-primary" />
        )}
        <div className="space-y-1">
          <p className="font-medium">{rodando ? 'Revisando o contexto' : 'Revisão na fila'}</p>
          <p className="text-sm text-muted-foreground">
            A IA compara o contexto com o código atual e ajusta sozinha o que ficou desatualizado;
            leva alguns minutos. Recarregue a página para ver o resultado antes de editar e
            salvar, senão o que você salvar substitui os ajustes.
          </p>
        </div>
      </CardContent>
    </Card>
  )
}

function SituacaoMapeamento({ contexto }: { contexto: RepositoryContext }) {
  if (contexto.mappingStatus === 'Done') {
    return null
  }

  if (contexto.mappingStatus === 'Failed') {
    return (
      <Card className="border-destructive/40">
        <CardContent className="flex items-start gap-3">
          <TriangleAlert className="mt-0.5 size-5 shrink-0 text-destructive" />
          <div className="min-w-0 space-y-1">
            <p className="font-medium">O mapeamento falhou</p>
            <p className="text-sm break-words text-muted-foreground">{contexto.mappingError}</p>
            <p className="text-sm text-muted-foreground">
              Clique em Mapear para tentar de novo, ou preencha o contexto e salve.
            </p>
          </div>
        </CardContent>
      </Card>
    )
  }

  const rodando = contexto.mappingStatus === 'Running'

  return (
    <Card className="border-primary/40">
      <CardContent className="flex items-start gap-3">
        {rodando ? (
          <Loader2 className="mt-0.5 size-5 shrink-0 animate-spin text-primary" />
        ) : (
          <Clock className="mt-0.5 size-5 shrink-0 text-primary" />
        )}
        <div className="space-y-1">
          <p className="font-medium">{rodando ? 'Mapeando o repositório' : 'Mapeamento na fila'}</p>
          <p className="text-sm text-muted-foreground">
            A IA explora o código e preenche o resumo e os módulos; leva alguns minutos. Até lá,
            os commits deste repositório aguardam. Recarregue a página para ver o resultado.
          </p>
        </div>
      </CardContent>
    </Card>
  )
}
