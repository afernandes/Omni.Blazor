# Lotes 63 a 69 · Prévias, desempenho e preparação da versão

O [resumo do lote 69](evidencias/evolucao/resumo-69.json) e a [matriz por componente](evidencias/evolucao/playground-69.json) são as referências do workflow visual. Das 219 entradas, 68 têm prévia direta e 151 permitem abrir a demonstração sob demanda. Há 37 exemplos com Razor e C# compilados. A verificação compara 1.303 membros da API com a interface renderizada. Os 832 controles automáticos representam campos simples. Os demais 471 membros podem ter edição especializada ou exigir código. A presença de um campo não comprova todas as combinações de comportamento.

## 63 a 65 · Novas prévias

| Grupo | Componentes | Como conferir |
| --- | --- | --- |
| Entrada e seleção | Password, PasswordStrength, TagInput, SegmentedControl | Use uma senha fictícia. Revele, oculte e restaure. Observe as regras de força. Adicione e remova um marcador e troque o período. |
| Navegação e layout | Breadcrumb, PaneHeader, Bento | Confira os destinos, edite o título e reduza a grade para uma coluna. |
| Dados | Kanban, Gantt, Virtualize | Filtre os cartões por “Emitir”, altere a escala do cronograma e role a lista até o produto 1.000. |

O campo de senha nos parâmetros permanece mascarado. O valor informado serve à prévia local e o trecho usa uma referência a uma variável. A restauração e a troca de componente descartam o valor. Use exclusivamente dados fictícios.

## 66 e 67 · Coleções, eventos e acessibilidade

TagInput aceita de uma a 12 sugestões de até 40 caracteres, separadas por ponto e vírgula. A edição elimina duplicatas sem diferenciar maiúsculas e minúsculas. Entradas inválidas preservam a última coleção aceita. Virtualize permite escolher 100, 500 ou 1.000 produtos. TagInput, SegmentedControl, Kanban e Gantt têm histórico dos cinco últimos eventos.

As sugestões expõem a opção destacada por `aria-activedescendant`. O foco fica no campo durante a navegação. Escape e perda de foco removem a referência. O workflow inspeciona a prévia inicial e os oito [estados dinâmicos](evidencias/evolucao/resumo-69.json) com axe. As 134 rotas não apresentaram violações confirmadas. As 21 rotas inconclusivas permanecem identificadas para avaliação humana. A revisão complementar mediu 66 elementos nos dois temas e verificou o vínculo das células da grade. O Scheduler continuou sem alvo identificado pelo axe.

O ensaio de [zoom nativo](evidencias/evolucao/zoom-69.json) verifica a largura do documento em 17 componentes a 200% e 400%. As 34 combinações passaram. A auditoria de 44 rotas com toque emulado e cores forçadas cobre os layouts estreitos. Esses testes não validam anúncios em leitores de tela reais ou uso em dispositivos físicos.

## 68 · Medições em WebAssembly

O [perfil local](evidencias/evolucao/perfil-68.json) exclui um ciclo de aquecimento e mede 30 ciclos em Chromium. Cada troca parte da seleção do componente, aguarda um elemento da nova prévia e dois quadros de renderização do navegador. O tempo inclui automação e espera. O protocolo do Chromium mede separadamente o trabalho de layout, estilos e scripts do ciclo completo.

| Prévia | Mediana | P95 |
| --- | ---: | ---: |
| Gantt | 56,57 ms | 81,00 ms |
| Kanban | 50,04 ms | 66,28 ms |
| Virtualize | 82,97 ms | 84,72 ms |
| TagInput | 49,54 ms | 52,49 ms |

Entre as medianas das cinco primeiras e das cinco últimas observações, a quantidade de documentos, nós e ouvintes permaneceu estável. O heap JavaScript cresceu 295.068 bytes e a memória gerenciada observada cresceu 228.976 bytes. O contador aproximado de alocações gerenciadas avançou em dois blocos. A média de 282.994 bytes por ciclo é uma estimativa. Sem avanço mensurável o relatório usa `null`. As leituras não provam retenção permanente nem ausência de vazamento.

O CI conserva amostras e percentis. Falha se faltarem dados de renderização ou se o contador acumulado retroceder. Os limites existentes de navegação continuam separados. Estes tempos locais servem de referência inicial.

## 69 · Critérios para a próxima versão

1. Conferir o commit candidato e os resultados do CI no mesmo commit. Revisar mudanças na matriz e cada nova combinação de rota e regra inconclusiva.
2. Conferir os anúncios do TagInput ao navegar, confirmar e fechar sugestões. Repetir o [protocolo manual do lote 50](48-54-acessibilidade-playground.md) para leitores de tela e dispositivo de toque. Registrar navegador, tecnologia assistiva, versão, comportamento e evidência.
3. Executar o workflow Release em modo de ensaio com `dry_run` habilitado antes da publicação. Conferir vulnerabilidades, manifesto, recursos localizados, contratos, consumidores, versão e conteúdo dos pacotes.
4. Para a versão aprovada, conferir a correspondência entre tag, versão interna do pacote e nome do arquivo. O verificador rejeita entradas duplicadas, conteúdo corrompido e ausência da DLL, do CSS ou dos módulos de entrada e sobreposição.

### Regressões locais

Passaram 2.692 testes da biblioteca e 30 cenários do Playground no Server com Chromium. Os mesmos 30 cenários passaram em Chromium, WebKit e Firefox no WebAssembly publicado. A primeira rodada do Firefox excedeu o limite de espera pelo foco inicial em um cenário. A repetição isolada passou sem mudança de timeout. A causa da falha inicial não foi confirmada. As 12 comparações visuais ficaram dentro das tolerâncias do repositório.

### Ensaio local

O commit `906ea55` gerou oito pacotes com a versão de desenvolvimento `0.12.1-alpha.0.31`. Projetos isolados consumiram os pacotes de localização, Server e WebAssembly. O ensaio também verificou o comando MCP e sua versão. O manifesto regenerado permaneceu equivalente.

A comparação com `v0.12.0` encontrou 166 adições, nenhuma remoção e uma mudança de token. O token `--omni-fg-soft` mudou a luminosidade de 0,62 para 0,52 e de 0,56 para 0,68 nos dois temas. Essa alteração de contraste antecede estes lotes e entrou no [PR 112](https://github.com/afernandes/Omni.Blazor/pull/112). Aplicações que personalizam a paleta devem conferir os textos secundários. Os comparadores de API executados e o consumidor compilado contra a versão anterior passaram.

A versão local não foi publicada. A homologação manual e a execução do fluxo de release no commit final permanecem em aberto.
