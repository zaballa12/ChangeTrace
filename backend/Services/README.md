# Como os services são organizados

## 1. Um service por assunto
Cada assunto tem o seu service, e ele é a "RN" daquele assunto: `CommitService` cuida de commits, `ReleaseContentService` do conteúdo da versão, `RepositoryContextService` do contexto do repositório.

## 2. Os métodos principais orquestram os privados
O principal não fala com o banco direto: ele chama, na ordem certa, métodos privados pequenos que fazem cada coisa. Dentro do service existem esses dois tipos de método:

- **Principais**: os que a tela ou outra classe chama.
- **Pequenos**: cada um faz uma coisa no banco e tem um nome que diz o quê (`Buscar...`, `Listar...`, `Contar...`, `Deletar...`).

O principal só chama os pequenos:

```
GerarConteudo(id)
    versao  = BuscarVersao(id)        ← pequeno, fala com o banco
    commits = ListarCommits(versao)   ← pequeno, fala com o banco
    ... regra de montar o conteúdo ...
    DeletarItensAntigos(versao)       ← pequeno, fala com o banco
```

Os pequenos são **privados** (só o próprio service usa). Viram **públicos** quando outra classe precisa chamar, como um worker.

Só vale a pena separar quando a consulta tem algum tamanho, tem regra junto ou se repete. Consulta simples, de uma ou duas linhas, fica no próprio método: método que só chama outro método deixa o código picotado.

Nos nomes, métodos que fazem a mesma ação usam o mesmo verbo: `Create`, `Update`, `Delete`, `Find`, `List`. A variação vai depois do verbo. Ex.: `CreateAsync` (pela tela) e `CreateFromCommitAsync` (pela análise do commit), no `DecisionService`. E ficam próximos no arquivo e na interface, um embaixo do outro. Use `Delete`, não `Remove`.

## 3. Consultas de lista
- **A tela, com filtros que o usuário combina** (data, criticidade, módulo...): um método só, que recebe um objeto com os filtros. Ex.: `CommitService.ListAsync(ListCommitsRequest)`.
- **Outra classe que precisa de uma lista fixa**: um método com nome próprio, que recebe só o que precisa. Ex.: `CommitService.ListAnalysesSinceAsync(repositorio, desde, limite)`, usado pela revisão do contexto.

Não use a consulta da tela pra outra coisa, porque aí o retorno da tela muda por causa de quem não é a tela.

## 4. Cada assunto grava pelo próprio service
Uma classe não grava no assunto de outra direto: chama o service dele. Ex.: o mapeamento e a revisão do contexto gravam pelo `RepositoryContextService`, que confere as regras.
