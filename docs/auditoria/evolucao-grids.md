# Evolução das grades após a versão 0.13.0

Comparação local de 20/12/2026 com a [auditoria de referência](comparativo-grids-radzen.md). Os oito lotes preservam o modo de seleção simples, a recuperação opcional de rascunhos e a pausa do Playground.

A [segunda rodada de validação](grades-provedor-e-interacoes.md) amplia esta entrega com PostgreSQL, exportação, medidas em rem e movimentação de dimensões. Os resultados abaixo descrevem a primeira rodada.

## O que muda para a aplicação

1. **Filtros de coluna.** O editor respeita `FilterType` e `FilterOperators`. A igualdade numérica de 1 sobre 1, 10, 21 e 2 retorna só 1. Números usam decimal, datas usam o dia de calendário e booleanos preservam falso. Um intervalo só entra na consulta com ambos os limites. Para listas, use `FilterSelectOptions` ou `FilterOptionsProvider`. Na segunda opção, informe `ParseFilterKey` para restaurar chaves externas de tipo diferente de string.
2. **Atualização remota.** Uma renderização do pai com os mesmos dados da consulta preserva a carga em andamento. Para critérios externos capturados pelo mesmo delegado, incremente `QueryVersion` ou chame `RefreshAsync()`. Mantenha uma referência estável ao provedor. No ensaio, cinco mudanças de estilo passaram de cinco consultas adicionais para zero.
3. **Grupos remotos.** `GridState.GroupBy` e `GroupLevels` levam a ordem e os intervalos de data também ao CSV. A paginação continua por linhas. Envie `Items` planos na ordem da página, `TotalCount` do resultado filtrado e, opcionalmente, `Groups` com as mesmas linhas. Para grupos divididos entre páginas, repita a chave, a contagem integral em `GroupResult.TotalCount` e os agregados por propriedade. A grade respeita a árvore da página sem paginá-la novamente. Sem árvore, mantém o agrupamento da página. O CSV exporta linhas, sem duplicar cabeçalhos e totais de grupo. A rolagem remota contínua continua restrita a linhas planas.
4. **Seleção.** A ação coletiva atua na janela remota carregada ou na página atual. Alterações externas no mesmo conjunto de itens são lidas a cada renderização. Com 18 linhas montadas e 0, 100, 1.000 e 10.000 selecionados fora da janela, as chamadas de chave passaram respectivamente de 36, 3.836, 38.036 e 380.036 para 36, 155, 1.055 e 10.055.
5. **Colunas virtuais.** Percentuais são relativos à janela de rolagem. Colunas com editor ativo permanecem montadas. Se toda coluna tiver editor, todas poderão permanecer no DOM. Unidades sem resolução em pixels, como `rem`, mantêm a tabela completa.
6. **Layout.** `AllowColumnReorder` oferece botões no menu e arraste do cabeçalho. `MinResizeWidth` e `MaxResizeWidth` limitam a largura ao concluir o gesto. `PageSizeOptions` mostra o seletor e `PersistPaging` inclui página e tamanho no estado. A página restaurada é limitada ao resultado. A coluna oferece `HeaderTemplate`, `FilterTemplate` complementar, `FooterTemplate` e `GroupFooterTemplate` para agregados, além de seletores locais independentes para filtro e ordenação.
7. **Consulta e arquivo.** Passe a consulta de `OmniDataFilter` como `AdvancedFilter` com seu `FilterSchema`. A combinação com filtros das colunas usa E. O provedor deve aplicar a consulta recebida antes da paginação. No pacote opcional Spreadsheet, importe `Omni.Blazor.Spreadsheet` e use `await grid.ExportXlsxAsync(stream, token)`. O XLSX materializa até 100 mil células, incluindo cabeçalho, e respeita o limite de linhas da grade. Exceder o limite gera erro antes da escrita. Use o CSV em fluxo para volumes maiores. O arquivo usa valores da propriedade e preserva strings literais, sem transferir templates HTML.
8. **Seletor e tabela dinâmica.** No `OmniEntityPicker`, use `Multiple`, `@bind-SelectedKeys` e `ResolveItems` para resolução remota em lote. A seleção é imediata e chaves sem registro resolvido permanecem visíveis como chaves. No `OmniPivotGrid`, `AllowConfiguration` permite ocultar campos, buscar dimensões e ordenar linhas por uma medida. Para agregação remota, use títulos estáveis e distintos e interprete `PivotAggregateRequest.Configuration` no provedor, respeitando os limites existentes.

