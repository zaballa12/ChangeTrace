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
import { DatePicker } from '@/components/DatePicker'
import { FilterCard } from '@/components/FilterCard'
import { ReleaseTagBadge } from '@/components/ReleaseBadges'
import { RowActions } from '@/components/RowActions'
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
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import { Skeleton } from '@/components/ui/skeleton'
import { Textarea } from '@/components/ui/textarea'
import { useAlert } from '@/context/alert'
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'
import { describePeriod } from '@/lib/period'
import { cn } from '@/lib/utils'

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

// valor do item "Todos" no select de modulo
const TODOS = '__todos__'

type FiltrosDecisao = {
  from: string
  to: string
  // vazio = todos os modulos
  modulo: string
}

const filtrosVazios: FiltrosDecisao = { from: '', to: '', modulo: '' }

function LinhaDoTempo({ repositoryId }: { repositoryId: number }) {
  const alertar = useAlert()
  const confirmar = useConfirm()

  const [decisoes, setDecisoes] = useState<Decision[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [edicao, setEdicao] = useState<Edicao>(null)
  const [filtros, setFiltros] = useState(filtrosVazios)

  // todas as decisoes vem de uma vez, entao o filtro e feito aqui mesmo
  const modulos = [...new Set((decisoes ?? []).flatMap((x) => (x.module ? [x.module] : [])))].sort(
    (a, b) => a.localeCompare(b, 'pt-BR'),
  )
  const modulo = modulos.includes(filtros.modulo) ? filtros.modulo : ''
  const visiveis = (decisoes ?? []).filter((x) => {
    const dia = diaLocal(new Date(x.decidedAt))

    if (modulo && x.module !== modulo) return false
    if (filtros.from && dia < filtros.from) return false
    if (filtros.to && dia > filtros.to) return false
    return true
  })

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
        <FiltrosLinhaDoTempo applied={filtros} onApply={setFiltros} modulos={modulos} />
      )}

      {decisoes !== null && decisoes.length > 0 && visiveis.length === 0 && (
        <Card>
          <CardContent className="text-sm text-muted-foreground">
            Nenhuma decisão nesse filtro.
          </CardContent>
        </Card>
      )}

      {visiveis.length > 0 && (
        <ol>
          {agruparPorDia(visiveis).map((grupo, i, grupos) => (
            <DiaDaLinha key={grupo.dia} data={grupo.data} ultimo={i === grupos.length - 1}>
              {grupo.decisoes.map((decisao) => (
                <ItemDaLinha
                  key={decisao.id}
                  decisao={decisao}
                  onFiltrarModulo={(x) => setFiltros({ ...filtros, modulo: x })}
                  onEditar={() => setEdicao(decisao)}
                  onExcluir={() => void excluir(decisao)}
                />
              ))}
            </DiaDaLinha>
          ))}
        </ol>
      )}

      {edicao !== null && (
        <FormularioDecisao
          decisao={edicao === 'nova' ? null : edicao}
          onSalvar={salvar}
          onFechar={() => setEdicao(null)}
          modulos={modulos}
        />
      )}
    </div>
  )
}

type FiltrosLinhaDoTempoProps = {
  applied: FiltrosDecisao
  onApply: (filtros: FiltrosDecisao) => void
  modulos: string[]
}

