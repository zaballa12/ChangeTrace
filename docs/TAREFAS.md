# Backlog de Subatividades

Detalhamento de [PLANO.md](PLANO.md). Convenções:

- Cada subatividade é pequena o bastante para virar **um commit**.
- Marcar `[x]` ao concluir. Fase só fecha quando o critério de aceite do PLANO passa.
- Subatividade marcada com 🔍 é ponto de decisão técnica — decidir na hora, não antes.

---

## Fase 0 — Fundação

- [ ] **0.1** Remover `WeatherForecast.cs` e `WeatherForecastController.cs`; limpar `.http`
- [ ] **0.2** `git init` + `.gitignore` (`bin/`, `obj/`, `.vs/`, `*.db`, `*.db-shm`, `*.db-wal`, `appsettings.*.Local.json`)
- [ ] **0.3** Criar estrutura de pastas e namespaces: `Api/`, `Domain/`, `Data/`, `Integrations/GitHub/`, `Integrations/WordPress/`, `Llm/`, `Pipeline/`, `Tools/`
- [ ] **0.4** Adicionar pacotes: `Microsoft.EntityFrameworkCore.Sqlite`, `.Design`; 🔍 decidir Serilog vs logging padrão
- [ ] **0.5** `AppDbContext` + connection string configurável (arquivo `.db` em pasta `data/`)
- [ ] **0.6** Migration inicial + `Database.Migrate()` no startup
- [ ] **0.7** Options tipadas: `GitHubOptions`, `WordPressOptions`, `LlmOptions`, `PipelineOptions` + `ValidateOnStart`
- [ ] **0.8** `dotnet user-secrets init` + placeholders (sem segredo real) no `appsettings.json`
- [ ] **0.9** Logging estruturado + escopo com `commitSha` / `deliveryId`
- [ ] **0.10** `GET /health` com checagem de acesso ao banco
- [ ] **0.11** `README.md` curto: como rodar, onde ficam os secrets

---

## Fase 1 — Recepção do webhook

- [ ] **1.1** Entidades `Repository`, `Commit`, `WebhookDelivery` + enum `CommitStatus` + migration
- [ ] **1.2** DTOs do payload `push` do GitHub (só os campos usados)
- [ ] **1.3** `POST /api/github/webhook` lendo o **body bruto** (necessário para o HMAC)
- [ ] **1.4** Validação `X-Hub-Signature-256` com comparação time-constant → `401` se inválida
- [ ] **1.5** Tratar `X-GitHub-Event`: `ping` → `204`; eventos não suportados → `204` sem erro
- [ ] **1.6** Persistir `WebhookDelivery` com o payload bruto (permite replay em dev)
- [ ] **1.7** Filtro de branch e de repositório permitido (por configuração)
- [ ] **1.8** Inserção idempotente dos commits: índice único `(RepositoryId, Sha)`
- [ ] **1.9** Responder `202 Accepted` sem processar nada na request; medir o tempo no log
- [ ] **1.10** `.http` com cenários: push válido, push duplicado, assinatura inválida, ping
- [ ] **1.11** Testes dos 4 cenários acima

---

## Fase 2 — BackgroundService e máquina de estados

- [ ] **2.1** Tabela `ProcessingRuns` (commitId, step, início, fim, resultado, erro) + migration
- [ ] **2.2** `CommitProcessorService : BackgroundService` com intervalo configurável e shutdown limpo
- [ ] **2.3** Claim atômico do próximo `Pending` → `Processing` (transação; SQLite não tem `SKIP LOCKED`)
- [ ] **2.4** Scope de DI por commit (`IServiceScopeFactory`)
- [ ] **2.5** `IPipelineStep` + `PipelineRunner` (ordem, short-circuit, resultado por step)
- [ ] **2.6** `PipelineContext` (commit, arquivos, símbolos, decisões, custo acumulado)
- [ ] **2.7** Gravar cada execução de step em `ProcessingRuns`
- [ ] **2.8** Retry com backoff + `AttemptCount` + transição para `Failed` no limite
- [ ] **2.9** Endpoint de dev: enfileirar/reprocessar commit manualmente
- [ ] **2.10** Step fake (`NoOpStep`) para validar o fluxo ponta a ponta

---

## Fase 3 — Cliente GitHub e diff

- [ ] **3.1** 🔍 Octokit vs `HttpClient` próprio; registrar client autenticado (PAT)
- [ ] **3.2** Resiliência: timeout, retry, leitura de `X-RateLimit-Remaining` com espera
- [ ] **3.3** `GetCommitDiffAsync` — arquivos, status, patch, linhas +/-
- [ ] **3.4** Entidade `CommitFile` + migration + persistência do diff
- [ ] **3.5** `GetFileContentAsync(path, ref)`
- [ ] **3.6** `FileCache` por `(repo, sha, path)` com hash do conteúdo
- [ ] **3.7** Política para commits grandes: limite de arquivos/tamanho de patch + flag `Truncated`
- [ ] **3.8** Casos de borda: merge commit, commit sem arquivos, arquivo binário, arquivo removido
- [ ] **3.9** `GitHubDiffStep` no pipeline
- [ ] **3.10** Validação manual com sha real: 1ª vez busca, 2ª vez usa cache

