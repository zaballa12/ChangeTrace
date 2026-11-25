import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import {
  ChevronDown,
  ChevronRight,
  ChevronsDownUp,
  ChevronsUpDown,
  FileDown,
  Loader2,
  Pencil,
  RefreshCw,
  Sheet,
  Sparkles,
  Star,
  TriangleAlert,
  Users,
  Wrench,
  type LucideIcon,
} from 'lucide-react'
import {
  generateReleaseContent,
  getReleaseContent,
  updateReleaseContentItem,
  type ReleaseContent,
  type ReleaseContentAttentionCommit,
  type ReleaseContentItem,
  type ReleaseContentItemEdit,
  type ReleaseContentItemCommit,
  type ReleaseContentSection,
} from '@/api/releases'
import { BackButton } from '@/components/BackButton'
import { TicketBadge } from '@/components/CommitBadges'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import { Skeleton } from '@/components/ui/skeleton'
import { useConfirm } from '@/context/confirm'
import { useAlert } from '@/context/alert'
import {
  exportPdf,
  exportSpreadsheet,
  sectionTitles,
  ticketsDoItem,
} from '@/lib/release-content-export'
import { cn } from '@/lib/utils'

const INTERVALO_ATUALIZACAO_MS = 5000

type Visao = 'cliente' | 'time'

const secoes = Object.keys(sectionTitles) as ReleaseContentSection[]

// mesmas cores dos badges de tipo de mudanca
const corDaSecao: Record<ReleaseContentSection, string> = {
  Feature: 'bg-violet-500',
  Improvement: 'bg-sky-500',
  Fix: 'bg-teal-500',
  Internal: 'bg-zinc-500',
}

// etiqueta de tipo ao lado do titulo: ajuda a bater o olho, inclusive no PDF
// HOT e o destaque da versao; o resto vai pela secao
function etiquetaDoItem(item: ReleaseContentItem) {
  if (item.isHighlight) return { texto: 'HOT', cor: 'bg-orange-500 text-white' }
  if (item.section === 'Fix') return { texto: 'FIX', cor: 'bg-teal-500 text-white' }
  if (item.section === 'Internal') return { texto: 'INTERNO', cor: 'bg-zinc-500 text-white' }
  return { texto: 'NEW', cor: 'bg-blue-500 text-white' }
}

export function ReleaseContentPage() {
  const { id } = useParams()

  // key: abrir outra release remonta a tela e busca de novo
  return <ConteudoDaVersao key={id} id={Number(id)} />
}

