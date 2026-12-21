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

## Lotes 17 a 26 — filtros, operações remotas e configurações

### Consulta e edição

- **17.** Em colunas locais com `DistinctFilter`, ative `ShowFilterCounts` para reunir nulos e textos vazios e recalcular contagens considerando a busca, o filtro composto e as demais colunas. A lista preserva opções selecionadas com contagem zero para permitir desmarcá-las. A contagem percorre o conjunto local por coluna. Para dados remotos ou listas de opções explícitas, o aplicativo continua responsável pelos valores disponíveis.
- **18.** `ShowFilterBuilder` e `FilterSchema` exibem o OmniDataFilter. `@bind-AdvancedFilter` publica consultas tipadas, inclusive grupos AND e OR. O provedor deve validar os campos e operadores permitidos no servidor. A consulta avançada permanece sob controle da aplicação, separada do layout.
- **19.** `ValidateBatchAsync` recebe o lote e um token e retorna erros por célula. Em `CellsPasted`, faça a gravação atômica com validação da versão original no banco. Se a transação for recusada por concorrência, lance `GridBatchConflictException` com a linha, coluna e mensagem para manter a edição. A validação prévia sozinha não garante exclusão mútua.
- **20.** Vincule `@bind-PersonalViews` a uma lista inicializada para criar, renomear, favoritar, substituir e apagar layouts. Carregue os dados do usuário na aplicação. `PersistPersonalViewsAsync` recebe a lista esperada, a proposta e um token. Recuse uma escrita desatualizada retornando falso. A aplicação deve validar o usuário, o escopo e a revisão no servidor. O exemplo de projeção usa memória da página.
- **21.** `AllowSettingsPanel` abre o OmniDrawer com pesquisa, visibilidade, agrupamento e limpeza dos filtros ativos. As ações disponíveis respeitam as permissões de cada coluna.
- **22.** Para expandir grupos sob demanda, devolva `GroupResult.Deferred = true` com contagem positiva, sem filhos ou itens. Quando o usuário expande, `GridState.ExpandedGroupPaths` contém as chaves tipadas de cada caminho solicitado. Devolva a página completa, incluindo os cabeçalhos ainda fechados. Recolher o pai descarta os descendentes. O [catálogo simulado](../../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/GridCatalogExample.razor.cs) demonstra dois níveis.

### Relatórios e tabela dinâmica

- **23.** No XLSX formatado, escolha `GroupColumn` ou `GroupColumns` na ordem externa para interna. São permitidos sete níveis, sem repetir colunas ou somar uma chave de agrupamento. `NumberFormats` associa índices a códigos numéricos do Excel. A cor do cabeçalho aceita seis dígitos RGB em `HeaderBackground` e `HeaderForeground`. `BoldTotals` controla o destaque. Com `-- --nested` no ensaio de XLSX acima, o SDK validou 100.020 células e soma de 499.940.001. Com um nível, validou 100.008 células e a mesma soma.
- **24.** O painel do PivotGrid permite reordenar campos e mudar a agregação de cada medida. `LayoutKey` habilita salvar e aplicar explicitamente no navegador. Use títulos únicos e estáveis. `CaptureLayout` e `ApplyLayoutAsync` permitem armazenar o layout externamente. O provedor remoto recebe as funções solicitadas em `PivotConfiguration.Aggregates`, na ordem das medidas.

### Lote 25 — validação integrada

O fluxo de 360 × 800 pixels expande categoria e fornecedor, confere a linha carregada, verifica a largura do painel, fecha-o e abre o editor avançado. O cenário de tabela dinâmica salva a configuração, alterna os eixos pelo teclado, arrasta uma dimensão e restaura os eixos. A confirmação da restauração precisa chegar antes de consultar uma única dimensão no DOM. O teste anterior consultava o seletor quando ainda havia duas dimensões.

A suíte principal passou com 3.180 testes e a integração com PostgreSQL passou em três casos. A matriz dirigida cobre nove cenários por combinação de Server e WebAssembly com Chromium, Firefox e WebKit. Todos tiveram execução aprovada. Após sincronizar a restauração do PivotGrid, os quatro testes da classe GridFeatureAccessibilityTests foram repetidos nos seis ambientes.

Em uma execução concorrente no Firefox Server, a espera pela coluna 500 em RTL a 768 px excedeu cinco segundos. A captura de acessibilidade ao falhar já incluía P498 (a última coluna depois de Código e Referência) e a edição preservada. Duas execuções isoladas do trio de larguras e uma nova execução dos nove testes passaram sem mudar o limite. A causa da intermitência permanece indeterminada. A validação móvel usa viewport simulado, sem teste manual em dispositivo físico ou leitor de tela.

### Lote 26 — montagem inicial com bUnit

