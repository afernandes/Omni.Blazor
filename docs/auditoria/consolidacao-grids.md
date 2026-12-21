# Consolidação das grades do Omni.Blazor

Continuação dos [lotes 1 a 48](evolucao-grids.md). O trabalho usa as páginas do Showcase. O Playground permanece pausado.

## 49 a 51 — organização, compatibilidade e escala

O arquivo principal de código do DataGrid passou de 1.408 para 887 linhas. As operações hierárquicas ficam em `OmniDataGrid.Hierarchy.cs`. A coordenação da exportação continua no componente e `GridCsvWriter<TItem>` escreve CSV sem depender da renderização. A redução se refere ao arquivo principal, não ao volume total de código. A suíte `OmniDataGridCsvTests` cobre a saída e a avaliação dos seletores.

O Microsoft.DotNet.ApiCompat.Tool 10.0.405 comparou as DLLs net10.0 de Omni.Blazor, Omni.Blazor.Reporting e Omni.Blazor.Spreadsheet dos pacotes 0.13.0 (lado esquerdo) com o build Release local (lado direito). Nenhuma incompatibilidade detectada. Essa verificação de assinaturas não cobre efeitos visuais, semântica de callbacks ou CSS. Para repetir, extraia a DLL correspondente de cada pacote e execute `apicompat -l <anterior.dll> -r <atual.dll>`.

Em `GridRemoteWindowTests`, a regressão `ApplyViewStateAsync_LargeRemoteResult_RequestsOnlySelectedPageAndPartialTail` usa totais de 100.000 e 1.000.000 de registros. Com página de 73, verifica os deslocamentos, as linhas exibidas e uma requisição por transição, inclusive na última página incompleta. O provedor sintético gera apenas a fatia solicitada. O ensaio não mede banco de dados, rede ou alocação de um milhão de objetos.

## 52 — interação com a grade

[Resultado bruto](evidencias/grid-interactions-52.json) em Chromium a 1366 × 850, servidor local Release, exemplo de previsão com 100 colunas, quatro itens e duas linhas por página. Cada operação teve quatro aquecimentos e 30 amostras. As latências incluem as chamadas do Playwright até a verificação no DOM. CPU é a soma de tempo de usuário e sistema do processo servidor durante as 30 amostras. O tempo acumulado de tarefas do renderizador (CDP TaskDuration) é uma métrica distinta.

| Operação | Mediana (ms) | P95 (ms) | CPU servidor (ms) | Tarefas Chromium (ms) |
|---|---:|---:|---:|---:|
| Alternar entre primeira e última coluna | 50,49 | 74,84 | 843,75 | 881,83 |
| Editar e confirmar texto na primeira linha | 67,27 | 83,76 | 1.281,25 | 1.188,45 |
| Alternar filtro numérico e limpeza | 31,92 | 63,96 | 531,25 | 731,87 |

Para repetir, compile `dotnet build src/Forneria.Demo/Forneria.Demo -c Release`, instale Playwright para Python, Chromium e psutil e execute `python benchmarks/GridBrowser/interactions.py`. Use os números como referência local. A carga difere tanto do provedor sintético quanto da comparação de montagem.

## 53 a 56 — teclado, toque e uso da API

- **TreeGrid** preserva uma linha acessível por Tab quando a seleção fica oculta. Setas verticais, Home e End movem o foco. Direita expande ou entra no primeiro filho e esquerda recolhe ou retorna ao pai. Enter e Espaço selecionam. Os controles internos mantêm suas próprias teclas.
- **Toque** em janela de 360 × 800 com toque emulado. O teste exige largura útil de pelo menos 260 px, rolagem contida e alvos de pelo menos 36 × 36 px nos quatro comandos amostrados. Ele aciona o menu da coluna, o expansor da árvore, a configuração do Pivot e a aplicação da fórmula. Não houve teste em aparelho físico ou com leitor de tela.
- **Spreadsheet** usa OmniSelect, OmniButton e OmniTextBox na barra. O formato acompanha a célula e a aba. O teste de toque verifica a rejeição na célula protegida A1 e o resultado de `=1+2` em B2. Os testes de componente verificam a troca de aba e a formatação.
- **Showcase** em `/showcase/datagrid`, `/showcase/tree-grid`, `/showcase/pivot` e `/showcase/spreadsheet`. Os exemplos orientam sobre validação em lote, histórico, contagens de filtro, navegação hierárquica, agregação remota e recálculo. Para testar a planilha, altere B2 e verifique D2 e D6.

## 57 — comparação com Radzen

