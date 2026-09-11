# Plano de Implementação — Agente de Manutenção de Documentação

> Detalhamento em subatividades: [TAREFAS.md](TAREFAS.md)

> Regra do plano: cada fase é um incremento **executável e testável isoladamente**.
> Nenhuma fase depende de IA antes da Fase 7. Custo de LLM só aparece depois que
> toda a lógica determinística já estiver funcionando e filtrando ruído.

## Princípios que guiam as decisões

1. **Determinístico primeiro, LLM por último.** Cada fase tenta resolver com regra, cache ou relação já conhecida antes de cogitar chamada de modelo.
2. **Nada é publicado automaticamente.** O destino final é sempre um Draft no WordPress.
3. **Todo passo do pipeline é auditável.** Cada commit processado deixa rastro no SQLite: o que foi decidido, por quê, quanto custou.
4. **Fase só fecha com critério de aceite verificável.** Sem "está pronto" subjetivo.

---

## Fase 0 — Fundação do projeto

**Objetivo:** sair do template e ter estrutura, persistência e configuração prontas.

- Remover `WeatherForecast` / `WeatherForecastController`
- Definir estrutura de pastas (projeto único, camadas por pasta):
  - `Api/` (controllers), `Domain/` (entidades + enums), `Data/` (DbContext, migrations, repos)
  - `Integrations/GitHub`, `Integrations/WordPress`, `Llm/`, `Pipeline/`, `Tools/`
- EF Core + SQLite, `AppDbContext`, migration inicial, criação automática no startup
- Configuração tipada (Options pattern) + `dotnet user-secrets` para tokens
- Logging estruturado (Serilog ou o default com escopos por `commitSha`)
- `git init` + `.gitignore` (importante: `*.db`, secrets locais)
- Endpoint `GET /health`

**Entregável:** app sobe, cria `agente.db`, `/health` responde.
**Critério de aceite:** `dotnet run` → banco criado com as tabelas da Fase 1.

---

## Fase 1 — Recepção do webhook

**Objetivo:** receber push do GitHub e registrar commits como `Pending`, rápido e seguro.

- `POST /api/github/webhook`
- Validação de assinatura HMAC (`X-Hub-Signature-256`) — rejeitar payload não assinado
- Parse do evento `push`: repo, branch, lista de commits (sha, mensagem, autor, timestamp)
- Filtro de branch (só `main`/`master` por config)
- Idempotência: `UNIQUE(repo, sha)` — webhook duplicado não cria registro duplicado
- Persistir e responder `202 Accepted` imediatamente (sem processar nada na request)

**Tabelas:** `Repositories`, `Commits` (Status: Pending | Processing | Skipped | Analyzed | Failed), `WebhookDeliveries` (payload bruto, para replay em dev)

**Entregável:** webhook funcional.
**Critério de aceite:** disparar payload de exemplo pelo arquivo `.http` → linha em `Commits` com `Pending`; reenviar o mesmo → nenhuma duplicata.

---

## Fase 2 — BackgroundService e máquina de estados

**Objetivo:** o esqueleto do pipeline rodando em background, ainda sem lógica de negócio.

- `BackgroundService` com loop de polling (intervalo configurável) + `CancellationToken`
- Claim atômico do próximo `Pending` → `Processing` (evita duplo processamento)
- Máquina de estados explícita com transições registradas
- Retry com backoff exponencial + limite de tentativas → `Failed`
- Tabela `ProcessingRuns` (etapa, início/fim, resultado, erro) — é o log de auditoria do pipeline
- Pipeline como lista ordenada de steps (`IPipelineStep`), para as fases seguintes só plugarem steps

**Entregável:** commit `Pending` é capturado, percorre um pipeline vazio e termina com log de cada etapa.
**Critério de aceite:** 3 commits na fila → processados em ordem, sem concorrência, com `ProcessingRuns` preenchido.

---

## Fase 3 — Cliente GitHub e diff

**Objetivo:** obter o material bruto da análise.

- Cliente GitHub (Octokit ou `HttpClient` próprio — decidir na fase)
- Obter diff do commit: arquivos alterados, status (added/modified/deleted), patch, linhas +/-
- Ler conteúdo de arquivo em um ref específico
- Cache em SQLite por (repo, sha, path) — nunca buscar o mesmo blob duas vezes
- Tratamento de rate limit (`X-RateLimit-Remaining`) e de commits grandes (truncamento do patch)

**Tabelas:** `CommitFiles`, `FileCache`

**Entregável:** ao processar um commit, o diff fica persistido.
**Critério de aceite:** rodar 2x o mesmo commit → segunda execução não faz chamada HTTP (hit de cache visível no log).

---

## Fase 4 — Triagem determinística (sem IA) ⭐