---

## Fase 4 — Triagem determinística ⭐

- [ ] **4.1** Modelo de regra (`Tipo`, `Padrão`, `Ação`, `Prioridade`, `Ativa`) + tabela `TriageRules` + seed inicial
- [ ] **4.2** Parser de conventional commit: tipo, escopo, `!` de breaking change
- [ ] **4.3** Regras por caminho de arquivo (glob)
- [ ] **4.4** Análise do patch: detectar mudança só de comentário / whitespace / `using` / rename puro
- [ ] **4.5** Motor de avaliação (prioridade, primeira regra que casa, default = `Analyze`)
- [ ] **4.6** Persistir `TriageDecision` + motivo + qual regra decidiu
- [ ] **4.7** `TriageStep` com short-circuit (`Skip` encerra o pipeline)
- [ ] **4.8** Rota `ReleaseNoteOnly`: marcar e encerrar (o agrupamento vem na trilha paralela)
- [ ] **4.9** Backfill: importar N commits históricos do repositório sem depender de webhook
- [ ] **4.10** Relatório de triagem (endpoint ou CSV) com commit, decisão, motivo
- [ ] **4.11** Rodada de calibração em ~50 commits reais + ajuste das regras

---

## Fase 5 — Extração de símbolos com Roslyn

- [ ] **5.1** Adicionar `Microsoft.CodeAnalysis.CSharp`
- [ ] **5.2** Parser de hunks do patch → ranges de linha (versão antiga e nova)
- [ ] **5.3** Varredura sintática do arquivo → spans dos membros (FQN, tipo, modificadores)
- [ ] **5.4** Interseção ranges × membros → símbolos alterados
- [ ] **5.5** Classificar `ChangeType` comparando antes × depois (assinatura, corpo, adição, remoção)
- [ ] **5.6** Score de relevância (visibilidade + tipo do membro)
- [ ] **5.7** Fallback para arquivos não-C# (o caminho do arquivo vira o "símbolo")
- [ ] **5.8** Entidade `CommitSymbol` + migration + `SymbolExtractionStep`
- [ ] **5.9** Testes com arquivos de exemplo (método alterado, classe nova, só comentário)

---

## Fase 6 — Índice da documentação (WordPress)

- [ ] **6.1** Cliente WordPress REST com Application Password (Basic) + base URL configurável
- [ ] **6.2** Listagem paginada de `pages`/`posts` + filtro por categoria 🔍 confirmar estrutura real do site
- [ ] **6.3** Entidades `DocPage` e `DocContentCache` + migration
- [ ] **6.4** Normalização: HTML → texto limpo + extração de headings (H2/H3)
- [ ] **6.5** Hash de conteúdo + sync incremental (`modified_after`)
- [ ] **6.6** Busca local por termos sobre título, slug e headings (sem LLM)
- [ ] **6.7** `POST /api/docs/sync` + consulta do status da última sincronização
- [ ] **6.8** Sync inicial completo contra o site real e conferência do inventário

---

## Fase 7 — Abstração de LLM

- [ ] **7.1** Contratos: `LlmRequest` / `LlmResponse`, mensagens, definição de tools, saída estruturada, `Usage`
- [ ] **7.2** `ILlmProvider` + resolução por nome (factory/keyed services)
- [ ] **7.3** Implementar o primeiro provider 🔍 definir qual
- [ ] **7.4** `ILlmRouter`: perfil de tarefa (`Classification` / `Impact` / `Generation`) → modelo, via config
- [ ] **7.5** Tabela de preço por modelo + cálculo de custo da chamada
- [ ] **7.6** Tabela `LlmCalls` (hash do prompt, modelo, tokens, custo, latência, sucesso)
- [ ] **7.7** `LlmCache` por `hash(prompt + modelo + parâmetros)`
- [ ] **7.8** Budget por commit: acumular custo no `PipelineContext` e abortar ao estourar
- [ ] **7.9** Resiliência: timeout, retry, tratamento de rate limit e de resposta fora do schema
- [ ] **7.10** Endpoint de dev `/api/llm/ping` para validar credencial e custo

---

## Fase 8 — Ferramentas de alto nível para a IA