## Medições

[Saída do ensaio](evidencias/grid-evolucao.txt) e [dados por navegador](evidencias/grid-navegadores.csv). As medições com bUnit usam quatro linhas, colunas de 100 px e, no cenário misto, uma coluna de 10%. A coluna em edição no ensaio de alocações não contém template. O cenário de navegador usa um editor real.

| Operação | Colunas | Células antes → depois | Bytes alocados antes → depois |
| --- | ---: | ---: | ---: |
| Entrar em edição | 100 | 100 → 13 | 1.482.960 → 329.056 |
| Montar larguras mistas | 100 | 100 → 13 | 1.729.032 → 670.832 |
| Entrar em edição | 500 | 500 → 13 | 7.680.336 → 371.240 |
| Montar larguras mistas | 500 | 500 → 13 | 8.582.128 → 1.463.248 |

O [ensaio de alocações](evidencias/grid-alocacoes.cs) usa a mediana de cinco amostras após um aquecimento e `GC.GetTotalAllocatedBytes(true)` do processo inteiro, incluindo bUnit. Para reproduzir, copie cada programa e o global.json da raiz para uma pasta vazia separada. Execute `dotnet run --file grid-alocacoes.cs -c Release` primeiro com o pacote publicado e depois trocando a diretiva de pacote Omni por `#:project` com o caminho absoluto do projeto da biblioteca. No [ensaio funcional](evidencias/grid-evolucao.cs), ajuste a mesma diretiva para a cópia isolada. O filtro numérico usa o callback decimal na versão nova. O [programa original](evidencias/grid-omni-radzen-0130.cs) usava o input textual.

## Validação visual e funcional

No Showcase, abra `/showcase/datagrid` e procure Projeção por período. O ensaio Playwright percorreu Chromium, Firefox e WebKit nos hosts Server e WebAssembly, com 100 e 500 colunas em 1.366 px, 768 px com RTL e zoom CSS de 125%, e 320 px. Nos 36 cenários, a primeira linha manteve de 5 a 13 células de dados ao chegar ao fim, conservou o texto ao voltar e descartou a alteração ao cancelar. Em cada ambiente, a etapa seguinte salvou a referência e filtrou o código 1. Também foram exercitados `/showcase/entity-picker` e `/showcase/pivot` com dados de demonstração.

A coluna ms no CSV mede do deslocamento até localizar o cabeçalho final e aguardar dois quadros de animação. Uma amostra por combinação inclui comunicação com o navegador e carga da máquina. Não há série histórica equivalente de latência da versão publicada. O teste permanente `GridWindowBrowserTests.Scroll_MixedWidths_PreservesDraftUntilCancelOrSave` cobre três combinações por execução, com host e navegador configuráveis. Para a tabela dinâmica é importante aguardar o foco inicial da navegação antes de digitar.

Os testes validam provedores simulados e páginas de demonstração. O desempenho de consultas reais em EF Core ou PostgreSQL, a compatibilidade com leitores de tela e o consumo de memória do XLSX no limite exigem ensaios próprios.

## Lotes 9 a 16 — configuração, edição e relatórios

