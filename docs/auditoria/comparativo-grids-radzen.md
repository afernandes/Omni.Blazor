# Grades do Omni.Blazor 0.13.0 e do Radzen.Blazor 13.8.1

20 de dezembro de 2026 · Auditoria comparativa · Sem mudanças no produto

**Prioridade recomendada — corrigir o resultado das consultas e reduzir o trabalho por interação antes de ampliar o catálogo.** A primeira entrega deve fazer o filtro numérico respeitar a igualdade. A segunda deve eliminar recargas causadas por mudanças de apresentação. O agrupamento remoto precisa de uma decisão de contrato antes de aceitar resultados pré-agrupados.

## Base e limites

- [Omni.Blazor v0.13.0](https://github.com/afernandes/Omni.Blazor/tree/v0.13.0), commit `d7aa904`. A árvore local comparada é idêntica à tag. A superfície pública foi conferida em `llms.txt`, `llms-full.txt` e `docs/components.json`.
- [Radzen.Blazor v13.8.1](https://github.com/radzenhq/radzen-blazor/tree/v13.8.1), commit `ce8bf4063`, publicado em 18/12/2026. A cópia local estava em `b400e7bd4`, quatro commits após a v11.2.6. A versão estável foi inspecionada em cópia separada.
- Ensaio isolado em .NET 10 com bUnit 2.15.2 e os dois pacotes NuGet publicados. Contagem de elementos e chamadas no componente renderizado. JS em modo permissivo, sem navegador, rede, banco ou medição de tempo. O número inicial de colunas depende das estimativas de viewport e das margens de cada biblioteca.
- O ensaio compara configurações equivalentes quando possível e explicita diferenças de entrada. Os resultados não estabelecem qual biblioteca é mais rápida em produção. Não houve nova homologação visual, de leitor de tela ou de acessibilidade nesta rodada.

## 1. Achados reproduzidos

### A. Filtros da coluna podem retornar registros indevidos

Com dados `[1, 10, 21, 2]`, `FilterType=Number`, `FilterOperators=[Equals]` e entrada `1`, o Omni registrou `Contains` e exibiu **1, 10 e 21**. A linha de filtros gerou o mesmo editor textual e operador nos cinco tipos. Para Date, Boolean e Select, o teste verifica a escolha do editor e do operador, não a interpretação de dados desses tipos. No Radzen, a coluna inteira com filtro simples e igualdade inicial configurada em código montou um controle `spinbutton` e devolveu somente 1. A forma de fornecer o valor foi diferente nas duas bibliotecas.

- [OmniDataGridColumn.razor, linhas 70–74](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGridColumn.razor#L70-L74) expõe `FilterType`, `FilterOperators` e `FilterSelectOptions`.
- [OmniDataGrid.razor, linhas 312–319](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor#L312-L319) renderiza `<OmniTextBox Value="@(filter?.Value as string)"`. Na [linha 1579](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor#L1579), grava `FilterOperator.Contains`. O avaliador já conhece igualdade, intervalos e outros operadores. O formulário também encaminha o tipo em `OmniDataGridForm.razor:169`.
- [RadzenDataGridColumn.razor.cs, linhas 432–555](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGridColumn.razor.cs#L432-L555) separa campos de ordenação e filtro, listas auxiliares, valores e limites de largura. [DataGridColumnSettings.cs](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/DataGridColumnSettings.cs) preserva uma segunda condição e a relação lógica.

**Correção sugerida.** Usar os editores Omni existentes conforme o tipo. Manter `Contains` para texto quando não houver personalização. Respeitar a lista de operadores, inclusive na restauração, sem transformar uma entrada inválida em consulta mais ampla. Compartilhar a conversão entre tela, consulta, persistência e CSV. O estado atual guarda valores textuais em `DataGridModels.cs:25–30`, o que exige leitura compatível de estados antigos.

**Aceite.** Igualdade de 1 não inclui 10 ou 21. Cobrir decimal pt-BR e en-US, data sem deslocamento de dia, booleano falso, nulos, lista por chave, intervalo, limpeza e restauração. Comparar os registros locais com os descritores recebidos pelo provedor e pela exportação.

### B. Renderização visual dispara nova consulta

Após a carga, cinco alterações de `Style` com dados e consulta constantes geraram **cinco chamadas adicionais** ao `DataProvider` do Omni e **zero** ao `LoadData` do Radzen. A carga inicial foi verificada separadamente. O Radzen recebe a coleção via `Data` e um callback, enquanto o Omni obtém a coleção pelo retorno do provedor. O teste conta callbacks, não acessos reais a um banco.

[OmniDataGrid.razor, linhas 919–944](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor#L919-L944) chama `ApplyAndRenderAsync()` ao receber parâmetros. Em [OmniDataGrid.razor.cs, linhas 193–216](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor.cs#L193-L216), a invalidação da carga precede a comparação do estado. Em `OmniDataGrid.razor:1036`, `if (DataProvider is not null || IsHierarchyMode) return null;` desativa a reutilização nesse caminho.

**Correção sugerida.** Separar parâmetros de apresentação dos que mudam a consulta. Verificar a identidade do provedor e a consulta antes de cancelar uma busca. Preservar `RefreshAsync` para invalidação explícita e oferecer uma forma de sinalizar mudanças em critérios externos capturados pelo delegate. Verificar consumidores que hoje dependem da recarga implícita.

**Aceite.** Cinco mudanças visuais não repetem nem cancelam a consulta. Troca de fonte, ordenação, filtro, página e atualização explícita disparam exatamente a carga esperada. Respostas antigas continuam descartadas.

### C. Agrupamento devolvido pelo servidor é ignorado

Depois de `GroupByAsync("N")`, o estado capturado continha um nível. A consulta enviou **zero** campos em `GroupBy`. O provedor retornou dois itens e um grupo com chave `SERVIDOR`. A grade exibiu quatro linhas estruturais e de dados, sem a chave enviada, porque reconstruiu dois grupos locais.

- [OmniDataGrid.razor.cs, linhas 261–312](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor.cs#L261-L312) envia `GroupBy: Array.Empty<string>()`, define `_allGroups = null` e consome `result.Aggregates`. O comentário menciona `GridLoadResult.Groups`, mas o retorno de grupos não é aplicado. A exportação também envia lista vazia em `CreateExportState`, linhas 1025–1038.
- [OmniDataGrid.razor, linhas 1656–1678](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.razor#L1656-L1678) usa `BuildGroupTree(_view)` quando não há árvore completa.
- No [RadzenDataGrid.razor.cs, linhas 308–333](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.razor.cs#L308-L333), `LoadGroups` agrupa a visão disponível e aplica `Skip/Take` aos grupos. Isso não demonstra suporte a uma árvore remota arbitrária com deslocamento por linha visual.

**Correção sugerida.** Distinguir agrupamento local da página, agrupamento paginado no servidor e virtualização remota contínua. Corrigir primeiro o contrato paginado, com modo explícito, unidade de contagem, caminhos, intervalos de datas, totais e exportação. Evitar paginar duas vezes. Manter a rejeição da combinação com `RemoteVirtualize` até existir um protocolo de linhas visuais.

**Aceite.** Um grupo que atravessa duas páginas mantém a identidade, o total completo e o comportamento de expansão definidos pelo modo. Regressões para cabeçalho único, rodapé, chaves nulas, filtros, exportação e respostas atrasadas.

### D. Seleção múltipla multiplica o custo da janela remota

Dez linhas visíveis e quatro extras de cada lado. Foram montadas 18 linhas em todos os casos. As chaves selecionadas estavam fora da janela. O contador foi zerado depois da carga inicial e antes de uma chamada a `GridRowsChanged`.

| Itens selecionados | Chamadas a KeySelector |
| ---: | ---: |
| 0 | 36 |
| 100 | 3.836 |
| 1.000 | 38.036 |
| 10.000 | 380.036 |

[OmniDataGrid.Remote.cs, linhas 249–262](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.Remote.cs#L249-L262) usa `Selection.Any(selected => SameIdentity(selected, item))` e `Selection.RemoveWhere(...)`. O cabeçalho também avalia a seleção em `OmniDataGrid.razor:880`. Uma busca sem correspondência atravessa toda a seleção. São invocações do seletor, não requisições HTTP nem milissegundos. O [Radzen também distingue igualdade padrão e chave customizada](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.razor.cs#L3155-L3185). Não foi medido um ganho relativo de seleção entre os dois.

**Correção sugerida.** Construir um índice de chaves selecionadas uma vez por alteração relevante. Começar com uma fotografia por renderização se o consumidor puder alterar a mesma coleção externamente. Preservar a coleção pública, a instância em edição e o descarte de chaves antigas. Medir alocações antes de manter cache entre renderizações.

**Aceite.** O trabalho deve crescer com selecionados mais linhas montadas, sem multiplicar as duas quantidades. Repetir com seleção integral, parcial, nenhuma correspondência, novas instâncias de mesma chave e alteração externa do mesmo conjunto. Explicitar na interface se selecionar todos alcança a janela, a página ou todos os resultados. Hoje o cabeçalho percorre `_view` em `OmniDataGrid.razor:1202`.

### E. Virtualização horizontal desligada em dois cenários frequentes

Ensaio com quatro registros e 100 colunas lógicas. A tabela conta apenas as células da primeira linha cujo conteúdo é o valor de dados, excluindo espaçadores e comandos. A edição foi iniciada sem template customizado, para manter o valor comparável.

| Configuração | Omni | Radzen |
| --- | ---: | ---: |
| 100 larguras de 100 px | 13 | 23 |
| Mesma grade em edição de linha | 100 | 23 |
| Primeira largura de 10% e 99 de 100 px | 100 | 22 |

O dado importante é a variação dentro de cada biblioteca. [OmniDataGrid.Columns.cs, linhas 117–124](https://github.com/afernandes/Omni.Blazor/blob/v0.13.0/src/Omni.Blazor/Components/Data/OmniDataGrid.Columns.cs#L117-L124) monta todas as colunas se há uma linha em edição ou se alguma largura não é resolvida em pixels. São restrições explícitas. O [RadzenDataGrid.ColumnVirtualization.cs, linhas 14–35 e 70](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.ColumnVirtualization.cs#L14-L70) aceita pixels, percentual e largura de referência. A opção não atua com `Responsive` ligado. O ensaio usou `Responsive=false`.

**Correção sugerida.** Resolver percentuais contra a largura útil do contêiner e invalidar as medidas após redimensionamento e mudanças de densidade. Depois manter a coluna do editor montada junto das congeladas. Não remover a proteção de edição antes de testar foco, validação e retenção dos valores.

**Aceite.** Comparar 100 e 500 colunas em Chromium, Firefox e WebKit, nos dois hosts, com zoom, RTL, largura mista e editor fora da área visível. Contar células, tempo até a próxima pintura e alocações. Verificar alteração e cancelamento depois de rolar para longe e voltar.

## 2. Comparação por componente

| Área | Radzen 13.8.1 | Omni 0.13.0 | Decisão proposta |
| --- | --- | --- | --- |
| Consulta | [LoadDataArgs](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/LoadDataArgs.cs) com descritores, expressões, Skip, Top e cancelamento. Integração [IQueryable e OData](https://blazor.radzen.com/datagrid) | GridState, GridLoadResult, cancelamento, agregados e tentativa manual | Preservar o contrato tipado. Demonstrar adaptação para EF Core e PostgreSQL com ordenação estável antes de incorporar outro protocolo |
| Filtros avançados | [Operadores, duas condições, lista e template](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGridColumn.razor.cs#L432-L555), incluindo LoadColumnFilterData | OmniDataFilter já permite grupos e regras. A linha de coluna não oferece os mesmos recursos | Corrigir os filtros simples e criar um adaptador para o modelo existente, com valores distintos paginados no servidor |
| Colunas e estado | [Reordenação e escolha](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.razor.cs#L1979-L1994), cabeçalhos compostos, limites mínimo e máximo, [página e tamanho no estado](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/DataGridSettings.cs) | Redimensionamento, visibilidade, congelamento, ColumnGroup, CellSpan, ViewState e PersistKey. Ordem restaurável. A grade principal não expõe uma opção equivalente de reordenação interativa | Adicionar mover à esquerda/direita por teclado e menu, depois arrastar. Persistir tamanho de página opcionalmente e validar páginas já inexistentes |
| Composição | [HeaderTemplate, FooterTemplate, GroupFooterTemplate e FilterTemplate](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGridColumn.razor.cs#L679-L722), eventos de célula e linha | Template de valor e edição, classes, agregados, toolbar e detalhes | Priorizar templates que preservem os botões nativos de filtro, ordenação, foco e ARIA. Separar campo exibido, filtrado e ordenado |
| Edição e CRUD | [EditRows, UpdateRow, CancelEditRow, InsertAfterRow](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.razor.cs#L4113-L4315) e validação de linha | Edição por linha, seleção de intervalos, colagem validada, lote, desfazer e refazer. OmniDataGridForm coordena cópia de trabalho, persistência e recuperação opcional | Expor comandos por chave reaproveitando os fluxos existentes. Documentar a diferença entre sair da edição de linha e descartar uma cópia isolada |
| Exportação | [Excel e CSV](https://blazor.radzen.com/datagrid-export), página ou todos os dados, [ToWorkbookAsync](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.Export.cs#L27-L66) | CSV com fluxo, limites, provedor e política de texto. O pacote Spreadsheet já contém `WorkbookExchange.WriteXlsx` na linha 67 | Criar adaptador opcional no pacote Spreadsheet. Preservar tipos, cultura, ordem, visibilidade e proteção de células. Medir memória antes de exportar grandes volumes |
| Pesquisa de entidades | [RadzenDropDownDataGrid](https://blazor.radzen.com/dropdown-datagrid) com grade no seletor e seleção simples ou múltipla | OmniEntityPicker já compõe a grade com GridSchema, chave, pesquisa, paginação e resolução de registro | Evoluir o seletor existente com múltiplas chaves e resolução em lote. Evitar criar outro componente para o mesmo fluxo |
| Tabela dinâmica | [RadzenPivotDataGrid](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenPivotDataGrid.razor.cs#L135-L188) permite escolher campos, filtrar e ordenar | OmniPivotGrid tem eixos, totais, detalhamento, limites e AggregateProvider | Criar seletor opcional de dimensões e medidas, ordenação por valor e filtros. Preservar os limites do provedor |
| Árvore e detalhes | [Expansão de linhas e grupos](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/RadzenDataGrid.razor.cs#L3603-L3685) e templates de detalhe | OmniTreeGrid e hierarquia no DataGrid com filhos assíncronos, cancelamento e limites de profundidade, cache e concorrência | Preservar motor compartilhado. Uma linha visual expandida exige identidade e contagem próprias antes de virtualizar remotamente |
| Paginação e uso em telas estreitas | [Opções de tamanho e navegação programática](https://github.com/radzenhq/radzen-blazor/blob/v13.8.1/Radzen.Blazor/PagedDataBoundComponent.cs#L190-L208), modo responsivo | PageSize, pager, congelamento e rolagem. O seletor de tamanho e o estado de página não aparecem no contrato da grade principal | Oferecer seletor de tamanho e visibilidade por prioridade. Testar 320, 768 e 1366 px antes de escolher um desenho móvel |

## 3. Sequência de entregas

| Lote | Entrega | Razão da ordem |
| --- | --- | --- |
| 1 | Filtros por tipo e operadores permitidos | Resultado incorreto já reproduzido |
| 2 | Consulta estável e invalidação explícita | Evita requisições e cancelamentos ao interagir com a grade |
| 3 | Contrato de grupos paginados, agregados e CSV | Evita confundir resultado da página com total do conjunto |
| 4 | Índice de seleção e escopo de selecionar todos | Reduz o custo com grande seleção e deixa o alcance da ação claro |
| 5 | Larguras mistas e virtualização durante edição | Duas mudanças independentes com medições antes e depois |
| 6 | Gestão de colunas, paginação e templates acessíveis | Facilita a personalização sem substituir a grade |
| 7 | Adaptador XLSX e integração com OmniDataFilter | Reaproveita infraestrutura existente depois de estabilizar a consulta |
| 8 | OmniEntityPicker múltiplo e configuração do OmniPivotGrid | Evoluções de produto que devem ser validadas em fluxos reais |

Em paralelo ao desenho do lote 3, consultar [o ensaio de HTTP, teclado e altura variável](grade-http-acessibilidade.md). O desvio medido naquela rodada não foi novamente medido aqui. Evitar habilitar alturas variáveis, grupos ou hierarquia em rolagem contínua por simples retirada de validações. A integração de dados reais continua exigindo testes com exclusões, filtros simultâneos e ordenação com desempate.

Cada correção deve incluir o caso que falha antes, o comportamento depois e uma regressão automatizada. Para desempenho, repetir com o mesmo conjunto, viewport e configuração. Os números desta auditoria não são limites universais para outras versões.

## 4. Reprodução

O [programa de medição](evidencias/grid-omni-radzen-0130.cs) usa os pacotes publicados e não altera a solução. A [saída de referência](evidencias/grid-omni-radzen-0130.txt) foi obtida com o SDK 10.0.405. Copiar o programa e o `global.json` da raiz para uma pasta vazia e executar nessa pasta. O SDK Web considera também arquivos vizinhos ao compilar, por isso convém isolar o ensaio.

```powershell
dotnet run --file grid-omni-radzen-0130.cs -c Release
```

O ensaio é diagnóstico. As entradas inteiras de Date, Boolean e Select servem somente para identificar o editor e o operador encaminhado. A contagem de colunas usa valores repetidos para isolar o custo de montagem. O teste de seleção chama a entrada do observador diretamente. O fluxo interativo de teclado e a responsividade precisam de validação complementar em navegador.