[Programa](evidencias/grid-compare.cs) e [medições](evidencias/grid-compare.csv). Após compilar a biblioteca em Release, execute na raiz do repositório

```powershell
dotnet run --file docs/auditoria/evidencias/grid-compare.cs -c Release -p:RunAnalyzers=false -p:BuildProjectReferences=false
```

| Linhas × colunas | Virtualização horizontal | Células da primeira linha Omni / Radzen | Mediana em ms Omni / Radzen | Bytes alocados Omni / Radzen |
|---|---|---|---|---|
| 100 × 10 | Não | 10 / 10 | 6,13 / 22,35 | 1.238.368 / 4.451.192 |
| 20 × 100 | Não | 100 / 100 | 12,01 / 42,05 | 2.897.464 / 9.169.288 |
| 20 × 100 | Sim | 13 / 23 | 4,25 / 16,90 | 1.079.560 / 3.227.512 |
| 4 × 500 | Sim | 13 / 23 | 4,34 / 27,14 | 1.350.064 / 2.550.616 |

O ensaio usa Radzen.Blazor 13.8.1 e o projeto Omni local, com duas montagens de aquecimento e mediana de sete amostras por cenário. Cada montagem usa um contexto novo, a mesma lista em memória, um inteiro repetido em colunas de 100 px, sem paginação. A medição inclui bUnit e as alocações do processo via `GC.GetTotalAllocatedBytes(true)`. O resultado descreve a montagem inicial com interop simulado. A virtualização monta janelas de tamanhos diferentes. Não é uma medição de memória retida, fluidez durante rolagem ou pintura no navegador.

### Lotes 27 a 29 — janela, montagem e retenção no navegador

O teste de 500 colunas em RTL a 125% instala o observador antes de iniciar a rolagem e registra dez transições por execução. O limite continua em cinco segundos. A intermitência anterior do Firefox não teve causa isolada. A instrumentação mede o aparecimento da coluna no DOM, sem alterar o cálculo da janela.

Para repetir o ensaio local, instale o Chromium do Python Playwright e execute na raiz do repositório.

```powershell
dotnet build benchmarks/GridBrowser -c Release
python benchmarks/GridBrowser/measure.py
```

O [registro bruto](evidencias/grid-browser.json) usa Chromium, Blazor Server local, 50 linhas, 20 colunas de 100 px e área de 1.000 px. Em cada configuração, cinco montagens de aquecimento antecedem cem medições. O cronômetro inclui o transporte até o servidor, a exibição das 50 linhas e dois quadros do navegador. A janela horizontal ainda pode se ajustar depois da amostra.

| Grade | Janela horizontal | Colunas montadas | Mediana (ms) | P95 (ms) |
|---|---|---|---|---|
| Omni | Desligada | 20 | 52,50 | 58,50 |
| Radzen 13.8.1 | Desligada | 20 | 77,70 | 90,50 |
| Omni | Ligada | 15 | 48,55 | 58,90 |
| Radzen 13.8.1 | Ligada | 14 ou 20 | 61,10 | 78,50 |

Após desmontagem e coleta nos ciclos 5, 25, 55 e 105, uma instância removida permanecia viva em cada amostra. Nós do DOM e ouvintes permaneceram estáveis. O heap JS cresceu modestamente. A memória gerenciada inclui o processo inteiro. O ensaio cobre montagem e desmontagem na mesma rota e não descarta vazamentos em sessões mais longas ou navegação entre páginas.

### Lotes 30 a 36 — uso no Showcase

| Lote | Como conferir | Comportamento esperado |
|---|---|---|
| 30 | Em Projeção por período, abra o menu do cabeçalho por teclado e ordene. | Ações alinhadas à extremidade, filtro ativo destacado e foco visível. |
| 31 | Em Relatório por categoria, abra o filtro de categoria. | Café (60) e Chá (40). `FilterCountsProvider` recebe busca, página, cancelamento e os demais filtros. A chave original é preservada. |
| 32 | Em Planejamento de estoque, examine as quantidades. | `RowTone` e `CellFormat` permitem realce semântico, indicador textual e barra limitada a 0–100%. |
| 33 | Ative a edição e use F2, Tab, Enter, Shift ou Escape. Arraste duas sementes numéricas. | `SpreadsheetNavigation` e `FillSeries` são opcionais. A série aritmética avança em uma linha ou coluna. |
| 34 | Selecione blocos sobrepostos. | `ShowSelectionSummary` exibe quantidade, soma, média, mínimo e máximo. Cada célula numérica válida conta uma vez, inclusive alterações em lote. |
| 35 | Baixe o PDF em Relatório por categoria. | As 100 linhas geram cinco páginas com cabeçalhos repetidos, subtotais 183,00 e 322,00 e total 505,00. |
| 36 | Em PivotGrid, altere a medida, agregação, filtro ou hierarquia. | `ShowChart` usa os totais locais por linha em páginas de até 12 grupos. Valores ausentes são omitidos. O provedor remoto de agregados permanece tabular. |