- [ ] **8.1** `ITool` (nome, descrição, schema JSON, `ExecuteAsync`) + registry
- [ ] **8.2** Conversão do schema para o formato de tools do provider
- [ ] **8.3** Loop de tool-calling com limite de iterações
- [ ] **8.4** `ToolBudget`: máximo de chamadas, máximo de caracteres por retorno, truncamento inteligente
- [ ] **8.5** `code.get_symbol_context(fqn)` — assinatura, doc comment, contexto mínimo
- [ ] **8.6** `code.search(query)`
- [ ] **8.7** `docs.search(query)` e `docs.read(pageId)`
- [ ] **8.8** `context.get_relations(symbols)` e `context.save_relation(...)`
- [ ] **8.9** Log de `ToolCalls` (quem pediu o quê, tamanho do retorno)
- [ ] **8.10** Teste com pergunta que exija 2–3 tools, respeitando o budget

---

## Fase 9 — Relações código ↔ documentação

- [ ] **9.1** Entidade `SymbolDocRelation` (símbolo, pageId, confidence, origem, criado/confirmado em, hits) + migration
- [ ] **9.2** Lookup determinístico: FQN exato e por prefixo de namespace/módulo
- [ ] **9.3** Geração de candidatos por heurística (termos do símbolo × índice de docs da Fase 6)
- [ ] **9.4** Prompt de descoberta: símbolo + candidatos resumidos → relação + confiança
- [ ] **9.5** Persistir relações descobertas evitando duplicatas
- [ ] **9.6** Reforço por uso e confirmação humana; marcar relação obsoleta quando a página some
- [ ] **9.7** Endpoints de curadoria manual (listar, criar, remover relação)
- [ ] **9.8** `ResolveDocsStep`: determinístico → heurística → LLM (nessa ordem, parando no primeiro sucesso)
- [ ] **9.9** Validar: segundo commit no mesmo símbolo resolve **sem** chamar LLM

---

## Fase 10 — Análise de impacto funcional

- [ ] **10.1** Montador de contexto com orçamento de tamanho (resumo do diff + símbolos + trechos de doc)
- [ ] **10.2** Schema da saída estruturada: `hasImpact`, `confidence`, `affectedPages`, `rationale`, `missingContext`
- [ ] **10.3** Prompt de impacto: system prompt do domínio + exemplos do negócio (recebimento, separação, expedição...)
- [ ] **10.4** Entidade `Analysis` + migration
- [ ] **10.5** Ciclos extras quando `confidence < 0.7` — máximo 2, usando tools
- [ ] **10.6** Encerrar e registrar quando `hasImpact = false`
- [ ] **10.7** Estado `NeedsHumanReview` quando estourar budget ou ciclos
- [ ] **10.8** Medir contra o lote rotulado e ajustar o threshold

---

## Fase 11 — Geração da proposta

- [ ] **11.1** Guia de estilo versionado no repo (`docs/GUIA-ESTILO.md`): voz, público, vocabulário do domínio
- [ ] **11.2** Prompt de geração + formato de saída (seções alteradas, não a página inteira)
- [ ] **11.3** Localizar a seção alvo dentro da página (por heading) e gerar só a substituição
- [ ] **11.4** Guardrails: nota `[VERIFICAR]`, proibição de nomes de classe/método, checagem automática pós-geração
- [ ] **11.5** Resumo "o que mudou e por quê" para o revisor
- [ ] **11.6** Entidade `DocProposal` + migration
- [ ] **11.7** Endpoint de preview da proposta antes de virar draft
- [ ] **11.8** Revisão humana de 5 propostas reais + ajuste do prompt

---

## Fase 12 — Draft no WordPress

- [ ] **12.1** Escrita autenticada com `status=draft`
- [ ] **12.2** 🔍 Definir o comportamento para página já publicada (draft de revisão vs página espelho) — testar na API antes de decidir
- [ ] **12.3** Página nova: criar draft com categoria e slug corretos
- [ ] **12.4** Conversão da proposta para o formato do site (HTML ou blocos Gutenberg)
- [ ] **12.5** Nota de rastreabilidade no draft (commit, data, link do GitHub)
- [ ] **12.6** Idempotência: `DocDrafts` com chave `(commitId, pageId)`
- [ ] **12.7** Modo dry-run (gera tudo, não escreve no WP)
- [ ] **12.8** Teste ponta a ponta em ambiente de homologação

---

## Fase 13 — Observabilidade

- [ ] **13.1** Endpoints de consulta: commits, decisões, análises, relações, custos
- [ ] **13.2** Métricas agregadas: % triado sem LLM, custo médio por commit, taxa de impacto, drafts gerados
- [ ] **13.3** `POST /api/commits/{sha}/reprocess`
- [ ] **13.4** Página HTML simples de acompanhamento
- [ ] **13.5** Health estendido (GitHub, WordPress, provider de LLM)

---

## Fase 14 — Validação do MVP

- [ ] **14.1** Selecionar o lote de commits representativos
- [ ] **14.2** Rotular manualmente (tem impacto? qual página?)
- [ ] **14.3** Rodar o pipeline completo e coletar as métricas
- [ ] **14.4** Ajustar regras de triagem, prompts e thresholds
- [ ] **14.5** Relatório final + definição do escopo da v1
