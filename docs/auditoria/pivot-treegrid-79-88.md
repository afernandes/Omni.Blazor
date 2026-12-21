# PivotGrid e TreeGrid • lotes 79–88

## 79 • Comparação de contratos

Referência reproduzível no XML do pacote Radzen.Blazor 13.8.1 usado pelo benchmark GridBrowser, tipo RadzenPivotDataGrid. A comparação é de API, sem inferir paridade visual ou de velocidade.

| Área | Radzen | Omni antes dos lotes | Decisão |
| --- | --- | --- | --- |
| Campos | AllowFieldsPicking, FieldsPickerHeaderTemplate | AllowConfiguration, rotação e reordenação por botões | Adicionar restauração dos padrões e destinos de arraste |
| Filtros | AllowFiltering, LogicalFilterOperator, FilterCaseSensitivity | Busca textual global | Selecionar membros de cada dimensão |
| Totais | ShowColumnsTotals, ShowRowsTotals | Parâmetros e funções por medida | Permitir ajustes durante a análise |
| Detalhes | Comparação restrita aos contratos acima | DrillThrough local e IDs remotos, seleção de página | Preservar contexto da consulta |
| Saída | Sem inferência sobre adaptadores externos | LayoutKey local, exportadores do DataGrid | Compartilhar layout e projetar a matriz visível |

## 80–86 • Configuração e saída

- **80**. Restaurar configuração inicial limpa posições, pesquisa, ordenação, funções, totais e filtros sem excluir a cópia salva.
- **81**. Dimensões circulam entre linhas, colunas e filtros. Valores trocam de posição dentro do próprio eixo. A tipagem dos seletores é preservada. O teclado usa os botões correspondentes.
- **82**. A seleção de membros usa os textos exibidos, com igualdade ordinal. Vários valores na mesma dimensão são alternativas. Filtros em dimensões distintas precisam ser satisfeitos juntos. Nenhuma seleção libera a dimensão. Use títulos únicos e estáveis e textos de membros distintos. Para filtrar sem retirar uma dimensão do eixo, declare uma segunda dimensão com título próprio. O provedor remoto fornece opções por título em FilterOptions e aplica Configuration.Filters.
- **83**. Totais por linha e coluna podem ser alternados localmente. Subtotais nos cabeçalhos de grupos de linhas expandidos usam os registros originais, inclusive para médias. O limite de células inclui esses grupos.
- **84**. Voltar no detalhamento remoto conserva a página anterior. DrillThrough inclui a configuração, as ocorrências locais ou os identificadores remotos. A aplicação consumidora consulta os registros remotos.
- **85**. ExportLayoutJson e ImportLayoutJsonAsync utilizam o contexto de serialização gerado. Limite de 65.536 caracteres. O JSON pode conter pesquisa e valores de filtros. Compartilhe apenas com destinatários autorizados. Os dados de origem não são serializados. LayoutKey continua opcional.
- **86**. GetExportTable gera cabeçalhos planos com caminhos, valores tipados, totais e subtotais em colunas próprias na primeira linha de cada grupo. ExportXlsxAsync e ExportPdfAsync usam os pacotes opcionais Spreadsheet e Reporting. O escopo remoto é a página carregada. Não há cache de tabela dinâmica nativa do Excel. Limite padrão de 100.000 células já com cabeçalhos e totais.

## 87 • Hierarquia e carregamento

OmniTreeGrid percorre as linhas expandidas até MaxVisibleRows e renderiza toda essa lista. O corte não implementa virtualização por viewport. OmniDataGrid tem modo hierárquico virtualizado separado. Manter a navegação de teclado entre linhas fora da janela, foco, alturas e mensagens de erro é requisito para uma futura janela no TreeGrid independente.

A lista truncada de raízes interrompia prematuramente cada ramo depois do primeiro filho. O percurso agora usa o orçamento de linhas restante. Respostas remotas cortadas por MaxChildrenPerNode ou MaxCachedItems guardam essa informação no cache e mostram o limite de filhos enquanto o ramo está aberto. O estado é compartilhado com OmniDataGrid.

## 88 • Verificação integrada

### Desempenho local

O programa [pivot-88.cs](evidencias/pivot-88.cs) é o Program.cs de um console net10.0 Release com Microsoft.AspNetCore.App, bUnit 2.15.2, AngleSharp 1.11.1 e referências às bibliotecas locais Omni.Blazor e Omni.Localization. Foram 5 aquecimentos e 30 amostras com 50.000 registros, 100 linhas, 10 colunas, uma soma decimal e totais. Em cada passagem a matriz precisa ter 102 × 12 posições e total geral de 50.000.

| Operação | Mediana | P95 |
| --- | ---: | ---: |
| Reagregar e renderizar em bUnit | 39,772 ms | 59,144 ms |
| Projetar a matriz já calculada | 0,113 ms | 0,352 ms |

Medição de referência local, sem estimar ganho sobre versões anteriores. A projeção exclui gravação de XLSX e PDF. O tempo em bUnit exclui pintura do navegador. O validador de hierarquia dos benchmarks confirmou 100, 1.000 e 100.000 linhas expandidas e reconstruídas, e rejeitou chave duplicada. Isso mede o contrato do percurso, sem renderizar 100.000 elementos no DOM.

### Regressões

- 3.258 testes .NET em Release, nenhum ignorado. Asserções cobrem a origem do subtotal, páginas remotas, filtros múltiplos, restauração inválida, limites e valores gravados em XLSX e PDF.
- 49 testes em scripts e 29 em scripts/tests. Verificações de segurança assíncrona, localização e tokens. APICompat com referências 0.13.0 para a biblioteca, Reporting e Spreadsheet.
- Builds Release do Server e WebAssembly. Os cenários de navegador incluem axe, foco, teclado, arraste, restauração, tela estreita e navegação remota. Não houve ensaio com leitores de tela físicos ou abertura em aplicativos de escritório.
- Matriz final de 48 cenários aprovados, oito por combinação de Chromium, Firefox e WebKit com Server e WebAssembly. A primeira execução teve dois timeouts em paralelo, no status de salvamento em Firefox Server e no foco inicial em WebKit WebAssembly. As duas combinações completas passaram em série sem mudar as asserções ou os tempos limite. A causa dos timeouts não foi isolada.