O pacote opcional Omni.Blazor.Reporting disponibiliza `await grid.ExportPdfAsync(stream, new GridPdfOptions("Vendas") { GroupColumn = 0, SumColumns = [2] })`. Posições começam em zero e seguem a ordem exportada. O relatório A4 paisagem usa Courier com WinAnsi, soma em decimal e mantém o fluxo aberto. Rejeita texto sem representação em Windows-1252, linhas maiores que a página, mais de 12 colunas, tabelas acima do orçamento da grade (até 100 mil células) e conteúdo de páginas acima de 32 MiB.

### Regressão dos lotes 27 a 36

- Compilação Release dos hosts Server e WebAssembly sem avisos ou erros. Suíte .NET com 3.186 aprovações e 49 testes Python de verificação do repositório.
- Matriz acumulada por cenário em Chromium, Firefox e WebKit nos dois hosts. As 12 verificações de janela e entrega de viewport e as cinco de ferramentas interativas, catálogo e download passaram nas seis combinações, incluindo reexecuções. Foram usadas execuções parciais durante os ajustes, sem uma rodada única da matriz completa após a última mudança.
- No WebKit, o menu chegou a se deslocar cerca de 33 px na abertura. A grade passou a ocultá-lo até o posicionamento. O clique ainda falhou em ambos os hosts antes de estabilizar a rolagem inicial no teste. Após posicionar o botão antes de Enter, os cinco cenários de ferramentas passaram nos dois hosts. O teste mantém o clique real e exige Leite na primeira linha.
- No Firefox WebAssembly, o primeiro clique no agrupamento do catálogo estreito excedeu 15 segundos em execução concorrente. O cenário isolado passou com o mesmo limite. Causa em aberto. As dez transições de 500 colunas em RTL nessa execução levaram de 102 a 230 ms.
- No Chromium Server, o PyMuPDF leu o download sem reparo e confirmou cinco páginas, acentos, cabeçalhos, subtotais e total. Os demais navegadores verificam o nome, a assinatura, o total codificado e o encerramento do PDF.

## Lotes 37 a 48 — edição, análise e relatórios

### Confiabilidade e memória

No WebKit, a leitura de `document.elementsFromPoint` no centro do item de ordenação mostrou o campo numérico do filtro como primeiro elemento. A opção estava no DOM, mas o ponteiro atingia outra célula. O menu de coluna agora usa a camada superior nativa quando disponível, mantém o vínculo com o botão e reaproveita o reposicionamento por rolagem e redimensionamento. O teste verifica abertura por teclado, alvo sob o ponteiro e resultado da ordenação. No catálogo estreito, o teste aguarda os controles de agrupamento ficarem estáveis antes do clique.

No Firefox, os limites de espera originais foram preservados. Ocorreram timeouts de inicialização da janela e expansão do catálogo durante execuções com compilação ou outros testes simultâneos. Esses resultados não isolam a causa da intermitência anterior na passagem para a última coluna.

Para reproduzir o ensaio de navegação, compile o host Server em Release e execute `python benchmarks/navigation_memory.py --grids --cycles 150` com Playwright Chromium e dotnet-gcdump. O percurso passa por DataGrid, PivotGrid e TextBox sem recarregar o documento. Cada amostra mede o processo inteiro e as referências fracas criadas desde a coleta anterior.

Nos [150 ciclos](evidencias/grid-navigation.txt), os cinco pontos de coleta registraram zero elementos observados ainda vivos, 3.438 nós e 46 ouvintes JS. O heap JS passou de 2.997.428 para 3.182.016 bytes. A memória gerenciada passou de 54.929.806 para 68.223.596 bytes, com pico amostrado de 74.040.254. As referências fracas cobrem um cabeçalho e um contêiner de gráfico por ciclo. O ensaio foi feito sobre o host de referência no início do lote 38 e não exclui vazamentos de outros objetos ou em sessões maiores.

### Uso e regressão

