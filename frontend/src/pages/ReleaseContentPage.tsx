import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ChevronDown, ChevronRight, Loader2, RefreshCw, Sparkles, Star } from 'lucide-react'
import { toast } from 'sonner'
import {
  generateReleaseContent,
  getReleaseContent,
  type ReleaseContent,
  type ReleaseContentAttentionCommit,
  type ReleaseContentItem,
  type ReleaseContentItemCommit,
  type ReleaseContentSection,
} from '@/api/releases'
import { BackButton } from '@/components/BackButton'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { useConfirm } from '@/context/confirm'

const INTERVALO_ATUALIZACAO_MS = 5000

type Visao = 'cliente' | 'time'

const secoes: { section: ReleaseContentSection; title: string }[] = [
  { section: 'Feature', title: 'Novidades' },
  { section: 'Improvement', title: 'Melhorias' },
  { section: 'Fix', title: 'Correções' },
  { section: 'Internal', title: 'Interno' },
]

export function ReleaseContentPage() {
  const { id } = useParams()

  // key: abrir outra release remonta a tela e busca de novo
  return <ConteudoDaVersao key={id} id={Number(id)} />
}

function ConteudoDaVersao({ id }: { id: number }) {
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
        description: 'O conteúdo atual desta versão é apagado e a IA gera outro no lugar.',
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
      toast.error((e as Error).message)
    } finally {
      setEnviando(false)
    }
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
          <BackButton to="/releases" label="Releases" />

          <div>
            <h2 className="text-xl font-semibold tracking-tight">
              Conteúdo da versão <span className="font-mono">{conteudo.tagName}</span>
            </h2>

            {conteudo.generatedAt && (
              <p className="text-sm text-muted-foreground">
                Gerado em {new Date(conteudo.generatedAt).toLocaleString('pt-BR')}
              </p>
            )}
          </div>
        </div>

        {pronto && (
          <div className="flex flex-wrap items-center gap-2">
            <Button
              variant={visao === 'cliente' ? 'default' : 'outline'}
              size="sm"
              onClick={() => setVisao('cliente')}
            >
              Cliente
            </Button>
            <Button
              variant={visao === 'time' ? 'default' : 'outline'}
              size="sm"
              onClick={() => setVisao('time')}
            >
              Time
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
            <Loader2 className="size-5 shrink-0 animate-spin text-primary" />A IA está gerando o
            conteúdo desta versão. Costuma levar alguns minutos, e esta tela se atualiza sozinha.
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

      {pronto && <Itens conteudo={conteudo} visao={visao} />}

      {pronto && visao === 'time' && <AtencaoNaImplantacao commits={conteudo.attentionCommits} />}
    </div>
  )
}

function Itens({ conteudo, visao }: { conteudo: ReleaseContent; visao: Visao }) {
  const visiveis: ReleaseContentItem[] = []

  for (const item of conteudo.items) {
    // a visao do cliente so mostra o que e voltado a ele
    if (visao === 'time' || item.audience === 'Customer') {
      visiveis.push(item)
    }
  }

  if (visiveis.length === 0) {
    return (
      <Card>
        <CardContent className="text-sm text-muted-foreground">
          Nenhuma mudança desta versão é voltada ao cliente.
        </CardContent>
      </Card>
    )
  }

  return (
    <>
      {secoes.map((secao) => (
        <Secao
          key={secao.section}
          titulo={secao.title}
          itens={visiveis.filter((item) => item.section === secao.section)}
          visao={visao}
        />
      ))}
    </>
  )
}

type SecaoProps = {
  titulo: string
  itens: ReleaseContentItem[]
  visao: Visao
}

function Secao({ titulo, itens, visao }: SecaoProps) {
  if (itens.length === 0) {
    return null
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">
          {titulo} ({itens.length})
        </CardTitle>
      </CardHeader>

      <CardContent>
        <ul className="divide-y rounded-lg border">
          {itens.map((item) => (
            <Item key={item.id} item={item} visao={visao} />
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}

function Item({ item, visao }: { item: ReleaseContentItem; visao: Visao }) {
  let texto = item.technicalText

  if (visao === 'cliente' && item.customerText) {
    texto = item.customerText
  }

  // dentro da secao "Interno" o selo seria repetido
  const mostrarSeloInterno =
    visao === 'time' && item.audience === 'Internal' && item.section !== 'Internal'

  return (
    <li className="space-y-2 px-4 py-3">
      <div className="flex flex-wrap items-center gap-2">
        <p className="font-medium">{item.title}</p>

        {item.isHighlight && (
          <Badge className="gap-1 border-transparent bg-amber-400 text-amber-950">
            <Star />
            Destaque
          </Badge>
        )}

        {mostrarSeloInterno && <Badge variant="outline">Interno</Badge>}

        {item.module && <span className="text-xs text-muted-foreground">{item.module}</span>}
      </div>

      <p className="text-sm whitespace-pre-line text-muted-foreground">{texto}</p>

      {visao === 'time' && <CommitsDoItem commits={item.commits} />}
    </li>
  )
}

function CommitsDoItem({ commits }: { commits: ReleaseContentItemCommit[] }) {
  const [aberto, setAberto] = useState(false)

  return (
    <div>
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
  if (commits.length === 0) {
    return null
  }

  return (
    <Card className="border-amber-400/40">
      <CardHeader>
        <CardTitle className="text-base">Atenção na implantação ({commits.length})</CardTitle>
      </CardHeader>

      <CardContent>
        <ul className="divide-y rounded-lg border">
          {commits.map((commit) => (
            <li key={commit.id}>
              <Link
                to={`/commits/${commit.id}`}
                className="flex flex-wrap items-center gap-2 px-4 py-3 text-sm transition-colors hover:bg-muted/50"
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
      </CardContent>
    </Card>
  )
}
