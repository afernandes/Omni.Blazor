# DataGrid — lotes 179 a 188

Base c3da929, .NET 10 em Windows, Release, Radzen.Blazor 13.8.1. [Medições brutas](evidencias/datagrid-179-188.json). O Playground permaneceu pausado.

## 179 e 180 — diagnóstico isolado

Foram executados processos separados do host WebAssembly local com Firefox, invertendo a ordem dos componentes. Um aquecimento e cinco amostras medidas por operação em cada ordem. As duas grades receberam os mesmos 100 registros e duas colunas de dados. Ordenação crescente, filtro N > 50, agrupamento em duas categorias e abertura do editor da primeira linha. As medidas incluem duas chamadas de requestAnimationFrame após a detecção do resultado. A edição mede abertura, sem salvar. Nenhuma compilação concorrente foi iniciada na série inicial.

| Série Firefox WASM | Ordenação | Filtro | Agrupamento | Abrir edição |
|---|---:|---:|---:|---:|
| Antes, Omni primeiro | 315 | 142 | 261 | 120 |
| Antes, Omni segundo | 319 | 179 | 360 | 160 |
| Comandos diretos, página ainda renderizando duas vezes, Omni primeiro | 277 | 165 | 333 | 155 |
| Comandos diretos, página corrigida, Omni primeiro | 151 | 90 | 206 | 155 |
| Comandos diretos, página corrigida, Omni segundo | 159 | 101 | 230 | 161 |
| Restauração completa na página corrigida, Omni primeiro | 168 | 92 | 218 | 161 |

Medianas em ms. A opção de restauração muda apenas ordenação e filtro. O agrupamento sempre chama GroupByAsync. A ordem de execução sozinha não explica a diferença. A página de benchmark recebia os eventos dos botões e repassava o fragmento de colunas depois que a grade já havia solicitado atualização. Isso gerava 200 avaliações para 100 linhas, e 100 para o filtro de 50 linhas. A página agora suprime sua própria renderização durante esses comandos para ambas as bibliotecas. A correção do instrumento responde pela maior diferença observada. Não se pode atribuir esses ganhos integralmente à biblioteca.

O perfil mede o intervalo entre o início do comando e a primeira chave consultada (prepare), o início da primeira linha (first), o intervalo da primeira até a última chamada de RowClass (span), e o momento em que o navegador encontra o resultado (dom). O caminho opcional de restauração registra também o tempo de CaptureViewState. Em Firefox, a captura isolada caiu abaixo da resolução do relógio. Zero não indica ausência de custo. Os intervalos se sobrepõem e não devem ser somados. A primeira chave aproxima o começo do processamento de dados, e a primeira linha inclui preparação, consulta e início da renderização. Os dois quadros finais não garantem conclusão da pintura física.

## 181 a 183 — alterações da biblioteca

- SetSortAsync substitui a ordenação, preserva o layout e evita repetir uma ordenação idêntica. SortDirection.None limpa a ordenação.
- SetColumnFilterAsync aplica um filtro por nome de propriedade, aceita valores em formato invariável e rejeita limites inválidos antes de alterar o filtro anterior. O operador nulo remove o filtro. A chamada programática é imediata. A digitação mantém o debounce.
- A página de grupos locais é recortada uma vez e compartilhada pela seleção e pela exibição. Os itens de cada grupo usam vetores. Totais e rodapés foram verificados ao mudar de página.
- Linhas passivas deixam de registrar eventos de clique e teclado inativos. Células sem pendências ou erros dispensam consultas a coleções vazias. Os templates do consumidor continuam reativos.

Exemplo para uma grade com ordenação e filtros habilitados, coluna numérica filtrável e ordenável com PropertyName igual a Quantidade.

~~~csharp
await grid.SetSortAsync("Quantidade", SortDirection.Descending);
await grid.SetColumnFilterAsync("Quantidade", FilterOperator.Between, "10", "50");
await grid.SetColumnFilterAsync("Quantidade", null);
~~~

## 184 — virtualização contínua

Server em loopback, Chromium, 10 mil linhas × 100 colunas, largura declarada de 100 px por coluna e altura de 440 px. Quatro travessias diagonais de 90 quadros. Ao final de cada uma, o navegador precisava encontrar a linha e o cabeçalho de destino. A mediana entre quadros foi 13,3 ms em ambas. P95 de 13,6 ms no Omni e 13,5 ms no Radzen. Pico de 399 e 342 células montadas, respectivamente. A cadência mede a animação de rolagem. Não prova que todas as células intermediárias ficaram prontas no mesmo quadro.

## 185 — memória nativa

105 ciclos por configuração, coletas nos ciclos 5, 55 e 105. O agrupamento por nome de tipo nativo é heurístico. A soma das classes precisa coincidir com o total native do snapshot. Apenas contagens e tamanhos agregados são gravados.