O [recorte dos contratos](evidencias/grid-contracts-57.json) usa o XML net10.0 do [pacote Radzen.Blazor 13.8.1](https://www.nuget.org/packages/Radzen.Blazor/13.8.1) e o manifesto local. Execute `dotnet restore benchmarks/GridBrowser` e `python benchmarks/GridBrowser/contracts.py`. O script falha se um membro selecionado desaparecer. Os nomes documentam pontos de entrada. Eles não comprovam paridade de comportamento.

| Área | Radzen | Omni.Blazor | Implicação para o consumidor |
|---|---|---|---|
| DataGrid | AllowColumnVirtualization, Settings, LoadColumnFilterData | VirtualizeColumns, ViewState, PersonalViews, FilterCountsProvider na coluna | Ao migrar, adapte a persistência e valide o filtro remoto por coluna. |
| Hierarquia | LoadChildData no DataGrid | ChildrenProvider no DataGrid ou TreeGrid, com limites de concorrência e cache | Use TreeGrid para uma árvore tabular e DataGrid quando precisar combinar recursos da grade. |
| Pivot | AllowFieldsPicking, AllowDrillDown e totais por eixo | AllowConfiguration, AllowDrillDown, AggregateProvider e ShowChart | Verifique as chaves de detalhe e os limites de agregação antes de ligar um provedor remoto. |
| Planilha | ShowToolbar, ShowFormulaBar, AllowEditing, AllowCharts e AllowDataValidation | Book, Changed, Height, FrozenRows e FrozenColumns | Faltam opções declarativas equivalentes para ocultar barras e controlar a edição global. A proteção de células atua em outro nível. |

A melhoria prioritária é permitir leitura sem edição na planilha, cobrindo teclado, colagem, barra de fórmulas, preenchimento, mesclagem e histórico. Depois, permitir a configuração das barras. Manter os padrões atuais evita mudar o comportamento dos consumidores existentes.

### Montagem no navegador

O [ensaio atualizado](evidencias/grid-browser-57.json) repete o [protocolo do lote 48](evidencias/grid-browser-48.json). Execute `dotnet build benchmarks/GridBrowser -c Release` e `python benchmarks/GridBrowser/measure.py`. Cada configuração monta e remove a grade de 50 linhas 105 vezes, descartando as cinco primeiras medições de tempo. A janela horizontal pode montar quantidades diferentes de células na primeira linha.

| Grade | Janela | Células | Mediana lote 48 (ms) | Mediana lote 57 (ms) | P95 lote 57 (ms) |
|---|---|---:|---:|---:|---:|
| Omni | Desligada | 20 | 53,45 | 42,20 | 44,80 |
| Radzen | Desligada | 20 | 68,95 | 53,65 | 59,00 |
| Omni | Ligada | 15 | 48,90 | 42,90 | 44,80 |
| Radzen | Ligada | 14 ou 20 | 71,00 | 47,85 | 60,80 |

A mediana foi menor nas quatro configurações, inclusive nas duas do Radzen sem mudança de versão. Isso indica variação entre execuções. Não é possível atribuir a diferença à reorganização do código. Nesta carga de 20 colunas, a janela reduziu o número de células do Omni sem diminuir a mediana de montagem.

## 58 — validação integrada e preparação local

- Builds Release do Server e WebAssembly concluídos sem avisos ou erros. O gerador do manifesto não produziu diferenças. A verificação de formatação passou com aviso ao carregar a solução.
- 3.202 testes de Omni.Blazor.Tests aprovados, zero ignorados. Passaram os 49 testes Python de `scripts` e os dois de `scripts/tests/test_optional_packages.py`, além das verificações de segurança assíncrona, localização, tokens e templates.
- 17 cenários por combinação de Server e WebAssembly com Chromium, Firefox e WebKit, totalizando 102 aprovações. O recorte inclui árvore, fórmulas, rolagem nos dois eixos, toque, fluxos do Pivot, estrutura acessível e nomes de comandos. Mais oito verificações de tabelas de API em Chromium Server passaram, incluindo as quatro páginas revisadas.
- O empacotamento local detectou READMEs ausentes em Reporting e Spreadsheet. Os dois pacotes passaram a incluir documentação própria. O teste de consumo agora confere se o pacote declara e contém a documentação correspondente. O verificador do pacote base confirmou identidade, integridade, DLL, CSS e módulos JavaScript obrigatórios.
- `scripts/smoke_packages.py` passou com os nove pacotes de desenvolvimento 0.13.1-alpha.0.39. O ensaio restaurou e compilou consumidores temporários, executou o exemplo de localização e verificou a instalação e versão do MCP. A saída do MCP foi isolada porque o executável padrão estava em uso.
- A versão de desenvolvimento é calculada pelo MinVer. Para uma publicação futura, refaça os pacotes a partir do commit integrado e execute o CI nesse commit. Os resultados acima cobrem a branch local e não constituem publicação.

A [evolução do OmniSpreadsheet nos lotes 59 a 68](planilha-59-68.md) detalha o escopo implementado e os limites de interoperabilidade.