| Lote | Cenário | Resultado e limites |
|---|---|---|
| 39 | Abra o editor avançado do catálogo e combine grupos AND e OR. | O contador percorre os grupos do DataFilter existente. Limpar o filtro avançado preserva os filtros de coluna. |
| 40 | Em Planejamento de estoque, abra Formatação condicional. | Ajuste limite, nível do alerta e barras ou restaure os padrões. O exemplo usa componentes Omni e a API CellFormat. |
| 41 | Ative FillSeries e arraste duas sementes na mesma direção. | Suporta datas ISO, padrão curto da cultura, ano-mês, meses por extenso e sufixos numéricos com prefixo comum. Pares sem padrão se repetem. O consumidor ainda valida os valores. |
| 42 | Edite em lote e mantenha o foco no corpo da grade. | Ctrl ou Cmd com Z desfaz. Shift+Z com o mesmo modificador ou Ctrl+Y refaz. Um editor aberto conserva o histórico nativo. |
| 43 | Configure ValidateCellAsync e confirme o lote. | Primeiro ocorre a validação síncrona, depois as células em sequência, depois ValidateBatchAsync e a gravação. Erros por endereço e GridBatchConflictException preservam o rascunho. O descarte cancela a validação. |
| 44 | Exporte uma tabela com mais de 12 colunas. | Cada painel repete a coluna de grupo ou a primeira coluna e distribui até 11 outras. O orçamento global de células e conteúdo continua valendo. |
| 45 | Em PivotGrid, selecione uma medida do exemplo remoto. | ShowChart usa os valores da página recebida, omite nulos e não refaz a agregação. |
| 46 | Clique em um valor da tabela dinâmica. | DrillThrough entrega registros locais na ordem da fonte filtrada, incluindo ocorrências repetidas. No modo remoto, a aplicação recebe as chaves para buscar os detalhes com suas próprias regras de acesso. Templates personalizados mantêm controle da interação. |
| 47 | Alterne temas claro e escuro e densidades compact, comfortable e spacious. | O teste mede os botões de cabeçalho e detalhe dentro das células, abre a grade de origem e verifica a primeira linha. |

### Fontes de PDF

Por padrão o relatório usa Courier com Windows-1252. Para texto adicional, forneça em `GridPdfOptions.TrueTypeFont` os bytes de uma fonte TrueType monoespaçada confiável com licença para incorporação completa. O pacote Reporting usa SixLabors.Fonts para mapear os glifos. A fonte fica limitada a 16 MiB e avanço de até 666 unidades por mil. Não há composição de escritas complexas nem substituição de glifos ausentes. A exportação rejeita glifos incompatíveis antes de copiar o documento para o destino.

O [ensaio de PDF Unicode](evidencias/grid-unicode.cs) aceita o caminho da fonte e o destino. O PyMuPDF abriu sem reparos o PDF de 15 colunas com Consolas, extraiu a chave grega Δοκιμή nas duas páginas e leu o total 58 na segunda. A fonte e o PDF local não são distribuídos no repositório.

### Lote 48 — nova execução e comparação

A [nova medição](evidencias/grid-browser-48.json) repetiu as 420 montagens no Chromium com o mesmo protocolo dos lotes 28 e 29. Todos os tempos incluem o servidor local e a renderização no navegador.

| Grade | Janela horizontal | Mediana anterior (ms) | Mediana atual (ms) | P95 anterior (ms) | P95 atual (ms) |
|---|---|---:|---:|---:|---:|
| Omni | Desligada | 52,50 | 53,45 | 58,50 | 57,70 |
| Radzen 13.8.1 | Desligada | 77,70 | 68,95 | 90,50 | 73,50 |
| Omni | Ligada | 48,55 | 48,90 | 58,90 | 56,60 |
| Radzen 13.8.1 | Ligada | 61,10 | 71,00 | 78,50 | 82,50 |

As medianas do Omni aumentaram 0,95 ms e 0,35 ms entre rodadas. O P95 diminuiu 0,80 ms e 2,30 ms. As diferenças entre execuções do mesmo Radzen mostram a variação do ambiente. O ensaio não permite atribuir causalidade às alterações nem generalizar a vantagem para outras cargas.

- 3.199 testes .NET e 49 testes Python aprovados. Builds Release Server e WebAssembly sem avisos ou erros. Verificações de segurança assíncrona, localização, tokens e diferenças de arquivos passaram.
- 11 cenários focados em cada combinação de Chromium, Firefox e WebKit com Server e WebAssembly. Todos passaram considerando reexecuções. WebKit e Firefox passaram em cada host na rodada sequencial. No Firefox WebAssembly, as dez transições RTL com 500 colunas ficaram entre 113 e 149 ms.
- No Chromium, a inspeção mediu um botão de 30 px em cabeçalho de 28,94 px na densidade compacta. Após limitar o botão a 26 px, a nova medição confirmou 26 px na mesma célula e o cenário visual passou nos dois hosts sem ampliar a tolerância. Apenas esse cenário foi reexecutado após o ajuste de CSS. As verificações de geometria e axe não substituem a avaliação com leitores de tela ou dispositivos físicos.

A [consolidação dos lotes 49 a 58](consolidacao-grids.md) cobre arquitetura, compatibilidade, interação, acessibilidade e preparação de pacotes.