| Modo | CSS no ciclo 5 | CSS no ciclo 55 | CSS no ciclo 105 | Nós DOM | Listeners |
|---|---:|---:|---:|---:|---:|
| Sem janela | 552.072 | 707.528 | 707.976 | 68 | 49 |
| Com janela | 581.432 | 764.840 | 766.488 | 70 | 49 |

A maior parte do aumento de CSS ocorreu na primeira metade. No modo com janela, a categoria residual other subiu de 1.989.584 para 2.132.635 bytes. Não há atribuição segura desse saldo à biblioteca. As dez coletas estabilizadas mostraram zero grades vivas e zero sinais ativos entre os monitorados. Investigar o residual com um controle sem grade antes de alterar a política de descarte.

## 186 e 187 — concorrência e recuperação

Dois contextos Chromium independentes com circuitos Blazor Server distintos editaram a mesma linha. A primeira gravação venceu, a segunda detectou conflito, manteve o valor local e confirmou a revisão 2. A primeira sessão recebeu o saldo da segunda. Duas interrupções reais do WebSocket verificaram a preservação do lote pendente e do resultado incerto. A perda da resposta após a gravação foi simulada pelo provedor. A tentativa duplicada permaneceu bloqueada, a reconciliação verificou o identificador e ambas as sessões observaram a revisão 3.

O servidor de teste mantém uma linha em memória e confirma apenas a operação mais recente. Não é um armazenamento durável. Não foram simulados reinício do processo nem perda física da conexão com PostgreSQL. O cenário é complementar aos testes de banco dos lotes anteriores.

## 188 — matriz de regressão

Rodada curta de confirmação, três medidas após aquecimento. Medianas em ms, Omni / Radzen. A série de diagnóstico acima usa cinco medidas. Não misturar as duas para estimar variação percentual.

| Host e motor | Ordenar | Filtrar | Agrupar | Abrir editor |
|---|---:|---:|---:|---:|
| Server Chromium | 43,1 / 42,2 | 39 / 41,8 | 42,9 / 43,9 | 42,3 / 43,9 |
| Server Firefox | 33 / 46 | 37 / 35 | 40 / 45 | 41 / 41 |
| Server WebKit | 68 / 69 | 65 / 66 | 72 / 82 | 65 / 82 |
| WASM Chromium | 55 / 81 | 32,3 / 59,3 | 65,2 / 85,3 | 54,3 / 84,8 |
| WASM Firefox | 167 / 152 | 92 / 113 | 208 / 182 | 155 / 148 |
| WASM WebKit | 59 / 103 | 47 / 68 | 102 / 122 | 50 / 83 |

No Firefox WASM, o agrupamento do Omni levou 5 ms até a primeira linha, 87 ms entre a primeira e a última linha e 186 ms até o resultado no DOM. O próximo diagnóstico deve separar o custo da árvore de componentes de edição e o da atualização do DOM, mantendo o agrupamento e os dados iguais.

O workflow managed-load executa a matriz em disparos manuais e tags de versão. Verifica contagem de avaliações de linhas (100, 50 e 100), foco e cancelamento em 390 px, erros de página, destinos de rolagem, menos de 5.000 células simultâneas, descarte e reconciliação. O prazo de oito segundos por operação detecta travamentos. As medianas são diagnósticas até haver histórico de runners comparáveis. Os limites de alocação do CI regular continuam vigentes.

## Reprodução

Em ambiente com Python Playwright e os motores instalados. GRID_FIRST=radzen inverte a ordem, GRID_RESTORE=1 usa a restauração completa e GRID_MODES=wasm com GRID_ENGINES=firefox restringe o diagnóstico.

~~~powershell
dotnet test test/Omni.Blazor.Tests -c Release
dotnet build benchmarks/GridBrowser -c Release
dotnet build benchmarks/GridWasm -c Release
$env:GRID_SAMPLES = "3"
python benchmarks/GridBrowser/operations.py
python benchmarks/GridBrowser/scroll.py
python benchmarks/GridBrowser/sessions.py
$env:GRID_HEAP = "1"
$env:GRID_OMNI_ONLY = "1"
python benchmarks/GridBrowser/measure.py
~~~

## Verificação local

Passaram 3.349 testes da biblioteca, 23 testes de navegador do Showcase em Chromium Server (GridWindowBrowserTests, GridViewportDeliveryTests e CircuitRecoveryBrowserTests), 78 testes Python, verificações de assincronismo e tokens. O build Release do Showcase terminou sem avisos e sem erros. O formatador da solução passou com aviso ao carregar o workspace. O projeto GridBrowser passou na verificação de formatação separada. O gerador de manifesto foi executado sem diferenças nos arquivos gerados. O novo job do workflow de carga ainda depende da execução no runner Linux.