**Objetivo:** matar a maior parte dos commits antes de qualquer custo de LLM. É aqui que o projeto economiza.

- Regras por **tipo de commit** (conventional commits: `chore`, `test`, `ci`, `build`, `style` → skip)
- Regras por **caminho de arquivo** (`*.Tests/`, `.github/`, `*.md`, `*.csproj`, lockfiles, migrations puras)
- Regras por **conteúdo do diff**: alteração só de comentário/whitespace/using, rename puro
- Classificação de saída: `Skip` | `ReleaseNoteOnly` | `Analyze`
- Regras versionadas em tabela de configuração (editáveis sem recompilar)
- Registro do motivo da decisão (auditável: "por que esse commit foi ignorado?")

**Entregável:** relatório de triagem sobre um lote de commits reais do repositório alvo.
**Critério de aceite:** rodar em ~50 commits históricos e revisar manualmente — nenhum commit com impacto funcional pode cair em `Skip` (falso negativo é o erro caro aqui).

---

## Fase 5 — Extração de símbolos com Roslyn

**Objetivo:** transformar "linhas alteradas" em "símbolos alterados".

- Parse do arquivo (versão antes/depois) com Roslyn
- Mapear ranges de linhas do diff → símbolos (`Namespace.Classe.Metodo`)
- Classificar o tipo de mudança: assinatura, corpo, novo membro, remoção
- Heurística de relevância: `public` muda comportamento externo > `private` interno
- Fallback para arquivos não-C# (só o caminho do arquivo como "símbolo")

**Tabelas:** `CommitSymbols` (commitId, fqn, kind, changeType, file)

**Entregável:** lista de símbolos por commit.
**Critério de aceite:** commit que altera um método → símbolo correto identificado, sem listar a classe inteira.

---

## Fase 6 — Índice da documentação (WordPress, leitura)

**Objetivo:** saber o que já existe de documentação, antes de tentar relacionar.

- Cliente WordPress REST (`/wp-json/wp/v2/...`) com Application Password
- Sincronizar páginas/posts da área de documentação: id, slug, título, categoria, resumo, hash do conteúdo
- Cache local de conteúdo + detecção de alteração por hash
- Busca local por texto/termos (sem LLM) sobre título/slug/headings
- Endpoint de re-sincronização manual

**Tabelas:** `DocPages`, `DocContentCache`

**Entregável:** índice completo da documentação atual no SQLite.
**Critério de aceite:** sincronizar e listar as páginas; segunda sincronização não rebaixa nada não alterado.

---

## Fase 7 — Abstração de LLM

**Objetivo:** poder trocar de fornecedor e de modelo por tarefa, com custo medido.

- `ILlmProvider` (chat + tool calling + saída estruturada JSON)
- Implementação inicial: **um** provider (decidir qual) — os outros entram depois, atrás da mesma interface
- Roteamento por perfil de tarefa: `Classification` (modelo barato) / `Impact` / `Generation` (modelo forte)
- Contabilidade de tokens e custo por chamada, por commit e acumulado
- Cache de resposta por hash do prompt (mesmo input → sem nova chamada)
- Limites de proteção: budget máximo por commit, timeout, retry

**Tabelas:** `LlmCalls`, `LlmCache`

**Entregável:** chamada de teste retornando JSON estruturado com custo registrado.
**Critério de aceite:** mesma pergunta 2x → segunda vem do cache, custo zero.

---

## Fase 8 — Ferramentas de alto nível para a IA

**Objetivo:** dar à LLM um conjunto pequeno de ferramentas semânticas, não a API crua.

- Registry de tools com schema JSON, executadas pela aplicação
- Conjunto inicial:
  - `code.get_symbol_context(fqn)` — assinatura + doc + chamadores relevantes
  - `code.search(query)`
  - `docs.search(query)` / `docs.read(pageId)`
  - `context.get_relations(symbols)` / `context.save_relation(...)`
- **Orçamento por execução:** máx. N chamadas de tool, máx. X caracteres devolvidos por tool, truncamento inteligente
- Todas as chamadas de tool registradas (para saber o que a IA pediu e o que custou)

**Entregável:** loop de tool-calling funcionando com budget.
**Critério de aceite:** a IA consegue responder "o que faz o método X" usando as tools, respeitando o limite de chamadas.

---

## Fase 9 — Relações código ↔ documentação

**Objetivo:** o coração do "saber rápido qual doc olhar".

- Lookup determinístico: símbolo → relações já conhecidas (caminho barato, sem LLM)
- Descoberta quando não há relação: candidatos por heurística (nome do módulo, namespace, termos) → LLM confirma
- Gravar relação com `confidence`, origem (heurística / LLM / humano) e data
- Reforço e decaimento: relação confirmada por revisão humana sobe de confiança
- Endpoint para inspecionar e corrigir relações manualmente

