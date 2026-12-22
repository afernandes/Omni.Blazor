# TreeGrid • lotes 119–128

## 119 e 120 • Medidas, subtotais e total geral

`Measure` retorna um decimal por registro ou nulo para ignorá-lo. Para evitar dupla contagem, retorne nulo nas categorias que já representam a soma dos filhos. `GetSummary(chave)` traz contagem, soma, mínimo, máximo e média de um ramo. Sem chave, considera toda a visão atual. A média é nula para um conjunto sem valores.

`OmniTreeGrid.Summaries.cs` percorre a visão uma vez e fecha cada nível ao encontrar o próximo irmão ou ancestral. A memória inclui um resultado por linha e a pilha de ancestrais. `SubtotalTemplate` aparece junto ao pai e `GrandTotalTemplate` fica fora da janela virtual. Ambos incluem edições aplicadas ao lote. A visão compreende as linhas expandidas e filtradas, inclusive fora da janela virtual. Filhos recolhidos e páginas remotas ausentes ficam de fora.

## 121 a 123 • Análise local

- `AllowAnalysis` habilita o painel de filtros, ordenação e agrupamento. A identificação usa títulos únicos e estáveis. A coluna precisa de `Property` ou `TextSelector`. Prefira `Property` para preservar o tipo numérico ou temporal.
- `SetColumnFilters` combina as regras por conjunção e mantém ancestrais. Um conjunto de valores na mesma regra aceita qualquer valor correspondente. O painel edita uma condição por coluna. Intervalos usam dois limites. Valores decimais são comparados sem conversão para ponto flutuante.
- `SetSorts` mantém a prioridade dos descritores. A interface alterna entre crescente, decrescente e sem ordenação. `LevelComparer` desempata. Com `PreferenceKey`, a ordem das regras é persistida com as colunas. A ausência de regras em um layout anterior equivale a uma lista vazia. Filtros e valores dos registros não entram nas preferências.
- `GroupByColumn` organiza os irmãos de cada pai pelo valor de um campo. A indicação na primeira linha de cada grupo informa a quantidade de irmãos, sem adicionar registros sintéticos à árvore. A mesma ação desfaz o agrupamento. A consulta remota por caminhos e a análise local são modos distintos. O provedor de exportação remota continua responsável por aplicar os critérios do serviço.

## 124 e 125 • Edição em lote

Ao configurar `BatchUpdated`, a aplicação recebe uma lista de cópias independentes no lugar dos eventos individuais de `RowUpdated`. Cada linha passa por `ValidateEditAsync` antes de entrar no lote. A última edição por chave prevalece. `EditCopy` precisa isolar também os membros mutáveis aninhados. Cabe ao consumidor validar a versão dos registros e executar uma transação no servidor.

`UndoEdit` e `RedoEdit` atuam nas últimas 100 ações ainda não confirmadas. Uma nova edição elimina o histórico de refazer. `CancelBatch` descarta as alterações. A recarga ou troca da fonte também invalida as edições locais. `CommitBatchAsync` bloqueia reentrada. Uma exceção na persistência mantém as alterações para nova tentativa. A aplicação deve tratar a falha. O histórico não persiste no navegador.

## 126 e 127 • Exportação

- `ExportStreamingXlsxAsync` escreve um arquivo de uma planilha a partir de `ReadRemoteRowsAsync`, preservando tipos e tratando texto como literal. Mantém a página corrente, as chaves necessárias para detectar duplicatas e um buffer de linha. O limite padrão é 100 mil células. O fluxo de destino permanece aberto. Descarte arquivos parciais após erro ou cancelamento. `ExportRemoteXlsxAsync` continua disponível para validar toda a resposta antes da escrita.
- `ExportHierarchyPdfAsync` usa a medida configurada e fecha cada ramo com subtotal. O relatório inclui nível, colunas, medida e total geral. Conclua as edições primeiro. As opções de soma e agrupamento planos são recusadas para evitar dupla contagem. A tabela é materializada com teto de 100 mil células, incluindo as linhas de totais.

## 128 • Comparação com Radzen

Inspeção estática da cópia local de radzen-blazor no commit `b400e7bd4`. A referência é o DataGrid hierárquico. Não foi executado um benchmark comparando bibliotecas.

| Área | Evidência em Radzen.Blazor | Decisão no OmniTreeGrid |
| --- | --- | --- |
| Hierarquia | RadzenDataGrid.razor.cs:397 e 3146, `LoadChildData.InvokeAsync(args)` | Preservar a paginação de cada ramo e delimitar o alcance dos totais. |
| Rodapés | RadzenDataGridColumn.razor.cs:712 e 719, `FooterTemplate` e `GroupFooterTemplate` | Oferecer resumo decimal por ramo, sem criar linhas adicionais na janela de altura fixa. |
| Filtros | RadzenDataGridColumn.razor.cs:747 e 1514, `LogicalFilterOperator` e `SecondFilterOperator` | Manter contratos de filtro comuns ao DataGrid. O painel Omni ainda não oferece dois operadores independentes ligados por OU. |
| Ordenação e estado | RadzenDataGrid.razor.cs:1701 e 4185, `AllowMultiColumnSorting` e `SaveSettings` | Persistir prioridade, direção e apresentação. Não gravar valores dos filtros. Avaliar identificador de coluna independente do título traduzido. |
| Agrupamento | RadzenDataGrid.razor.cs:3859, `ObservableCollection<GroupDescriptor> Groups` | Um campo por vez entre irmãos. Agrupamento por múltiplos campos é uma extensão futura. |
| Edição | RadzenDataGrid.razor.cs:3531, 3559 e 3633, `EditRows`, `UpdateRow` e `CancelEditRows` | Um editor ativo, múltiplas alterações pendentes, histórico local e uma chamada de confirmação. |

### Validação

- 3.303 testes .NET em Release aprovados, nenhum ignorado. Formatação dos 19 arquivos C# alterados com código de saída 0 e aviso de carregamento do workspace.
- Dois builds Release do Showcase, Server e WebAssembly, sem avisos nem erros. Manifesto regenerado. APICompat sem quebras detectadas nas referências locais de Omni.Blazor, Spreadsheet e Reporting.
- Testes de agregação e virtualização, comparação decimal por centavo, restauração de ordenação, isolamento de grupos por pai, confirmação concorrente, nova tentativa após falha de persistência e invalidação do histórico de refazer.
- Verificação do conteúdo ZIP/XML e releitura do XLSX pelo leitor da biblioteca. Cancelamento interrompe o provedor e mantém o destino aberto. Conferência de subtotais aninhados no modelo e dos rótulos no PDF.
- 12 cenários em cada combinação de Chromium, Firefox e WebKit com Server e WebAssembly. Ao todo, 72 aprovações. O exemplo de planejamento verifica 24 horas iniciais, 12 após filtrar a equipe de Design e 26 após editar a primeira atividade. O teste também desfaz, refaz e confirma.
- 49 testes Python de scripts e 29 de contratos aprovados. Verificações de segurança assíncrona, tokens e literais de localização aprovadas.
- A matriz de navegador é focada no TreeGrid e na navegação, inclui axe e usa toque emulado. Provedores de teste controlados. Não foram usados dispositivos físicos, leitor de tela, API de produção ou aplicativos de escritório.
