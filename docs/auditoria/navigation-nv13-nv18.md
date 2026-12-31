# Navegação NV13 a NV18

## O que mudou

A referência é o commit `2059c9b9` de NV12. As opções de navegação são optativas. O Playground permanece pausado. Os exemplos estão no Showcase.

| Lote | Em NV12 | Em NV18 | Regressão |
| --- | --- | --- | --- |
| NV13 | Após Home, uma atualização atrasada de rolagem para a posição 490 exibia a linha ARIA 492 | A revisão da janela virtual preserva a linha 2 e ainda aceita a rolagem manual atual | Dois testes no OmniTreeGrid e cinco percursos de teclado por execução no navegador |
| NV14 | O menu declarativo não expunha ramos | `OmniMenuItem.Submenu` abre níveis com popover nativo, ajusta o lado ao espaço disponível e devolve o foco ao voltar | Dois níveis em LTR e RTL a 390 px, visibilidade, Escape e separação entre ramo e comando |
| NV15 | O menu de contexto exigia filhos já disponíveis | `ContextMenuItem.LoadChildrenAsync` recebe cancelamento e tem precedência sobre filhos estáticos. A lista rola para acompanhar o foco | Toque emulado seguido por teclado, falha, retorno, substituição e descarte durante a carga |
| NV16 | Abas fora da área visível dependiam da barra horizontal | `ShowTabList` expõe a lista. `CloseOthersAsync` e `CloseFollowingAsync` respeitam a ordem exibida, as abas protegidas e o primeiro veto | Seleção e retorno do foco, reordenação, veto e desativação da lista |
| NV17 | A trilha exibia todos os níveis. Os exemplos compartilhavam nomes de região | `Compact` recolhe os níveis intermediários abaixo de 32 rem de largura do contêiner. Cada exemplo tem nome próprio | Redimensionamento a 280 px, navegação por link intermediário, nível sem destino e uma única página atual |
| NV18 | A avaliação em repouso não exercitava as opções novas | Cenários de navegador, inspeção de menus abertos e medições repetíveis | `NavigationDepthBrowserTests` e `scripts/measure_navigation_depth.py` |

A falha de NV13 foi reproduzida pela entrega controlada de uma atualização antiga depois de Home. A revisão é conferida no navegador e na chegada ao .NET. O método anterior `SetTreeViewport(int)` continua disponível. A reprodução isola uma condição de corrida, mas não estabelece a causa da ocorrência histórica no WebKit.

## Protocolo de comparação

Publicar as duas revisões de Forneria.Demo.Wasm em Release em diretórios distintos. Preparar cada wwwroot com `scripts/prepare_github_pages.py` para `/Omni.Blazor`. Usar Python com Playwright e Chromium instalado. Os dois primeiros argumentos são os diretórios wwwroot preparados e o terceiro é o arquivo local do axe-core 4.10.3.

```powershell
python -B scripts/measure_navigation_depth.py $nv12 $nv18 $axe docs/auditoria/navigation-nv18.json
```

A publicação local usou o mesmo ambiente sem a carga opcional `wasm-tools`. Os tempos de abas são de dez pares alternados de 50 eventos sintéticos em uma barra RTL de 180 px. O TreeGrid usa 20 percursos após dois de aquecimento, com End, seta para a esquerda e Home. Cada percurso exige o foco nas linhas 5001, 4992 e 2. O tempo inclui a automação Playwright e as esperas pelo foco. As medianas descrevem esta execução local.

## Resultados em Chromium 160.0.8195.19

As medições de tempo foram feitas antes dos ciclos de abertura. Cada linha corresponde a uma execução independente. O número de ciclos identifica a execução e se aplica apenas aos menus e à lista de abas.

| Dados | Abas NV12 → NV18 em ms | TreeGrid NV12 → NV18 em ms | Heap JS inicial / intermediário / final em bytes |
| --- | --- | --- | --- |
| [200 ciclos](navigation-nv18.json) | 3,80 → 3,80 | 38,80 → 37,20 | 5.469.952 / 6.072.248 / 6.418.448 |
| [1.000 ciclos](navigation-nv18-1000.json) | 3,60 → 3,70 | 39,45 → 42,25 | 5.469.736 / 6.861.596 / 7.289.300 |
| [3.000 ciclos](navigation-nv18-3000.json) | 3,75 → 3,75 | 39,60 → 45,75 | 5.479.436 / 7.459.644 / 7.939.180 |

Como as rodadas sequenciais variaram, a [comparação adicional](navigation-nv18-tree.json) alternou a ordem de execução das revisões em dez pares com `--tree-pairs 10`. Em 200 percursos por versão, a mediana global passou de 41,55 para 43,40 ms (+1,85 ms, ou 4,5%). NV18 foi mais lento em oito dos dez pares. A mediana das diferenças entre as medianas de cada par foi +2,95 ms. As duas versões mantiveram 12 linhas na janela final. Convém acompanhar esse custo e separar a latência da automação do tempo de renderização antes de atribuí-lo à revisão da janela.

No menu de contexto de NV15, uma medição intermediária em 390 × 580 px mostrou que recalcular a altura após End reduzia `scrollTop` de 402 para 187 px. O comando Filial 20 continuava focado fora da região visível. Ao preservar a rolagem durante a medição temporária da altura, três redimensionamentos seguidos mantiveram 402 px. O teste exige pelo menos 95% do comando visível após recalcular a posição.

A lista de abas e o menu com dois níveis são novos em NV18. A referência de memória é o estado após aquecimento em cada execução. Nos três pontos de cada rodada os ramos fecharam por completo e mantiveram 28 ouvintes globais. Na lista de abas, os contadores do Chromium permaneceram em 72 ouvintes. A variação de nós foi 0, 0 e −41 nas três rodadas. Após coleta forçada com CDP, nenhuma referência fraca apontou para um menu ainda vivo. Na rodada mais longa o heap JS cresceu 2.459.744 bytes, dos quais 479.536 na segunda metade. A instrumentação também mantém uma referência fraca por ciclo. O resultado não demonstra estabilização do heap nem isola consumo do runtime .NET.

Para repetir as duas extensões, acrescentar `--cycles 1000` ou `--cycles 3000` ao comando e usar um caminho de saída distinto. Nas rodadas longas o servidor estático registrou timeouts de conexão. As interações e coletas terminaram e o script retornou zero.

## Validação

- axe-core encontrou `landmark-unique` na página de Breadcrumb em NV12. Em NV18, zero violações e zero regras incompletas nas cinco páginas em repouso e nos quatro estados abertos de menu, contexto, abas e trilha. O toque foi emulado. Não houve homologação com leitores de tela ou aparelhos físicos.
- 3.606 testes passaram em `Omni.Blazor.Tests` em Release. ApiCompat comparou a DLL com a de NV12 sem detectar quebra. O manifesto foi regenerado. A verificação de formatação terminou com código zero e aviso de carregamento do workspace.
- 96 testes de navegador em cada combinação de Server com Chromium, Firefox e WebKit. Outros 95 por navegador em WebAssembly com Chromium e Firefox. Total de 478 aprovações. A matriz inclui as suítes NavigationDepth, NavigationWorkspace, NavigationRegression, NavigationFocus, FundamentalControls, OverlayInteraction, OverlayEdge e OverlayLifecycle, a janela virtual de TreeGrid e, em Server, seleção e colagem no DataGrid.
- Passaram as verificações de segurança assíncrona, tokens, literais de localização e espaços em branco. A cobertura local dos navegadores é direcionada aos fluxos descritos.
