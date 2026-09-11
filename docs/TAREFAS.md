# Backlog

Detalhamento de [PLANO.md](PLANO.md).

**Regra:** nada entra antes de doer. Cache, configuração tipada, tabela de log, abstração —
tudo isso só quando o problema aparecer de verdade. O que está em _(quando doer)_ é ideia
anotada, não tarefa.

---

## Fase 0 — Fundação ✅

- [x] Limpar template, `git init`, `.gitignore`
- [x] Entidades `PushEvent` e `CommitQueue` + enum `CommitStatus`
- [x] `AppDbContext` + SQLite + connection string
- [x] Migration inicial + `Migrate()` no startup

---

## Fase 1 — Receber o webhook

- [ ] **1.1** DTOs do payload de `push` do GitHub (só os campos que a gente usa)
- [ ] **1.2** `POST /api/github/webhook` — lendo o body bruto (precisa disso pro HMAC depois)
- [ ] **1.3** Salvar o `PushEvent` + os commits como `Pending` e responder `202`
- [ ] **1.4** `.http` com um payload de push real pra testar sem depender do GitHub
- [ ] **1.5** Não duplicar commit quando o GitHub reenviar (tratar o índice único)
- [ ] **1.6** Validar a assinatura `X-Hub-Signature-256` → `401` se não bater
- [ ] **1.7** Ignorar branch que não interessa

---

## Fase 2 — Processar em background

- [ ] **2.1** `BackgroundService` que pega o próximo `Pending` e marca `Processing`
- [ ] **2.2** Ao terminar: `Analyzed` ou `Failed` + `ErrorMessage` + datas

_(quando doer)_ retry com backoff · tabela de log de execução · pipeline de steps

---

## Fase 3 — Diff do GitHub

- [ ] **3.1** Client do GitHub autenticado
- [ ] **3.2** Buscar o diff do commit (arquivos alterados + patch)
- [ ] **3.3** Salvar os arquivos alterados

_(quando doer)_ cache de arquivo · rate limit · commit gigante truncado

---

## Fase 4 — Triagem sem IA ⭐

- [ ] **4.1** Descartar por tipo de commit (`chore`, `test`, `ci`, `build`)
- [ ] **4.2** Descartar por caminho de arquivo (testes, `.md`, `.csproj`, CI)
- [ ] **4.3** Marcar como `Skipped` com o motivo registrado
- [ ] **4.4** Importar commits antigos do repo pra ter massa de teste
- [ ] **4.5** Rodar em ~50 commits e conferir à mão se não descartou nada importante

_(quando doer)_ regras em tabela editável · detectar diff só de comentário/whitespace · release notes

---

## Fase 5 — Descobrir o que mudou no código

- [ ] **5.1** Ler os hunks do patch → quais linhas mudaram
- [ ] **5.2** Roslyn: linha alterada → qual método/classe
- [ ] **5.3** Salvar os símbolos alterados do commit

---

## Fase 6 — Ler a documentação do WordPress

- [ ] **6.1** Client do WordPress autenticado
- [ ] **6.2** Listar as páginas de documentação e salvar no banco
- [ ] **6.3** Busca local por termo (título, slug, headings)

_(quando doer)_ sync incremental por hash

---

## Fase 7 — LLM

- [ ] **7.1** `ILlmProvider` + um provider funcionando
- [ ] **7.2** Registrar tokens e custo de cada chamada

_(quando doer)_ mais providers · modelo diferente por tarefa · cache de prompt · budget por commit

---

## Fase 8 — Ferramentas da IA

- [ ] **8.1** `ITool` + loop de tool-calling
- [ ] **8.2** Ferramentas de código: contexto de símbolo, busca
- [ ] **8.3** Ferramentas de doc: buscar, ler
- [ ] **8.4** Limite de chamadas e de tamanho de retorno

---

## Fase 9 — Ligar código ↔ documentação

- [ ] **9.1** Tabela de relação símbolo → página
- [ ] **9.2** Lookup direto: já conheço esse símbolo?
- [ ] **9.3** Se não conheço: candidatos por heurística + LLM confirma
- [ ] **9.4** Salvar a relação descoberta
- [ ] **9.5** Validar: segundo commit no mesmo símbolo resolve sem LLM

---

## Fase 10 — Análise de impacto

- [ ] **10.1** Montar o contexto (diff + símbolos + trechos da doc)
- [ ] **10.2** Prompt com saída estruturada: tem impacto? confiança? quais páginas?
- [ ] **10.3** Salvar o resultado
- [ ] **10.4** Confiança baixa → até 2 rodadas extras buscando contexto

---

## Fase 11 — Gerar a proposta

- [ ] **11.1** Prompt de geração com o conteúdo atual da página
- [ ] **11.2** Regras de estilo: linguagem de processo, nada de classe/método
- [ ] **11.3** Gerar só a seção alterada, não a página inteira
- [ ] **11.4** Revisar 5 propostas reais na mão e ajustar o prompt

---

## Fase 12 — Draft no WordPress

- [ ] **12.1** Criar/atualizar draft (nunca publicar)
- [ ] **12.2** Nota com o commit de origem pro revisor rastrear
- [ ] **12.3** Não duplicar draft ao reprocessar
- [ ] **12.4** Modo dry-run pra testar sem escrever no site

---

## Fase 13 — Validar o MVP

- [ ] **13.1** Rodar num lote de commits reais e medir: descartou certo? achou a página certa? proposta presta?
- [ ] **13.2** Ajustar regras e prompts
- [ ] **13.3** Decidir o que entra na v1

_(quando doer)_ endpoints de consulta · métricas · tela de acompanhamento