function FiltrosLinhaDoTempo({ applied, onApply, modulos }: FiltrosLinhaDoTempoProps) {
  // rascunho: o que esta nos campos so vira filtro ao clicar em Filtrar
  const [draft, setDraft] = useState(applied)
  // clicar no modulo de uma decisao muda o filtro por fora; o rascunho acompanha
  const [anterior, setAnterior] = useState(applied)

  if (applied !== anterior) {
    setAnterior(applied)
    setDraft(applied)
  }

  const chips = [describePeriod(applied.from, applied.to)]
  if (applied.modulo) chips.push(`módulo: ${applied.modulo}`)

  return (
    <FilterCard
      chips={chips.filter(Boolean)}
      onApply={() => onApply({ ...draft })}
      onClear={() => onApply({ ...filtrosVazios })}
    >
      <div className="space-y-1.5">
        <Label htmlFor="decisaoDe">De</Label>
        <DatePicker
          id="decisaoDe"
          value={draft.from}
          onChange={(v) => setDraft({ ...draft, from: v })}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="decisaoAte">Até</Label>
        <DatePicker
          id="decisaoAte"
          value={draft.to}
          onChange={(v) => setDraft({ ...draft, to: v })}
        />
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="decisaoFiltroModulo">Módulo</Label>
        <Select
          value={draft.modulo || TODOS}
          onValueChange={(v) => setDraft({ ...draft, modulo: !v || v === TODOS ? '' : v })}
        >
          <SelectTrigger id="decisaoFiltroModulo" className="w-full">
            <SelectValue>{(v: string) => (v === TODOS ? 'Todos' : v)}</SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={TODOS}>Todos</SelectItem>
            {modulos.map((x) => (
              <SelectItem key={x} value={x}>
                {x}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>
    </FilterCard>
  )
}

// as decisoes ja vem da mais recente para a mais antiga; agrupa as do mesmo dia
function agruparPorDia(decisoes: Decision[]) {
  const grupos: { dia: string; data: Date; decisoes: Decision[] }[] = []

  for (const decisao of decisoes) {
    const data = new Date(decisao.decidedAt)
    const dia = diaLocal(data)
    const ultimo = grupos[grupos.length - 1]

    if (ultimo && ultimo.dia === dia) {
      ultimo.decisoes.push(decisao)
    } else {
      grupos.push({ dia, data, decisoes: [decisao] })
    }
  }

  return grupos
}

// "Hoje", "Ontem" ou "27 de novembro"; o ano so aparece quando nao e o atual
function nomeDoDia(data: Date) {
  const hoje = new Date()
  const ontem = new Date(hoje)
  ontem.setDate(hoje.getDate() - 1)

  if (diaLocal(data) === diaLocal(hoje)) return 'Hoje'
  if (diaLocal(data) === diaLocal(ontem)) return 'Ontem'

  return data.toLocaleDateString('pt-BR', {
    day: 'numeric',
    month: 'long',
    year: data.getFullYear() === hoje.getFullYear() ? undefined : 'numeric',
  })
}

type DiaDaLinhaProps = {
  data: Date
  ultimo: boolean
  children: React.ReactNode
}

function DiaDaLinha({ data, ultimo, children }: DiaDaLinhaProps) {
  return (
    <li className="flex gap-4">
      {/* a bolinha marca o dia; a linha desce ate o proximo dia e para no ultimo */}
      <div className="flex w-2.5 shrink-0 flex-col items-center">
        <span className="mt-1.5 size-2.5 shrink-0 rounded-full bg-primary ring-4 ring-primary/15" />
        {!ultimo && <span className="mt-2 w-px flex-1 bg-border" />}
      </div>

      <div className={cn('min-w-0 flex-1 space-y-2', !ultimo && 'pb-8')}>
        <p className="text-sm">
          <span className="font-semibold">{nomeDoDia(data)}</span>
          <span className="text-muted-foreground">
            {' · '}
            {data.toLocaleDateString('pt-BR', { weekday: 'long' })}
          </span>
        </p>

        <ul className="divide-y rounded-lg border bg-card">{children}</ul>
      </div>
    </li>
  )
}

type ItemDaLinhaProps = {
  decisao: Decision
  onFiltrarModulo: (modulo: string) => void
  onEditar: () => void
  onExcluir: () => void
}

function ItemDaLinha({ decisao, onFiltrarModulo, onEditar, onExcluir }: ItemDaLinhaProps) {
  const modulo = decisao.module
  const temDetalhes = decisao.releaseTag || (decisao.commitId !== null && decisao.commitSha)

  return (
    <li className="flex items-start gap-3 px-4 py-3">
      <RowActions onEdit={onEditar} onDelete={onExcluir} />

      <div className="min-w-0 flex-1 space-y-1.5">
        {modulo && (
          <button
            type="button"
            title="Filtrar por este módulo"
            className="block text-xs font-medium text-primary hover:underline"
            onClick={() => onFiltrarModulo(modulo)}
          >
            {modulo}
          </button>
        )}

        <p className="leading-snug font-medium">{decisao.title}</p>

        {decisao.description && (
          <p className="text-sm leading-relaxed whitespace-pre-line text-muted-foreground">
            {decisao.description}
          </p>
        )}

        {temDetalhes && (
          <div className="flex flex-wrap items-center gap-2 pt-1">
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
        )}
      </div>
    </li>
  )
}

type FormularioDecisaoProps = {
  decisao: Decision | null
  onSalvar: (dados: SaveDecisionRequest) => Promise<void>
  onFechar: () => void
  // sugestoes do campo modulo, para nao surgirem nomes parecidos
  modulos: string[]
}

// "2026-11-24" no fuso do navegador, pro campo de data
function diaLocal(data: Date) {
  const mes = String(data.getMonth() + 1).padStart(2, '0')
  const dia = String(data.getDate()).padStart(2, '0')

  return `${data.getFullYear()}-${mes}-${dia}`
}

function FormularioDecisao({ decisao, onSalvar, onFechar, modulos }: FormularioDecisaoProps) {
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
              <DatePicker id="decisaoData" value={dia} required onChange={setDia} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="decisaoModulo">Módulo</Label>
              <Input
                id="decisaoModulo"
                placeholder="Opcional"
                list="decisaoModulos"
                value={modulo}
                maxLength={200}
                onChange={(e) => setModulo(e.target.value)}
              />
              <datalist id="decisaoModulos">
                {modulos.map((x) => (
                  <option key={x} value={x} />
                ))}
              </datalist>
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