function ConteudoDaVersao({ id }: { id: number }) {
  const alertar = useAlert()
  const confirmar = useConfirm()

  const [conteudo, setConteudo] = useState<ReleaseContent | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [visao, setVisao] = useState<Visao>('cliente')
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    // so ignora a resposta se a tela ja mudou; cancelar gerava excecao no backend
    let ignorar = false

    getReleaseContent(id)
      .then((resposta) => {
        if (!ignorar) setConteudo(resposta)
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

  const gerando =
    conteudo !== null && (conteudo.status === 'Pending' || conteudo.status === 'Processing')

  // enquanto a IA gera, a tela se atualiza sozinha
  useEffect(() => {
    if (!gerando) {
      return
    }

    const timer = setInterval(() => {
      getReleaseContent(id)
        .then(setConteudo)
        .catch(() => {
          // falha passageira: tenta de novo no proximo intervalo
        })
    }, INTERVALO_ATUALIZACAO_MS)

    return () => {
      clearInterval(timer)
    }
  }, [gerando, id])

  async function gerar() {
    if (conteudo !== null && conteudo.status === 'Done') {
      const confirmado = await confirmar({
        title: 'Gerar o conteúdo de novo?',
        description:
          'O conteúdo atual desta versão é apagado, junto com o que foi editado nele, e a IA gera outro no lugar.',
        confirmLabel: 'Gerar de novo',
      })

      if (!confirmado) {
        return
      }
    }

    setEnviando(true)

    try {
      await generateReleaseContent(id)
      setConteudo(await getReleaseContent(id))
    } catch (e) {
      await alertar({
        title: 'Não foi possível gerar o conteúdo',
        description: (e as Error).message,
      })
    } finally {
      setEnviando(false)
    }
  }

  async function salvarItem(item: ReleaseContentItem, dados: ReleaseContentItemEdit) {
    await updateReleaseContentItem(id, item.id, dados)

    setConteudo((atual) => {
      if (atual === null) return atual

      return {
        ...atual,
        items: atual.items.map((x) =>
          x.id === item.id
            ? { ...x, title: dados.title, customerText: dados.description, isHighlight: dados.isHighlight }
            : x,
        ),
      }
    })
  }

  if (carregando) {
    return <Skeleton className="h-96 w-full rounded-xl" />
  }

  if (erro || !conteudo) {
    return (
      <div className="flex items-center gap-3">
        <BackButton to="/releases" label="Releases" />
        <p className="text-sm text-destructive">Erro ao carregar o conteúdo da versão: {erro}</p>
      </div>
    )
  }

  const pronto = conteudo.status === 'Done'

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="print:hidden">
            <BackButton to="/releases" label="Releases" />
          </div>

          <div>
            <h2 className="text-xl font-semibold tracking-tight">
              Conteúdo da versão <span className="font-mono">{conteudo.tagName}</span>
            </h2>

            {conteudo.generatedAt && (
              <p className="text-sm text-muted-foreground">
                Gerado em {new Date(conteudo.generatedAt).toLocaleString('pt-BR')}
                <span className="hidden print:inline">
                  {' '}
                  · Visão {visao === 'cliente' ? 'do cliente' : 'do time'}
                </span>
              </p>
            )}
          </div>
        </div>

        {pronto && (
          <div className="flex flex-wrap items-center gap-2 print:hidden">
            <Button variant="outline" size="sm" onClick={() => exportPdf(conteudo, visao)}>
              <FileDown />
              PDF
            </Button>
            <Button variant="outline" size="sm" onClick={() => exportSpreadsheet(conteudo)}>
              <Sheet />
              Planilha
            </Button>
            <Button variant="outline" size="sm" disabled={enviando} onClick={() => void gerar()}>
              <RefreshCw />
              Gerar de novo
            </Button>
          </div>
        )}
      </div>

      {conteudo.status === null && (
        <Card>
          <CardContent className="flex flex-wrap items-center justify-between gap-4">
            <p className="text-sm text-muted-foreground">
              O conteúdo desta versão ainda não foi gerado.
            </p>
            <Button disabled={enviando} onClick={() => void gerar()}>
              <Sparkles />
              Gerar conteúdo
            </Button>
          </CardContent>
        </Card>
      )}

      {gerando && (
        <Card>
          <CardContent className="flex items-center gap-3 text-sm text-muted-foreground">
            <Loader2 className="size-5 shrink-0 animate-spin text-primary" />
            Gerando o conteúdo. Pode levar alguns minutos.
          </CardContent>
        </Card>
      )}

      {conteudo.status === 'Failed' && (
        <Card className="border-destructive/40">
          <CardContent className="flex flex-wrap items-center justify-between gap-4">
            <p className="text-sm text-destructive">A geração falhou: {conteudo.error}</p>
            <Button variant="outline" disabled={enviando} onClick={() => void gerar()}>
              <RefreshCw />
              Tentar de novo
            </Button>
          </CardContent>
        </Card>
      )}

      {pronto && (
        <>
          <SeletorDeVisao conteudo={conteudo} visao={visao} onChange={setVisao} />

          {visao === 'time' && (
            <p className="text-xs text-muted-foreground print:hidden">
              Para o ticket aparecer no item, cite <span className="font-mono">TKT 1234</span> na
              mensagem do commit.
            </p>
          )}

          {visao === 'time' && <AtencaoNaImplantacao commits={conteudo.attentionCommits} />}

          {/* key: trocar de visao abre todas as secoes de novo */}
          <Itens key={visao} conteudo={conteudo} visao={visao} onSalvarItem={salvarItem} />
        </>
      )}
    </div>
  )
}

function itensDaVisao(conteudo: ReleaseContent, visao: Visao) {
  // a visao do cliente so mostra o que e voltado a ele
  return conteudo.items.filter((item) => visao === 'time' || item.audience === 'Customer')
}

type SeletorDeVisaoProps = {
  conteudo: ReleaseContent
  visao: Visao
  onChange: (visao: Visao) => void
}

function SeletorDeVisao({ conteudo, visao, onChange }: SeletorDeVisaoProps) {
  return (
    <div role="tablist" className="grid gap-3 sm:grid-cols-2 print:hidden">
      <OpcaoDeVisao
        icone={Users}
        titulo="Cliente"
        descricao="O que muda para quem usa o sistema"
        quantidade={itensDaVisao(conteudo, 'cliente').length}
        ativa={visao === 'cliente'}
        onClick={() => onChange('cliente')}
      />
      <OpcaoDeVisao
        icone={Wrench}
        titulo="Time"
        descricao="Tudo, com textos técnicos, commits e atenção na implantação"
        quantidade={itensDaVisao(conteudo, 'time').length}
        ativa={visao === 'time'}
        onClick={() => onChange('time')}
      />
    </div>
  )
}

type OpcaoDeVisaoProps = {
  icone: LucideIcon
  titulo: string
  descricao: string
  quantidade: number
  ativa: boolean
  onClick: () => void
}

function OpcaoDeVisao({ icone: Icone, titulo, descricao, quantidade, ativa, onClick }: OpcaoDeVisaoProps) {
  return (
    <button
      type="button"
      role="tab"
      aria-selected={ativa}
      onClick={onClick}
      className={cn(
        'flex items-center gap-4 rounded-xl border p-4 text-left transition-colors',
        ativa ? 'border-primary bg-primary/10 ring-1 ring-primary' : 'bg-card hover:bg-muted/50',
      )}
    >
      <span
        className={cn(
          'flex size-11 shrink-0 items-center justify-center rounded-lg',
          ativa ? 'bg-primary text-primary-foreground' : 'bg-muted text-muted-foreground',
        )}
      >
        <Icone className="size-5" />
      </span>

      <span className="min-w-0 flex-1">
        <span className="block text-base font-semibold">{titulo}</span>
        <span className="block text-sm text-muted-foreground">{descricao}</span>
      </span>

      <span className={cn('text-2xl font-semibold tabular-nums', !ativa && 'text-muted-foreground')}>
        {quantidade}
      </span>
    </button>
  )
}

type SalvarItem = (item: ReleaseContentItem, dados: ReleaseContentItemEdit) => Promise<void>

type ItensProps = {
  conteudo: ReleaseContent
  visao: Visao
  onSalvarItem: SalvarItem
}

function Itens({ conteudo, visao, onSalvarItem }: ItensProps) {
  const [recolhidas, setRecolhidas] = useState<ReleaseContentSection[]>([])

  const visiveis = itensDaVisao(conteudo, visao)

  if (visiveis.length === 0) {
    return (
      <Card>
        <CardContent className="text-sm text-muted-foreground">
          Nenhuma mudança desta versão é voltada ao cliente.
        </CardContent>
      </Card>
    )
  }

  const comItens = secoes.filter((secao) => visiveis.some((item) => item.section === secao))
  const destaques = visiveis.filter((item) => item.isHighlight).length
  const tudoRecolhido = comItens.every((secao) => recolhidas.includes(secao))

  function alternar(secao: ReleaseContentSection) {
    setRecolhidas((atual) =>
      atual.includes(secao) ? atual.filter((x) => x !== secao) : [...atual, secao],
    )
  }

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-muted-foreground">
          {comItens.map((secao) => (
            <span key={secao} className="flex items-center gap-1.5">
              <span className={cn('size-2 rounded-full', corDaSecao[secao])} />
              <span className="font-medium text-foreground">
                {visiveis.filter((item) => item.section === secao).length}
              </span>
              {sectionTitles[secao].toLowerCase()}
            </span>
          ))}

          {destaques > 0 && (
            <span className="flex items-center gap-1.5">
              <Star className="size-3.5 fill-amber-400 text-amber-400" />
              <span className="font-medium text-foreground">{destaques}</span>
              {destaques === 1 ? 'destaque' : 'destaques'}
            </span>
          )}
        </div>

        <Button
          variant="ghost"
          size="sm"
          className="print:hidden"
          onClick={() => setRecolhidas(tudoRecolhido ? [] : comItens)}
        >
          {tudoRecolhido ? <ChevronsUpDown /> : <ChevronsDownUp />}
          {tudoRecolhido ? 'Abrir tudo' : 'Recolher tudo'}
        </Button>
      </div>

      {comItens.map((secao) => (
        <Secao
          key={secao}
          secao={secao}
          itens={visiveis.filter((item) => item.section === secao)}
          visao={visao}
          onSalvarItem={onSalvarItem}
          aberta={!recolhidas.includes(secao)}
          onToggle={() => alternar(secao)}
        />
      ))}
    </div>
  )
}

