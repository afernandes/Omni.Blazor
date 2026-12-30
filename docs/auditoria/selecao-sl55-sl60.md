# Seleção — SL55 a SL60

Referência de comparação SL54 (`9a4ab49a`). Nenhum parâmetro público foi adicionado. O Playground permaneceu pausado.

## SL55 — Favoritos durante a abertura

O MultiSelect podia exibir o painel antes da chamada que o posiciona na camada superior do navegador. Em navegadores com suporte a `:popover-open`, o CSS agora oculta o painel enquanto falta o atributo `popover`. A regra fica restrita ao painel diretamente associado ao MultiSelect. Sem suporte à camada superior, o posicionamento anterior continua disponível.

O teste `Open_DelayedFavoritePanelSL55_OnlyExposesPositionedShortcutAndPreservesSearch` reproduz a fase anterior ao registro com uma cópia do painel renderizado, removendo os atributos que o módulo define. No Chromium, o atalho ficou visível e com eventos de ponteiro habilitados em **5 de 5 quadros antes e 0 de 5 depois**. O teste clica no favorito real e pesquisa imediatamente por “cafe”, sem esperar a atualização da saída. A seleção deve manter “Mel” e destacar dois resultados. Essa simulação controla a ordem dos eventos. Não mede a latência do SignalR nem prova a causa única da intermitência observada em SL54.

## SL56 — Provedor trocado durante a pesquisa

Ao limpar a seleção global, o MultiSelect aguardava o callback de alteração. Se o provedor mudasse nesse intervalo, a operação antiga podia consultar de novo a primeira página mesmo com a mesma pesquisa. O teste bUnit bloqueia a notificação, troca a fonte, carrega a segunda página e só então libera a notificação.

- Antes, as chamadas tinham deslocamentos `[0, 1, 0]`. A última substituía as páginas já carregadas.
- Depois, a retomada valida a versão da requisição. Os deslocamentos são `[0, 1]` e as duas opções da nova fonte ficam disponíveis.

## SL57 — Rótulo remoto e chave externa

O teste altera a coluna usada como chave depois de selecionar “Ana”. O valor vinculado permanece “A”, que passa a identificar “Carla”. O Select mostrava “Ana” mesmo depois de receber a nova resolução. Agora revalida o item salvo com o seletor vigente. A saída passa a ser “Carla” e há apenas uma notificação de edição, a da seleção inicial.

## SL58 — Zoom, rolagem e redimensionamento

Os retângulos do DOM usam pixels da janela. As dimensões CSS do painel herdam o zoom acumulado. O módulo converte as coordenadas e os limites para o sistema do painel, incluindo o modo adaptativo. O teste integrado abre uma célula real na grade, aplica zoom de 125%, rola o contêiner e redimensiona a janela.

Medição isolada no Chromium com a folha da biblioteca, um botão em um contêiner de 250 px e o módulo `omni-overlay.js`. A diferença horizontal é a posição esquerda do painel menos a da âncora. A distância vertical é o topo do painel menos a base da âncora. O espaçamento solicitado é de 4 px.

| Zoom CSS | Horizontal antes (px) | Horizontal depois (px) | Vertical antes (px) | Vertical depois (px) |
| ---: | ---: | ---: | ---: | ---: |
| 80% | −40,00 | 0,00 | −24,64 | 4,17 |
| 100% | 0,00 | 0,00 | 3,70 | 3,70 |
| 125% | 78,75 | 0,50 | 59,38 | 3,63 |
| 150% | 187,50 | 0,00 | 137,56 | 3,56 |

## SL59 — Descarte no navegador

Em 200 registros, 100 seguiram o cancelamento explícito e 100 tiveram o elemento removido diretamente. A instrumentação do ResizeObserver registrou 100 observadores pendentes após um quadro antes da correção. O registro compartilhado agora detecta a remoção da âncora mesmo quando o Blazor já perdeu a referência ao elemento. Ele ignora elementos movidos e ainda conectados e desliga a observação ao esvaziar o registro. Após a correção, a contagem cai de 100 para zero em um quadro. A medição conta observadores, sem estimar o tamanho do heap.

