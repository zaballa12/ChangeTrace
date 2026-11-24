import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { Plus } from 'lucide-react'
import { toast } from 'sonner'
import {
  createDecision,
  deleteDecision,
  listDecisions,
  updateDecision,
  type Decision,
  type SaveDecisionRequest,
} from '@/api/decisions'
import { ReleaseTagBadge } from '@/components/ReleaseBadges'
import { RowActions } from '@/components/RowActions'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Textarea } from '@/components/ui/textarea'
import { useAlert } from '@/context/alert'
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

export function TimelinePage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  // key: trocar de repositorio remonta a tela e busca de novo
  return <LinhaDoTempo key={current.id} repositoryId={current.id} />
}

// o que esta aberto no formulario: uma decisao existente ou "nova"
type Edicao = Decision | 'nova' | null

function LinhaDoTempo({ repositoryId }: { repositoryId: number }) {
  const alertar = useAlert()
  const confirmar = useConfirm()

  const [decisoes, setDecisoes] = useState<Decision[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [edicao, setEdicao] = useState<Edicao>(null)

  useEffect(() => {
    let ignorar = false

    listDecisions(repositoryId)
      .then((resposta) => {
        if (!ignorar) setDecisoes(resposta)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })

    return () => {
      ignorar = true
    }
  }, [repositoryId])

  async function salvar(dados: SaveDecisionRequest) {
    if (edicao === 'nova') {
      await createDecision(repositoryId, dados)
    } else if (edicao !== null) {
      await updateDecision(edicao.id, dados)
    }

    // busca de novo: a data pode ter mudado a posicao na linha do tempo
    setDecisoes(await listDecisions(repositoryId))
    setEdicao(null)
    toast.success('Decisão salva.')
  }

  async function excluir(decisao: Decision) {
    const confirmado = await confirmar({
      title: 'Excluir esta decisão?',
      description: decisao.title,
      confirmLabel: 'Excluir',
      destructive: true,
    })

    if (!confirmado) {
      return
    }

    try {
      await deleteDecision(decisao.id)
      setDecisoes(await listDecisions(repositoryId))
      toast.success('Decisão excluída.')
    } catch (e) {
      await alertar({
        title: 'Não foi possível excluir',
        description: (e as Error).message,
      })
    }
  }

  return (
    <div className="space-y-5">
      <div className="flex items-start justify-between gap-3">
        <div>
          <h2 className="text-xl font-semibold tracking-tight">Timeline</h2>
          <p className="text-sm text-muted-foreground">
            As decisões de negócio do projeto, da mais recente para a mais antiga.
          </p>
        </div>

        <Button onClick={() => setEdicao('nova')}>
          <Plus />
          Nova decisão
        </Button>
      </div>

      <Card>
        <CardContent className="text-sm text-muted-foreground">
          A IA registra uma decisão quando a análise de um commit encontra uma mudança de regra do
          processo. Para garantir que uma decisão entre, escreva{' '}
          <code className="rounded bg-muted px-1 py-0.5 text-foreground">DECISÃO: o que foi decidido</code>{' '}
          na mensagem do commit.
        </CardContent>
      </Card>

      {erro && (
        <Card className="border-destructive/40">
          <CardContent className="text-sm text-destructive">
            Erro ao carregar as decisões: {erro}
          </CardContent>
        </Card>
      )}

      {!erro && decisoes === null && <Skeleton className="h-64 w-full rounded-xl" />}

      {decisoes !== null && decisoes.length === 0 && (
        <Card>
          <CardContent className="text-sm text-muted-foreground">
            Nenhuma decisão registrada ainda.
          </CardContent>
        </Card>
      )}

      {decisoes !== null && decisoes.length > 0 && (
        <div className="space-y-6">
          {agruparPorMes(decisoes).map((grupo) => (
            <section key={grupo.mes} className="space-y-2">
              <h3 className="text-sm font-semibold text-muted-foreground capitalize">{grupo.mes}</h3>

              <ol className="space-y-2 border-l-2 pl-4">
                {grupo.decisoes.map((decisao) => (
                  <ItemDaLinha
                    key={decisao.id}
                    decisao={decisao}
                    onEditar={() => setEdicao(decisao)}
                    onExcluir={() => void excluir(decisao)}
                  />
                ))}
              </ol>
            </section>
          ))}
        </div>
      )}

      {edicao !== null && (
        <FormularioDecisao
          decisao={edicao === 'nova' ? null : edicao}
          onSalvar={salvar}
          onFechar={() => setEdicao(null)}
        />
      )}
    </div>
  )
}

function agruparPorMes(decisoes: Decision[]) {
  const grupos: { mes: string; decisoes: Decision[] }[] = []

  for (const decisao of decisoes) {
    const mes = new Date(decisao.decidedAt).toLocaleDateString('pt-BR', {
      month: 'long',
      year: 'numeric',
    })

    const ultimo = grupos[grupos.length - 1]

    if (ultimo && ultimo.mes === mes) {
      ultimo.decisoes.push(decisao)
    } else {
      grupos.push({ mes, decisoes: [decisao] })
    }
  }

  return grupos
}

type ItemDaLinhaProps = {
  decisao: Decision
  onEditar: () => void
  onExcluir: () => void
}

function ItemDaLinha({ decisao, onEditar, onExcluir }: ItemDaLinhaProps) {
  return (
    <li className="relative">
      {/* a bolinha em cima da linha vertical */}
      <span className="absolute top-5 -left-[23px] size-2.5 rounded-full bg-primary ring-4 ring-background" />

      <Card className="py-3">
        <CardContent className="flex items-start gap-3">
          <RowActions onEdit={onEditar} onDelete={onExcluir} />

          <div className="min-w-0 flex-1 space-y-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-mono text-xs text-muted-foreground">
                {new Date(decisao.decidedAt).toLocaleDateString('pt-BR')}
              </span>

              {decisao.module && (
                <Badge variant="secondary" className="font-normal text-muted-foreground">
                  {decisao.module}
                </Badge>
              )}

              {decisao.releaseTag && <ReleaseTagBadge tag={decisao.releaseTag} />}

              {decisao.commitId !== null && decisao.commitSha && (
                <Link
                  to={`/commits/${decisao.commitId}`}
                  className="font-mono text-xs text-muted-foreground hover:text-foreground hover:underline"
                >
                  {decisao.commitSha.slice(0, 7)}
                </Link>
              )}
            </div>

            <p className="leading-snug font-medium">{decisao.title}</p>

            {decisao.description && (
              <p className="text-sm leading-relaxed whitespace-pre-line text-muted-foreground">
                {decisao.description}
              </p>
            )}
          </div>
        </CardContent>
      </Card>
    </li>
  )
}

type FormularioDecisaoProps = {
  decisao: Decision | null
  onSalvar: (dados: SaveDecisionRequest) => Promise<void>
  onFechar: () => void
}

// "2026-11-24" no fuso do navegador, pro campo de data
function diaLocal(data: Date) {
  const mes = String(data.getMonth() + 1).padStart(2, '0')
  const dia = String(data.getDate()).padStart(2, '0')

  return `${data.getFullYear()}-${mes}-${dia}`
}

function FormularioDecisao({ decisao, onSalvar, onFechar }: FormularioDecisaoProps) {
  const alertar = useAlert()

  const [dia, setDia] = useState(diaLocal(decisao ? new Date(decisao.decidedAt) : new Date()))
  const [titulo, setTitulo] = useState(decisao?.title ?? '')
  const [descricao, setDescricao] = useState(decisao?.description ?? '')
  const [modulo, setModulo] = useState(decisao?.module ?? '')
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()
    setSalvando(true)

    try {
      await onSalvar({
        // meio-dia: a data nao muda de dia ao converter de fuso
        decidedAt: new Date(`${dia}T12:00:00`).toISOString(),
        title: titulo.trim(),
        description: descricao.trim() || null,
        module: modulo.trim() || null,
      })
    } catch (e) {
      await alertar({
        title: 'Não foi possível salvar a decisão',
        description: (e as Error).message,
      })
      setSalvando(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(aberto) => {
        if (!aberto) onFechar()
      }}
    >
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{decisao === null ? 'Nova decisão' : 'Editar decisão'}</DialogTitle>
        </DialogHeader>

        <form className="space-y-4" onSubmit={(e) => void salvar(e)}>
          <div className="space-y-1.5">
            <Label htmlFor="decisaoTitulo">Decisão</Label>
            <Textarea
              id="decisaoTitulo"
              placeholder="Ex.: O estoque só vai para a doca quando a separação é concluída."
              value={titulo}
              maxLength={500}
              rows={2}
              required
              autoFocus
              onChange={(e) => setTitulo(e.target.value)}
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="decisaoDescricao">Detalhes</Label>
            <Textarea
              id="decisaoDescricao"
              placeholder="Por que foi decidido, o que muda, exceções. Opcional."
              value={descricao}
              maxLength={4000}
              rows={4}
              onChange={(e) => setDescricao(e.target.value)}
            />
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <Label htmlFor="decisaoData">Data</Label>
              <Input
                id="decisaoData"
                type="date"
                value={dia}
                required
                onChange={(e) => setDia(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="decisaoModulo">Módulo</Label>
              <Input
                id="decisaoModulo"
                placeholder="Opcional"
                value={modulo}
                maxLength={200}
                onChange={(e) => setModulo(e.target.value)}
              />
            </div>
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" disabled={salvando} onClick={onFechar}>
              Cancelar
            </Button>
            <Button type="submit" disabled={salvando}>
              Salvar
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
