import { useState } from "react";
import { Link } from "react-router";
import { ChevronDown, ChevronRight, CircleHelp, Send } from "lucide-react";
import {
  askHistory,
  type HistoryAnswer,
  type HistoryAnswerItem,
  type HistoryCommitSource,
  type HistoryFilter,
} from "@/api/history";
import type { Decision } from "@/api/decisions";
import { ChangeTypeBadge, CriticalityBadge } from "@/components/CommitBadges";
import { ReleaseTagBadge } from "@/components/ReleaseBadges";
import { Badge } from "@/components/ui/badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { Textarea } from "@/components/ui/textarea";
import { useCurrentRepository } from "@/context/current-repository";
import { criticalityLabels } from "@/lib/commit-classification";
import { describePeriod } from "@/lib/period";
import { cn } from "@/lib/utils";

export function HistoryPage() {
  const { current } = useCurrentRepository();

  if (!current) {
    return (
      <p className="text-sm text-muted-foreground">
        Nenhum repositório selecionado.
      </p>
    );
  }

  // key: trocar de repositorio limpa a pergunta e a resposta
  return <PergunteAoHistorico key={current.id} repositoryId={current.id} />;
}

function PergunteAoHistorico({ repositoryId }: { repositoryId: number }) {
  const [pergunta, setPergunta] = useState("");
  const [resposta, setResposta] = useState<HistoryAnswer | null>(null);
  const [carregando, setCarregando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  async function perguntar(texto: string) {
    if (!texto.trim() || carregando) {
      return;
    }

    setPergunta(texto);
    setCarregando(true);
    setErro(null);
    setResposta(null);

    try {
      setResposta(await askHistory(repositoryId, texto.trim()));
    } catch (e) {
      setErro((e as Error).message);
    } finally {
      setCarregando(false);
    }
  }

  return (
    <div className="space-y-5">
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-xl font-semibold tracking-tight">
          Pergunte ao histórico
        </h2>

        <Ajuda />
      </div>

      <Card>
        <CardContent className="space-y-3">
          <Textarea
            value={pergunta}
            onChange={(e) => setPergunta(e.target.value)}
            // Enter pergunta; Shift+Enter quebra a linha
            onKeyDown={(e) => {
              if (e.key === "Enter" && !e.shiftKey) {
                e.preventDefault();
                void perguntar(pergunta);
              }
            }}
            placeholder="O que mudou na separação de pedidos este mês?"
            rows={3}
            className="resize-none"
          />

          <div className="flex justify-end">
            <Button
              onClick={() => void perguntar(pergunta)}
              disabled={carregando || !pergunta.trim()}
            >
              <Send />
              {carregando ? "Pensando..." : "Perguntar"}
            </Button>
          </div>
        </CardContent>
      </Card>

      {erro && (
        <Card className="border-destructive/40">
          <CardContent className="text-sm text-destructive">
            Não foi possível responder: {erro}
          </CardContent>
        </Card>
      )}

      {carregando && (
        <div className="space-y-3">
          <Skeleton className="h-6 w-2/3" />
          <Skeleton className="h-40 w-full rounded-xl" />
        </div>
      )}

      {resposta && <Resposta resposta={resposta} />}
    </div>
  );
}

const ajuda = [
  {
    titulo: "Como perguntar",
    texto:
      'Escreva do seu jeito. Pode citar módulo, período, versão, tipo de mudança ou criticidade, como em "O que mudou na expedição em novembro?".',
  },
  {
    titulo: "De onde vem a resposta",
    texto:
      "Das análises dos commits e das decisões registradas. Se o histórico não tiver nada sobre a pergunta, a tela avisa em vez de inventar.",
  },
  {
    titulo: "Como ler",
    texto:
      "O resumo vem primeiro. Depois, as mudanças, da mais importante para a menos; a setinha abre o detalhe de cada uma.",
  },
  {
    titulo: "Fontes",
    texto:
      'Os commits e as decisões que a resposta usou. Em "Critérios da busca" dá para ver como a pergunta foi entendida.',
  },
];

function Ajuda() {
  return (
    <Dialog>
      <DialogTrigger
        className={buttonVariants({ variant: "outline", size: "sm" })}
      >
        <CircleHelp />
        Ajuda
      </DialogTrigger>

      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="text-lg">Pergunte ao histórico</DialogTitle>
          <DialogDescription>
            Pergunte o que mudou no sistema e receba a resposta com as fontes.
          </DialogDescription>
        </DialogHeader>

        <ul className="divide-y rounded-lg border">
          {ajuda.map((x) => (
            <li key={x.titulo} className="space-y-1 px-4 py-3">
              <p className="text-sm font-medium">{x.titulo}</p>
              <p className="text-sm leading-relaxed text-muted-foreground">
                {x.texto}
              </p>
            </li>
          ))}
        </ul>
      </DialogContent>
    </Dialog>
  );
}

function Resposta({ resposta }: { resposta: HistoryAnswer }) {
  const [criterios, setCriterios] = useState(false);
  const totalFontes = resposta.commits.length + resposta.decisions.length;

  return (
    <div className="space-y-5">
      <Card>
        <CardContent className="text-base leading-relaxed">
          {resposta.summary}
        </CardContent>
      </Card>

      {resposta.items.length > 0 && (
        <ul className="divide-y rounded-lg border bg-card">
          {resposta.items.map((x, i) => (
            <Mudanca key={i} item={x} resposta={resposta} />
          ))}
        </ul>
      )}

      <OutrasMudancas resposta={resposta} />

      <div className="space-y-3">
        <div className="flex items-center justify-between gap-3">
          <h3 className="text-sm font-semibold">
            Fontes{" "}
            <span className="font-normal text-muted-foreground">
              ({totalFontes})
            </span>
          </h3>

          <Button
            variant="ghost"
            size="sm"
            onClick={() => setCriterios(!criterios)}
            aria-expanded={criterios}
          >
            <ChevronDown
              className={cn("transition-transform", criterios && "rotate-180")}
            />
            Critérios da busca
          </Button>
        </div>

        {criterios && <FiltroEntendido filtro={resposta.filter} />}

        {totalFontes === 0 && (
          <p className="text-sm text-muted-foreground">
            Nada no histórico bateu com a pergunta.
          </p>
        )}

        {resposta.commits.length > 0 && (
          <ul className="divide-y rounded-lg border bg-card">
            {resposta.commits.map((x) => (
              <FonteCommit key={x.commitId} fonte={x} />
            ))}
          </ul>
        )}

        {resposta.decisions.length > 0 && (
          <ul className="divide-y rounded-lg border bg-card">
            {resposta.decisions.map((x) => (
              <FonteDecisao key={x.id} decisao={x} />
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}

// uma mudanca da resposta: titulo e uma frase a vista, o detalhe so pra quem abrir
function Mudanca({
  item,
  resposta,
}: {
  item: HistoryAnswerItem;
  resposta: HistoryAnswer;
}) {
  const [aberto, setAberto] = useState(false);

  // na ordem que a IA citou: o primeiro e o commit principal da mudanca, e da o tipo da etiqueta
  const commits = item.commitIds.flatMap((id) =>
    resposta.commits.filter((x) => x.commitId === id),
  );
  const critico =
    commits.find((x) => x.criticality === "Critical") ??
    commits.find((x) => x.criticality === "High");
  const temDecisao = resposta.decisions.some((x) =>
    item.decisionIds.includes(x.id),
  );

  return (
    <li className="flex gap-2 px-4 py-3">
      {item.detail ? (
        <button
          type="button"
          onClick={() => setAberto(!aberto)}
          aria-expanded={aberto}
          aria-label={aberto ? "Esconder detalhe" : "Ver detalhe"}
          className="mt-0.5 h-fit rounded text-muted-foreground hover:text-foreground"
        >
          <ChevronRight
            className={cn("size-4 transition-transform", aberto && "rotate-90")}
          />
        </button>
      ) : (
        <span className="size-4 shrink-0" />
      )}

      <div className="min-w-0 flex-1 space-y-1.5">
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-sm font-medium">{item.title}</span>
          {commits.length > 0 && (
            <ChangeTypeBadge value={commits[0].changeType} />
          )}
          {critico && <CriticalityBadge value={critico.criticality} />}
          {temDecisao && <Badge variant="outline">Decisão</Badge>}
        </div>

        {item.text && (
          <p className="text-sm leading-relaxed text-muted-foreground">
            {item.text}
          </p>
        )}

        {aberto && item.detail && (
          <p className="border-l-2 pl-3 text-sm leading-relaxed">
            {item.detail}
          </p>
        )}

        <CommitChips commits={commits} />
      </div>
    </li>
  );
}

// as mudancas menores ficam recolhidas, pra resposta grande nao virar um textao
function OutrasMudancas({ resposta }: { resposta: HistoryAnswer }) {
  const [aberto, setAberto] = useState(false);
  const total = resposta.others.length;

  if (total === 0) {
    return null;
  }

  return (
    <div className="space-y-2">
      <Button variant="ghost" size="sm" onClick={() => setAberto(!aberto)}>
        <ChevronDown
          className={cn("transition-transform", aberto && "rotate-180")}
        />
        {aberto
          ? "Mostrar menos"
          : `Mostrar mais ${total} ${total === 1 ? "mudança" : "mudanças"}`}
      </Button>

      {aberto && (
        <ul className="divide-y rounded-lg border bg-card">
          {resposta.others.map((x, i) => (
            <li
              key={i}
              className="flex flex-wrap items-center gap-2 px-4 py-2 text-sm"
            >
              {x.title}
              <CommitChips
                commits={resposta.commits.filter((c) =>
                  x.commitIds.includes(c.commitId),
                )}
              />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function CommitChips({ commits }: { commits: HistoryCommitSource[] }) {
  if (commits.length === 0) {
    return null;
  }

  return (
    <div className="flex flex-wrap gap-1.5">
      {commits.map((x) => (
        <Link
          key={x.commitId}
          to={`/commits/${x.commitId}`}
          className="rounded border px-1.5 py-0.5 font-mono text-xs text-muted-foreground hover:bg-accent hover:text-accent-foreground"
        >
          {x.commitSha.slice(0, 7)}
        </Link>
      ))}
    </div>
  );
}

// como a IA leu a pergunta. Fica recolhido: so abre quem quer conferir se a busca foi a certa
function FiltroEntendido({ filtro }: { filtro: HistoryFilter }) {
  const periodo = describePeriod(
    filtro.from?.slice(0, 10) ?? "",
    filtro.to?.slice(0, 10) ?? "",
  );

  const chips = [
    filtro.subject && `assunto: ${filtro.subject}`,
    filtro.module && `módulo: ${filtro.module}`,
    periodo,
    filtro.releaseTag && `versão: ${filtro.releaseTag}`,
    filtro.changeType && `tipo: ${filtro.changeType}`,
    filtro.minCriticality &&
      `criticidade: ${criticalityLabels[filtro.minCriticality]} ou mais`,
  ].filter((x): x is string => Boolean(x));

  return (
    <div className="flex flex-wrap items-center gap-2 text-sm">
      <span className="text-muted-foreground">Entendi a pergunta assim:</span>
      {chips.length === 0 && <span>todo o histórico, sem filtro</span>}
      {chips.map((x) => (
        <Badge key={x} variant="secondary">
          {x}
        </Badge>
      ))}
    </div>
  );
}

function FonteCommit({ fonte }: { fonte: HistoryCommitSource }) {
  return (
    <li className="space-y-1.5 px-4 py-3">
      <div className="flex flex-wrap items-center gap-2">
        <Link
          to={`/commits/${fonte.commitId}`}
          className="font-mono text-xs text-muted-foreground hover:text-foreground hover:underline"
        >
          {fonte.commitSha.slice(0, 7)}
        </Link>
        <span className="text-xs text-muted-foreground">
          {new Date(fonte.commitTimestamp).toLocaleDateString("pt-BR")}
        </span>
        <ChangeTypeBadge value={fonte.changeType} />
        <CriticalityBadge value={fonte.criticality} />
        {fonte.releaseTag && <ReleaseTagBadge tag={fonte.releaseTag} />}
      </div>

      {fonte.modules.length > 0 && (
        <p className="text-xs font-medium text-primary">
          {fonte.modules.join(", ")}
        </p>
      )}

      <p className="text-sm leading-relaxed">{fonte.summary}</p>
    </li>
  );
}

function FonteDecisao({ decisao }: { decisao: Decision }) {
  return (
    <li className="space-y-1.5 px-4 py-3">
      <div className="flex flex-wrap items-center gap-2">
        <Badge variant="outline">Decisão</Badge>
        <span className="text-xs text-muted-foreground">
          {new Date(decisao.decidedAt).toLocaleDateString("pt-BR")}
        </span>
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

      {decisao.module && (
        <p className="text-xs font-medium text-primary">{decisao.module}</p>
      )}

      <p className="text-sm leading-snug font-medium">{decisao.title}</p>

      {decisao.description && (
        <p className="text-sm leading-relaxed whitespace-pre-line text-muted-foreground">
          {decisao.description}
        </p>
      )}
    </li>
  );
}