type SecaoProps = {
  secao: ReleaseContentSection
  itens: ReleaseContentItem[]
  visao: Visao
  onSalvarItem: SalvarItem
  aberta: boolean
  onToggle: () => void
}

function Secao({ secao, itens, visao, onSalvarItem, aberta, onToggle }: SecaoProps) {
  return (
    <Card className="gap-0 overflow-hidden py-0 print:break-inside-auto">
      <button
        type="button"
        aria-expanded={aberta}
        onClick={onToggle}
        className="flex items-center gap-3 px-5 py-4 text-left transition-colors hover:bg-muted/40"
      >
        <span className={cn('size-2.5 shrink-0 rounded-full', corDaSecao[secao])} />
        <span className="text-base font-semibold">{sectionTitles[secao]}</span>
        <Badge variant="secondary" className="tabular-nums">
          {itens.length}
        </Badge>

        <ChevronDown
          className={cn(
            'ml-auto size-4 text-muted-foreground transition-transform duration-200 print:hidden',
            !aberta && '-rotate-90',
          )}
        />
      </button>

      {/* recolhida some da tela, mas sai inteira no PDF */}
      <ul className={cn('divide-y border-t', !aberta && 'hidden print:block')}>
        {itens.map((item) => (
          <Item key={item.id} item={item} visao={visao} onSalvar={onSalvarItem} />
        ))}
      </ul>
    </Card>
  )
}