## SL60 — Integração e regressão

A primeira regra para ocultar o painel interferiu com o foco em movimento reduzido. Na versão final, o painel sai do layout até a abertura. A navegação por teclado acompanha a mudança do atributo `popover` e só move o foco se o acionador ainda o possuir. A regressão adia a abertura por um quadro e verifica duas situações, com e sem mudança de foco pelo usuário.

Na grade, o teste aguarda a existência da área rolável antes de definir a rolagem. O cenário mede a posição final com rolagem real, inclusive no WebKit, que nessa execução aplicou o zoom sem expor `currentCSSZoom`. Nesse caso o módulo calcula o produto dos valores CSS dos ancestrais.

### Medições de desempenho

O mesmo teste aquecido de SL49 executou em oito pares de processos Release, alternando a ordem das DLLs de SL54 e SL60. A pasta dos testes e o assembly de teste foram copiados da referência SL54. Apenas a DLL da biblioteca mudou. Em cada processo houve dez entradas de aquecimento e cinco blocos de 30 operações para cada fase. Os [160 blocos](selecao-sl55-sl60.csv) incluem os quatro primeiros pares e quatro pares adicionais coletados devido à dispersão inicial. A tabela traz a mediana de 40 blocos por versão e fase.

| Fase | Versão | Tempo (ms) | Mín.–máx. (ms) | Provedor (µs) | Pausa do GC (µs) | Bytes alocados |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Entrada | SL54 | 91,740 | 68,722–138,197 | 7 | 3.112 | 29.911.952 |
| Entrada | SL60 | 92,815 | 62,964–137,395 | 7 | 3.026 | 29.911.952 |
| Renderização | SL54 | 14,346 | 10,421–23,436 | 0 | 0 | 4.992.144 |
| Renderização | SL60 | 13,687 | 11,115–21,550 | 0 | 0 | 4.989.640 |

A mediana de entrada aumentou 1,17% e a de renderização diminuiu 4,59%. A mediana de entrada de SL60 foi menor em cinco dos oito pares. A dispersão não permite concluir que houve uma mudança consistente de velocidade. O ensaio cobre o AutoComplete com provedor em memória e bUnit. Não mede o custo do layout do navegador, do SignalR ou de um servidor de dados. As alocações e as pausas do GC são do processo.

### Verificações finais

- Suíte .NET em Release com 3.551 testes aprovados, nenhum ignorado. As duas regressões bUnit de SL56 e SL57 falharam contra a versão anterior e passaram após a correção.
- 15 cenários por configuração, todos aprovados na rodada final. Blazor Server com Chromium, Firefox e WebKit. WebAssembly publicado localmente com Chromium e Firefox. Total de 75 execuções. Incluem atalhos, foco, RTL, painel adaptativo, grade, diálogo, painel lateral, zoom e descarte.
- ApiCompat passou contra a DLL de SL54. O catálogo regenerado manteve 3.330 pares de componente e parâmetro. Os três arquivos gerados ficaram idênticos. Verificações de segurança assíncrona, tokens, literais e rotas aprovadas. O dotnet format dos arquivos C# alterados retornou zero com aviso de carregamento da solução.
- Em `/showcase/select`, o axe-core 4.10.3 não apontou violações ou itens de revisão em desktop e móvel com toque emulado. O contraste teve 287 elementos medidos e dois excluídos em cada combinação de dois temas e quatro estados, sem achados nas 2.296 medições.
- A publicação local não utilizou as otimizações opcionais do workload wasm-tools. A auditoria não cobriu leitor de tela, aparelho físico nem zoom por gesto. O teste de zoom usa a propriedade CSS.