| Lote | Como usar | Comportamento verificado |
|---|---|---|
| 9 | Ative `AllowColumnMenu` no DataGrid. Abra o botão do cabeçalho ou use o menu de contexto. | Ordenação explícita, fixação nos dois lados e ações de filtro, agrupamento e visibilidade conforme as permissões da coluna. |
| 10 | Combine `AllowColumnFilter`, `Filterable` e `DistinctFilter`. Permita `Equals`. | O filtro pesquisável reúne chaves não nulas. Dentro da coluna vale qualquer uma das chaves. Entre colunas valem todas as condições. Limpar remove o filtro. |
| 11 | Configure `ValidateCell` em conjunto com `AllowBatchEditing`, `ValidatePaste` e `CellsPasted`. | `PendingCells` expõe uma cópia das alterações. `GetCellError` recebe índices iniciados em zero. Desfazer, refazer e confirmar revalidam as células. Um erro mantém o lote para correção. |
| 12 | Forneça `PersistKey`, nomes de propriedades estáveis e `ViewNames`. | A aplicação define os nomes. O usuário salva, aplica e exclui layouts com esses nomes no navegador. A personalização automática atual continua separada. |
| 13 | Combine `AllowSelectAllResults`, `AllowMultiSelection`, `DataProvider` e `KeySelector`. | `ResultSelectionChanged` entrega a consulta e as chaves excluídas. A caixa do cabeçalho continua limitada à página ou janela. |
| 14 | No pacote Spreadsheet use `ExportFormattedXlsxAsync(stream, new GridXlsxOptions { GroupColumn = 0, SumColumns = [1] })`. | Os índices seguem a ordem exportada, a partir de zero. O relatório agrupa por uma coluna e soma valores numéricos em decimal. O XLSX simples segue disponível. |
| 15 | Atribua `ResponsivePriority` às colunas dispensáveis. | Os maiores números saem primeiro. Sem prioridade a coluna permanece. A largura disponível não altera a visibilidade salva nem a exportação. |
| 16 | Habilite `AllowConfiguration` no PivotGrid. | O painel apresenta os eixos e as medidas. É possível mover dimensões entre linhas e colunas por arraste ou pelos botões. A última linha e a última medida são protegidas. |

### Integração e limites

- Para filtros remotos, forneça `FilterOptionsProvider` ou `FilterSelectOptions`. Use `ParseFilterKey` para restaurar chaves remotas tipadas. O provedor de linhas deve interpretar `FilterDescriptor.Values`. O adaptador `ApplyGridFilters` valida campos, operadores e limite de regras.
- A seleção de resultados não carrega todas as páginas. Em operações em massa, valide novamente autorização, consulta, versão e exclusões no servidor. Ignore `Skip` e `Top` da seleção. Alterações de filtro, ordenação ou versão invalidam a seleção. `SelectedItems` representa apenas as linhas explícitas.
- Os layouts incluem filtros e busca. Escolha um `PersistKey` por usuário e contexto quando o navegador for compartilhado. Não persista dados sensíveis. Rascunhos e seleção ficam fora das visualizações.
- A adaptação preserva colunas fixas, obrigatórias, âncoras de hierarquia e filtros ativos. Com seleção de intervalos ela fica desativada para preservar coordenadas. Na edição de linha, todas as colunas configuradas ficam disponíveis.
- O exemplo de projeção por período demonstra o menu, os filtros e as visualizações. O planejamento por loja demonstra validação de quantidades. O exemplo de rolagem remota usa um milhão de registros simulados.

### Validação local dos lotes 9 a 16

Em 20/12/2026, passaram 3.172 testes no projeto Omni.Blazor.Tests em Release e três em Omni.Blazor.PostgresTests. A consulta de chaves distintas foi combinada com busca e filtro avançado na tabela temporária de 50.000 produtos. O teste de seleção de um milhão de resultados usa um provedor simulado e verifica a contagem de chamadas.

Os builds Server e WebAssembly terminaram sem avisos. Os oito cenários selecionados foram executados em Chromium, Firefox e WebKit nos dois hosts, com 48 aprovações. O recorte cobre teclado, axe, ordenação pelo menu, arraste entre eixos, rolagem, edição e entrega de medições da área visível. Não houve homologação manual com leitores de tela.

```powershell
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~GridFeatureAccessibilityTests|FullyQualifiedName~GridWindowBrowserTests.Scroll_MixedWidths|FullyQualifiedName~GridViewportDeliveryTests"
dotnet run --file docs/auditoria/evidencias/grid-xlsx-report.cs -c Release -p:RunAnalyzers=false -p:BuildProjectReferences=false
```

Para os testes de navegador, selecione o host com `OMNI_BROWSER_HOST` (server ou wasm) e o motor com `OMNI_BROWSER_ENGINE` (chromium, firefox ou webkit). Compile os hosts e o projeto Spreadsheet em Release antes dos ensaios. O [validador do relatório](evidencias/grid-xlsx-report.cs) usa Open XML SDK 3.5.1 para Office 2019. O resultado foi zero erros de estrutura e soma final de 499.940.001. As 100.000 células de entrada incluem os cabeçalhos. Três subtotais e um total geral acrescentam oito células. O ensaio não mede a apresentação visual no Excel.