type ItemProps = {
  item: ReleaseContentItem
  visao: Visao
  onSalvar: SalvarItem
}

function Item({ item, visao, onSalvar }: ItemProps) {
  const alertar = useAlert()
  const [editando, setEditando] = useState(false)

  // a descricao e a mesma nas duas visoes; o time ve tambem os detalhes de regra.
  // Conteudo gerado antes disso pode ter item interno sem descricao: usa o texto do time
  const descricao = item.customerText ?? item.technicalText
  const detalhes = visao === 'time' && item.customerText ? item.technicalText : ''

  // dentro da secao "Interno" o selo seria repetido
  const mostrarSeloInterno =
    visao === 'time' && item.audience === 'Internal' && item.section !== 'Internal'

  async function alternarDestaque() {
    try {
      await onSalvar(item, {
        title: item.title,
        description: descricao,
        isHighlight: !item.isHighlight,
      })
    } catch (e) {
      await alertar({
        title: 'Não foi possível salvar o item',
        description: (e as Error).message,
      })
    }
  }

  if (editando) {
    return (
      <li className="border-l-2 border-l-primary px-5 py-4">
        <EdicaoDoItem
          item={item}
          descricao={descricao}
          onSalvar={(dados) => onSalvar(item, dados)}
          onFechar={() => setEditando(false)}
        />
      </li>
    )
  }

  return (
    <li
      className={cn(
        'space-y-1.5 border-l-2 border-l-transparent px-5 py-4 break-inside-avoid',
        item.isHighlight && 'border-l-amber-400',
      )}
    >
      <div className="flex flex-wrap items-center gap-2">
        {/* so pro time: e como o suporte se refere ao item ("12 testado") */}
        {visao === 'time' && (
          <span className="min-w-6 font-mono text-sm font-semibold text-muted-foreground tabular-nums">
            {item.number}.
          </span>
        )}

        <Badge
          className={cn(
            'border-transparent px-1.5 text-[10px] font-bold tracking-wide',
            etiquetaDoItem(item).cor,
          )}
        >
          {etiquetaDoItem(item).texto}
        </Badge>

        <h3 className="font-semibold leading-snug">{item.title}</h3>

        {ticketsDoItem(item).map((ticket) => (
          <TicketBadge key={ticket} ticket={ticket} />
        ))}

        {item.isHighlight && (
          <Badge className="gap-1 border-transparent bg-amber-400 text-amber-950">
            <Star />
            Destaque
          </Badge>
        )}

        {mostrarSeloInterno && <Badge variant="outline">Interno</Badge>}

        {item.module && (
          <Badge variant="secondary" className="font-normal text-muted-foreground">
            {item.module}
          </Badge>
        )}

        <div className="ml-auto flex items-center gap-0.5 print:hidden">
          <Button
            variant="ghost"
            size="icon-sm"
            title={item.isHighlight ? 'Tirar o destaque' : 'Marcar como destaque'}
            aria-label={item.isHighlight ? 'Tirar o destaque' : 'Marcar como destaque'}
            aria-pressed={item.isHighlight}
            onClick={() => void alternarDestaque()}
          >
            <Star className={cn(item.isHighlight && 'fill-amber-400 text-amber-400')} />
          </Button>

          <Button
            variant="ghost"
            size="icon-sm"
            title="Editar item"
            aria-label="Editar item"
            onClick={() => setEditando(true)}
          >
            <Pencil />
          </Button>
        </div>
      </div>

      <p className="text-sm leading-relaxed whitespace-pre-line text-muted-foreground">{descricao}</p>

      {detalhes && (
        <p className="rounded-md bg-muted/60 px-3 py-2 text-sm leading-relaxed whitespace-pre-line text-muted-foreground">
          <span className="font-medium text-foreground">Para o time: </span>
          {detalhes}
        </p>
      )}

      {visao === 'time' && <CommitsDoItem commits={item.commits} />}
    </li>
  )
}

