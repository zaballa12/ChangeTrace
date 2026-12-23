# ChangeTrace

> Transforma o histórico de commits de um repositório em conhecimento: cada commit é analisado por IA, vira changelog de release e pode ser consultado em linguagem natural.

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-6-3178C6?logo=typescript&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-pgvector-4169E1?logo=postgresql&logoColor=white)
![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-4-06B6D4?logo=tailwindcss&logoColor=white)
![Licença](https://img.shields.io/badge/licença-MIT-green)

## Sobre o projeto

Mensagem de commit raramente conta o que mudou para quem usa o sistema. O ChangeTrace recebe os pushes do GitHub por webhook, manda uma IA ler o diff **junto com o código do repositório** e grava uma análise estruturada de cada commit: o que mudou, onde aparece, quão crítico é e o que merece atenção na revisão.

Com essas análises guardadas, o resto vem de graça: dashboard do que anda sendo alterado, conteúdo da versão pronto para o cliente e para o time, linha do tempo das decisões de negócio e um "pergunte ao histórico" que responde citando os commits de onde tirou a resposta.

## Funcionalidades

- **Análise de commits por IA**: resumo, tipo de mudança, criticidade, módulos afetados, mudanças para o usuário, pontos de atenção, esforço de revisão e indicadores (mexe em banco, API, configuração, dependências, testes).
- **Contexto do repositório**: a IA mapeia os módulos do projeto uma vez e propõe revisões conforme o código evolui, para as análises falarem a língua do sistema.
- **Conteúdo da versão**: a partir dos commits de uma release, gera o changelog separado por seção (novidades, melhorias, correções, interno) e por público (cliente e time), com exportação em planilha e PDF.
- **Pergunte ao histórico (RAG)**: a IA interpreta a pergunta e devolve filtros; uma busca híbrida corta por esses filtros no SQL e ordena por similaridade de vetor; a resposta sai só do que a busca trouxe, com as fontes.
- **Timeline de decisões**: decisões de negócio registradas pela IA durante a análise ou cadastradas à mão.
- **Dashboard**: visão do período por tipo, criticidade, módulo e autor.
- **Importação do histórico**: traz releases e commits que já existiam antes do repositório ser cadastrado.
- **Vários repositórios**: cada um com branch, token, secret do webhook e modelo de IA próprios.

## Como funciona

```mermaid
flowchart LR
    GH[GitHub] -- webhook push / release --> API[API ASP.NET Core]
    API --> DB[(PostgreSQL + pgvector)]
    DB --> W[Workers em background]
    W -- clone + worktree --> GIT[Cópia local do código]
    W -- prompt + diff --> IA[Claude Code CLI]
    IA -- lê o código --> GIT
    W -- embeddings --> OAI[OpenAI]
    W --> DB
    UI[React + Vite] -- /api --> API
```

1. O GitHub chama `POST /api/github/webhook`. A assinatura `X-Hub-Signature-256` é validada com o secret do repositório, em comparação de tempo fixo.
2. Os commits do push entram numa fila no próprio banco.
3. O `CommitQueueWorker` pega um commit por vez, faz checkout dele num worktree e roda a IA com permissão só de leitura (`Read`, `Grep`, `Glob`).
4. A análise volta como JSON, é gravada, e o `HistoryEmbeddingWorker` gera o vetor dela para a busca por assunto.
5. Quando o conteúdo de uma versão é solicitado, o `ReleaseContentWorker` monta o changelog a partir das análises dos commits dela.

## Tecnologias

| Camada | Stack |
| --- | --- |
| Backend | .NET 9, ASP.NET Core, Entity Framework Core, hosted services |
| Banco | PostgreSQL com pgvector, tabelas em `snake_case` |
| IA | Claude Code CLI para as análises, OpenAI para embeddings |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS 4, shadcn/ui, Recharts, React Router |
| Documentação da API | OpenAPI + Scalar |

## Estrutura

```
ChangeTrace/
├── backend/
│   ├── Api/            controllers, DTOs, filtros e tratamento de erro
│   ├── Domain/         entidades, enums e exceções de negócio
│   ├── Data/           DbContext, migrations e conversores
│   ├── Integrations/   GitHub, Git (clone e worktrees) e IA (providers e prompts)
│   ├── Services/       regras de negócio, um service por assunto
│   └── Workers/        filas processadas em background
└── frontend/
    └── src/
        ├── api/        chamadas à API e tipos
        ├── components/ componentes da aplicação e do shadcn/ui
        ├── context/    repositório atual, alertas e confirmações
        ├── lib/        utilitários
        └── pages/      telas
```

A convenção dos services está em [backend/Services/README.md](backend/Services/README.md).

## Como rodar

### Pré-requisitos

- [.NET SDK 9](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/)
- PostgreSQL com a extensão [pgvector](https://github.com/pgvector/pgvector) instalada
- Git no `PATH`
- [Claude Code CLI](https://code.claude.com/docs) instalado e autenticado

### Configuração

Os segredos ficam fora do repositório, em user secrets:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=changetrace;Username=postgres;Password=SUA_SENHA" --project backend
```

```bash
dotnet user-secrets set "OpenAI:ApiKey" "SUA_CHAVE" --project backend
```

A chave da OpenAI é opcional: sem ela a busca por assunto do "pergunte ao histórico" fica desligada e o resto funciona.

| Chave | Padrão | Para que serve |
| --- | --- | --- |
| `ConnectionStrings:Default` | `localhost:5432`, banco `changetrace` | Conexão com o PostgreSQL |
| `OpenAI:ApiKey` | vazio | Geração dos embeddings |
| `OpenAI:EmbeddingModel` | `text-embedding-3-small` | Modelo dos embeddings |
| `ClaudeCli:Model` | `sonnet` | Modelo usado nas análises |
| `Worker:PollingSeconds` | `10` | Intervalo de leitura das filas |
| `DataProtection:KeysPath` | `%LOCALAPPDATA%\ChangeTrace\keys` | Chaves que cifram os tokens gravados no banco |

### Executando

```bash
npm install --prefix frontend
```

```bash
dotnet run --project backend --launch-profile http
```

O backend cria o banco, aplica as migrations e sobe o Vite junto (SpaProxy).

- Aplicação: http://localhost:5173
- API: http://localhost:5273
- Documentação da API: http://localhost:5273/scalar

### Conectando um repositório

1. Em **Configuração → Repositórios**, cadastre o repositório com um token do GitHub e um secret para o webhook.
2. No GitHub, crie um webhook apontando para `https://SEU_HOST/api/github/webhook`, com content type `application/json`, o mesmo secret e os eventos **push** e **release**.
3. Em **Configuração → Contexto da IA**, rode o mapeamento do repositório.

Rodando local, o GitHub precisa alcançar a sua máquina: use um túnel para expor a porta 5273.

## Decisões técnicas

- **A IA lê o código, não só o diff.** O ChangeTrace mantém um clone bare de cada repositório e usa worktrees separados para a análise de commit e para o mapeamento, então um worker nunca troca os arquivos que o outro está lendo.
- **Fila no próprio banco.** Os workers consomem registros pendentes do PostgreSQL, sem broker para instalar e manter.
- **Segredos cifrados.** Tokens e secrets são gravados com Data Protection, e as chaves ficam fora do banco: um dump sozinho não leva segredo e chave juntos.
- **RAG em duas chamadas fixas.** Interpretar a pergunta e responder são chamadas simples, sem uso de ferramentas, então o fluxo funciona igual com qualquer provider.
- **Provider de IA trocável.** As análises passam por `IAIProvider`, resolvido por repositório. Hoje a implementação é a do Claude Code CLI.

## Próximos passos

- Outros providers de IA (Codex CLI e APIs da Anthropic, OpenAI e Gemini)
- Autenticação e controle de acesso
- Alertas de qualidade de código e de vulnerabilidades

## Licença

Distribuído sob a licença MIT. Veja [LICENSE](LICENSE).
