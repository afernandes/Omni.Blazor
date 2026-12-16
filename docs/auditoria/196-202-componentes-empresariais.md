# Auditoria dos componentes empresariais, lotes 196 a 202

A auditoria usou as demonstrações do Showcase e dados controlados. O Playground permaneceu pausado. Os resultados medem cenários específicos em Release no Windows. O CI do PR #144 cobre os lotes 190 a 195 e é independente das verificações abaixo.

## 196 · PivotGrid

- Ao recolher o ramo formado por “A|B” e “C”, o ramo “A” e “B|C” também era recolhido. O identificador agora delimita cada segmento pelo comprimento e distingue nulo de vazio. A reprodução passou de duas para três linhas visíveis.
- As árvores de linhas e colunas compartilham índices na fonte. Isso evita confundir ocorrências que comparam como iguais. Agrupar 1,0 e duas ocorrências de 1,00 pela escala decimal agora devolve 1 e 2. Na versão intermediária a primeira célula ficava vazia.
- Para 10.000 registros de 0,01 com totais de linha e coluna, o seletor passou de 30.000 a 10.000 chamadas, com total geral de 100. Cada medida alimenta células e totais na ordem da fonte. A métrica é a contagem de chamadas, sem inferência sobre latência.
- Regressões em [OmniPivotGridTests](../../test/Omni.Blazor.Tests/Components/Data/OmniPivotGridTests.cs).

## 197 · Spreadsheet

O cálculo de IF analisava e executava os dois ramos. IF(TRUE,42,1/0) produzia erro de divisão por zero e uma referência à própria célula em um ramo inativo criava um ciclo indevido. Agora só o ramo escolhido lê células e executa operações. A análise sintática dos dois ramos conserva os limites de profundidade e de tamanho de intervalos.

[OmniSpreadsheetTests](../../test/Omni.Blazor.Tests/Components/Data/OmniSpreadsheetTests.cs) verifica seleção, aninhamento, erros do ramo ativo e recálculo após editar dependências. [BusinessEvolutionBrowserTests](../../test/Omni.Blazor.BrowserTests/BusinessEvolutionBrowserTests.cs) edita a fórmula com Enter e verifica o total dependente.

## 198 · Editor HTML

O axe indicou label-title-only no seletor de estilo. O nome acessível agora usa o mesmo texto localizado do título. [HtmlEditorPasteBrowserTests](../../test/Omni.Blazor.BrowserTests/HtmlEditorPasteBrowserTests.cs) define a seleção e entrega um fragmento HTML num evento de colagem sintético. Verifica a preservação de negrito e a remoção de um atributo não permitido e de texto fora do fragmento. O ensaio não usa a área de transferência do sistema nem certifica todos os formatos de origem.

## 199 · Diagram

- Arrastar e pressionar Escape ou perder foco deixava o nó em 127,123 px em vez dos 60 px iniciais na reprodução Chromium. O cancelamento restaura coordenadas, caminhos e áreas de clique das conexões, desfaz o deslocamento em curso e remove elementos transitórios. O descarte também libera o temporizador de zoom e os ouvintes.
- Os passos opostos do zoom agora usam fatores recíprocos para botões e roda. Antes um par de cliques multiplicava a escala por 0,996 e um par de movimentos da roda por 0,9968. Fora dos limites de saturação o fator combinado agora é 1.
- A 360 px o minimapa encobria botões. A largura externa caiu de 190 para 112 px no exemplo compacto. A paleta passa para cima do editor, que dispõe de 292 px de largura no Chromium. A conversão do clique usa a transformação real do SVG. [DiagramLabelBrowserTests](../../test/Omni.Blazor.BrowserTests/DiagramLabelBrowserTests.cs) verifica os botões e exige erro de centralização de até 1 px a 360 e 1280 px. Aguarda a aplicação do layout e o ajuste inicial do grafo antes de interagir.

## 200 · Kanban

Antes, soltar sobre o próprio cartão, desabilitar o arraste ou remover o cartão durante a operação ainda emitia uma movimentação. Agora esses três casos emitem zero eventos. O destino e o cartão são resolvidos nos dados vigentes. A reordenação de colunas também respeita a revogação da permissão durante o gesto. [OmniKanbanTests](../../test/Omni.Blazor.Tests/Components/Data/OmniKanbanTests.cs) cobre esses casos, o encerramento antes do drop e movimentos válidos pelos callbacks. Não há banco externo no ensaio.

## 201 · Relatórios e exportações

- [OmniReportViewerTests](../../test/Omni.Blazor.Tests/Components/Data/OmniReportViewerTests.cs) simula uma fonte que falha depois de cancelada. A falha da fonte anterior deixou de emitir o evento Failed e uma nova exportação fica disponível imediatamente. O bloco de finalização só altera o estado da operação que o iniciou.
- O download do relatório de exemplo confere nome, cabeçalho, ordem e quantidade das 40 linhas das quatro páginas.
- Na planilha, resultados lógicos antes gravados como inlineStr agora usam células XLSX do tipo b, com 1 ou 0. A leitura mantém a representação textual da planilha, sem executar fórmulas externas. A regressão abre o XML e reimporta os dados.
- Para o CSV esparso de 1.000 × 100 com uma fórmula na posição CV1000, GC.GetAllocatedBytesForCurrentThread mediu 14.831.816 bytes antes e 1.231.952 depois. Campos vazios dispensam o contexto de avaliação. A regressão exige menos de 5.000.000 bytes, 301.005 caracteres e o valor final 0.125. A medição é de alocações na thread, sem medir memória residente.

## 202 · Homologação integrada

Foram avaliadas as rotas pivot, spreadsheet, html-editor, diagram, kanban, kanban-form e report-viewer. O [teste de estrutura acessível](../../test/Omni.Blazor.BrowserTests/AdvancedControlAccessibilityBrowserTests.cs) usa axe em claro e escuro. As capturas locais no Chromium a 360 e 1280 px não mostraram estouro da página. Grades e quadros largos mantêm rolagem interna. A inspeção visual identificou a sobreposição no diagrama mesmo sem estouro horizontal.

| Verificação local em Release | Resultado |
| --- | --- |
| Compilação Forneria.Demo e Forneria.Demo.Wasm | 0 erros e 0 avisos nos dois hosts |
| Omni.Blazor.Tests | 2.896 aprovados |
| Omni.Blazor.ManifestGen.Tests | 66 aprovados |
| Scripts Python gerais e visuais | 36 + 3 aprovados |
| Chromium, Firefox e WebKit no Server | 18 de 18 por navegador |
| Chromium no WebAssembly | 18 de 18 |
| audit_component_states.py | 134 rotas, zero achados de contraste nas amostras medidas |
| Segurança assíncrona, tokens e literais | Verificações concluídas |
| dotnet format com --verify-no-changes nos arquivos C# alterados | Código de saída 0 com aviso de carregamento do workspace |

A matriz final inclui as sete rotas e onze casos funcionais de DiagramLabelBrowserTests, HtmlEditorPasteBrowserTests, Spreadsheet_EditFormula, Report_SearchAndZoom e Report_ExportCsv. O ensaio de colagem utiliza um evento DOM com dados explícitos para manter o mesmo fragmento nos três motores. O relatório foi baixado via Playwright com a fonte local SalesReport. Não houve validação com leitor de tela, dispositivo físico ou serviço externo de relatórios. Os testes automatizados de acessibilidade cobrem os estados exercitados e não constituem uma certificação WCAG.