type EdicaoDoItemProps = {
  item: ReleaseContentItem
  descricao: string
  onSalvar: (dados: ReleaseContentItemEdit) => Promise<void>
  onFechar: () => void
}

function EdicaoDoItem({ item, descricao, onSalvar, onFechar }: EdicaoDoItemProps) {
  const alertar = useAlert()

  const [titulo, setTitulo] = useState(item.title)
  const [texto, setTexto] = useState(descricao)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()
    setSalvando(true)

    try {
      await onSalvar({
        title: titulo.trim(),
        description: texto.trim(),
        isHighlight: item.isHighlight,
      })
      onFechar()
    } catch (e) {
      await alertar({
        title: 'Não foi possível salvar o item',
        description: (e as Error).message,
      })
      setSalvando(false)
    }
  }

  return (
    <form className="space-y-3" onSubmit={(e) => void salvar(e)}>
      <Input
        aria-label="Título"
        value={titulo}
        maxLength={300}
        required
        autoFocus
        onChange={(e) => setTitulo(e.target.value)}
      />

      <Textarea
        aria-label="Descrição"
        value={texto}
        maxLength={4000}
        required
        rows={4}
        onChange={(e) => setTexto(e.target.value)}
      />

      <div className="flex justify-end gap-2">
        <Button type="button" variant="ghost" size="sm" disabled={salvando} onClick={onFechar}>
          Cancelar
        </Button>
        <Button type="submit" size="sm" disabled={salvando}>
          Salvar
        </Button>
      </div>
    </form>
  )
}

function CommitsDoItem({ commits }: { commits: ReleaseContentItemCommit[] }) {
  const [aberto, setAberto] = useState(false)

  return (
    <div className="print:hidden">
      <button
        type="button"
        className="flex items-center gap-1 text-xs text-muted-foreground transition-colors hover:text-foreground"
        onClick={() => setAberto(!aberto)}
      >
        {aberto ? <ChevronDown className="size-3.5" /> : <ChevronRight className="size-3.5" />}
        {commits.length} commit(s)
      </button>

      {aberto && (
        <ul className="mt-1.5 space-y-1 pl-5">
          {commits.map((commit) => (
            <li key={commit.id} className="text-xs">
              <Link to={`/commits/${commit.id}`} className="hover:underline">
                <span className="font-mono text-muted-foreground">
                  {commit.commitSha.slice(0, 7)}
                </span>{' '}
                {commit.message.split('\n')[0]}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function AtencaoNaImplantacao({ commits }: { commits: ReleaseContentAttentionCommit[] }) {
  // comeca recolhida: a lista costuma ser longa e empurraria o conteudo pra baixo
  const [aberta, setAberta] = useState(false)

  if (commits.length === 0) {
    return null
  }

  return (
    // fora do PDF por enquanto: a lista de commits nao serve pra quem le o documento
    <Card className="gap-0 overflow-hidden border-amber-400/40 py-0 print:hidden">
      <button
        type="button"
        aria-expanded={aberta}
        onClick={() => setAberta(!aberta)}
        className="flex items-center gap-3 px-5 py-4 text-left transition-colors hover:bg-muted/40"
      >
        <TriangleAlert className="size-4 shrink-0 text-amber-400" />
        <span className="text-base font-semibold">Atenção na implantação</span>
        <Badge variant="secondary" className="tabular-nums">
          {commits.length}
        </Badge>

        <ChevronDown
          className={cn(
            'ml-auto size-4 text-muted-foreground transition-transform duration-200 print:hidden',
            !aberta && '-rotate-90',
          )}
        />
      </button>

      <ul className={cn('divide-y border-t', !aberta && 'hidden')}>
        {commits.map((commit) => (
          <li key={commit.id} className="break-inside-avoid">
            <Link
              to={`/commits/${commit.id}`}
              className="flex flex-wrap items-center gap-2 px-5 py-3 text-sm transition-colors hover:bg-muted/50"
            >
              <span className="font-mono text-xs text-muted-foreground">
                {commit.commitSha.slice(0, 7)}
              </span>
              <span className="min-w-0 flex-1 truncate">{commit.message.split('\n')[0]}</span>

              {commit.changesDatabase && <Badge variant="outline">Banco de dados</Badge>}
              {commit.changesApi && <Badge variant="outline">API</Badge>}
              {commit.changesConfig && <Badge variant="outline">Configuração</Badge>}
              {commit.addsDependency && <Badge variant="outline">Dependência</Badge>}
            </Link>
          </li>
        ))}
      </ul>
    </Card>
  )
}