**Tabelas:** `SymbolDocRelations`

**Entregável:** dado um símbolo, o sistema devolve as páginas candidatas.
**Critério de aceite:** segundo commit tocando o mesmo símbolo resolve a documentação **sem chamar LLM**.

---

## Fase 10 — Análise de impacto funcional

**Objetivo:** decidir se a mudança importa para suporte/cliente.

- Prompt de impacto: diff resumido + símbolos + trechos das docs candidatas
- Saída estruturada: `{ hasImpact, confidence, affectedPages[], rationale, missingContext[] }`
- Se `confidence < 0.7` → permitir até **2 ciclos** extras de busca de contexto via tools, depois decidir com o que tem
- Se `hasImpact = false` → encerrar e registrar (com motivo)
- Regras de corte: se custo ou ciclos estourarem, marcar para revisão humana em vez de insistir

**Tabelas:** `Analyses`

**Entregável:** decisão de impacto com justificativa e custo por commit.
**Critério de aceite:** em um lote rotulado manualmente, as decisões conferem; casos ambíguos vão para revisão em vez de gerar lixo.

---

## Fase 11 — Geração da proposta de documentação

**Objetivo:** produzir texto útil para suporte e cliente, não descrição de código.

- Prompt de geração com: conteúdo atual da página + mudança + contexto funcional
- Regras de estilo explícitas: linguagem de processo de negócio (recebimento, alocação, separação, expedição), sem nomes de classes ou métodos
- Saída como **alteração localizada** (seção/trecho), não reescrita da página inteira
- Guardrails: proibido inventar comportamento; o que não der para afirmar vira nota `[VERIFICAR]` para o revisor
- Sempre retornar também um resumo "o que mudou e por quê" para o revisor

**Entregável:** proposta em Markdown/HTML pronta para virar draft.
**Critério de aceite:** revisão humana de 5 propostas reais — o texto é aproveitável com edição mínima.

---

## Fase 12 — Escrita do Draft no WordPress

**Objetivo:** fechar o ciclo, sempre com humano no meio.

- Criar/atualizar **draft** (`status=draft`) — nunca publicar, nunca sobrescrever conteúdo publicado
- Página nova → draft novo; página existente → draft de revisão com o conteúdo proposto
- Idempotência: reprocessar o mesmo commit não gera drafts duplicados
- Nota interna com commit de origem e link, para o revisor rastrear
- Registrar no SQLite o draft criado e seu status

**Tabelas:** `DocDrafts`

**Entregável:** fluxo ponta a ponta: commit → draft no WordPress.
**Critério de aceite:** commit real gera draft correto; nada publicado sem ação humana.

---

## Fase 13 — Observabilidade e painel mínimo

- Endpoints de consulta: commits processados, decisões, relações, custo por período
- Métricas: % triado sem LLM, custo médio por commit, taxa de impacto, drafts gerados e aceitos
- Reprocessamento manual de um commit (`POST /api/commits/{sha}/reprocess`)
- Página HTML simples de acompanhamento (opcional, mas ajuda muito na validação)

---

## Fase 14 — Validação do MVP

- Selecionar um lote de commits reais representativos e rotular manualmente
- Medir: falsos negativos na triagem (crítico), falsos positivos (caro), qualidade das propostas, custo por commit
- Ajustar regras, prompts e thresholds com base nos números
- Decidir o que vira v1: mais providers, mais repositórios, release notes automáticas

---

## Trilhas paralelas (encaixam quando fizer sentido)

- **Release notes** (saída da triagem `ReleaseNoteOnly`): agrupar commits sem impacto em doc mas relevantes para changelog — de preferência sem LLM
- **Providers adicionais** (OpenAI / Gemini) depois que o primeiro estiver estável
- **Feedback do revisor**: draft aceito ou rejeitado realimentando a confiança das relações e os thresholds

---

## Decisões em aberto (responder antes das fases indicadas)

| # | Questão | Bloqueia |
|---|---------|----------|
| 1 | Qual repositório GitHub será a fonte (privado? monorepo? C# apenas?) | Fase 3 |
| 2 | Acesso ao WordPress: Application Password disponível? docs são `pages` ou `posts`? qual categoria/estrutura? | Fase 6 |
| 3 | Qual provider de LLM começa (chave já disponível)? | Fase 7 |
| 4 | Em dev, o webhook vem de túnel (ngrok / dev tunnel) ou vamos reexecutar payloads salvos? | Fase 1 |
| 5 | Um repositório só no MVP ou multi-repo desde o início? | Fase 0 (modelagem) |
