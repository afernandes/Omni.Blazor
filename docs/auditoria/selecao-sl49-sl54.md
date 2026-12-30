# Seleção — SL49 a SL54

A referência é SL48 (`17579b4`). As mudanças preservam o contrato público. O exemplo em `/showcase/select` usa a biblioteca e não exige a ativação do Playground.

## Resultados por lote

| Lote | Antes | Depois e cobertura |
| --- | --- | --- |
| SL49 | A comparação anterior do AutoComplete misturava digitação, provedor, coleta de lixo e renderização. | O teste aquecido intercala blocos de 30 entradas com 30 renderizações sem consulta. Cronometra a criação da página, conta chamadas e renderizações e lê o tempo de pausa do GC. |
| SL50 | Em 40 ciclos por controle, AutoComplete, Select e MultiSelect mantinham a última referência de uma página remota após fechar. Não houve retenção crescente das 40 páginas. | Zero das 40 referências monitoradas ficou viva em cada controle. Os testes usam uma referência fraca por página de 500 itens, fora da janela montada, e mantêm o componente vivo durante a coleta. A seleção remota preserva o rótulo de Bruno com zero chamadas adicionais de resolução. |
| SL51 | Uma validação pendente voltava a selecionar 100 resultados após limpeza ou substituição externa das chaves. | Os três testes passaram a registrar zero eventos de seleção obsoleta. Cobrem o botão de seleção global, a restauração programática e a limpeza enquanto a validação aguarda. A edição externa cancela o token e conserva o valor novo no EditContext. |
| SL52 | Em condições normais a última opção recebia o clique. Com o contêiner limitado a 128 px, rolagem e recorte de pintura, a parcela visível era zero nos três casos. | O MultiSelect usa a camada superior do navegador onde há suporte a popover e acompanha mudanças de tamanho. O observador é removido ao desregistrar. Os testes usam uma célula do OmniDataGrid diretamente na página, em janela modal e no painel lateral do DialogService. Verificam visibilidade, clique na última opção, seleção, Escape, foco e preservação do contêiner. |
| SL53 | O alinhamento físico à esquerda falhou em RTL no Select e no AutoComplete. A opção ativa dependia da mudança de fundo. | O texto segue o início lógico. Em cores forçadas há contorno interno de 2 px para a opção ativa. O teste percorre os dois temas e as três densidades a 390 px e verifica o contorno quando a emulação de cores forçadas é suportada. |
| SL54 | A família precisava de uma nova verificação integrada após a correção dos ciclos e da validação. | Testes de componentes, navegadores, contraste, catálogo e medições consolidados abaixo. |

## Medição do AutoComplete

O teste `Search_WarmedRemoteWindowSL49_SeparatesProviderAndRenderCosts` usa uma página de mil strings pré-construídas, total declarado de 100 mil, sem espera de rede, com debounce zero. Cada processo faz dez pesquisas de aquecimento e cinco blocos de cada fase, com 160 chamadas de provedor ao todo e no máximo 38 opções montadas. A fase de renderização pede uma nova renderização pelo bUnit sem disparar evento de entrada. O contador de alocação e o de pausa são do processo inteiro.

Os [dados de cada bloco](selecao-sl49-sl54.csv) vêm de seis pares de processos Release, alternando a ordem das DLLs e mantendo o mesmo assembly de teste. Para reproduzir, copie a saída de Omni.Blazor.Tests para duas pastas e substitua somente Omni.Blazor.dll. Execute o teste via dotnet vstest com saída detalhada, começando por SL48 nos pares ímpares e SL54 nos pares pares. As medianas abaixo consideram 30 blocos por fase e versão.

| Fase | Versão | Mediana (ms) | Mín.–máx. (ms) | Provedor (µs) | Pausa do GC (µs) | Bytes alocados |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Entrada | SL48 | 147,699 | 104,932–262,915 | 6 | 4.125 | 29.913.200 |
| Entrada | SL54 | 143,716 | 104,020–308,325 | 6 | 4.045,5 | 29.916.524 |
| Renderização | SL48 | 18,507 | 12,974–38,293 | 0 | 0 | 4.992.152 |
| Renderização | SL54 | 18,159 | 13,245–46,454 | 0 | 0 | 4.991.836 |

As faixas se sobrepõem amplamente. A diferença de 3,983 ms na mediana de entrada não demonstra aceleração. A diferença de alocação nessa fase foi de 3.324 bytes por 30 entradas, cerca de 0,011%. O provedor em memória consome uma parcela pequena no cenário medido. A entrada inclui o despacho pelo bUnit, o processamento do componente e a atualização da árvore. A fase de renderização serve de referência independente. Subtrair os tempos não isolaria o custo da pesquisa nem estimaria a latência de uma rede real.

## Validação de SL54

No WebKit com Blazor Server, a seta para baixo durante a abertura do AutoComplete podia levar o índice ativo a −1. O teste `ArrowDown_PendingAutoCompleteRegistrationSL54_KeepsFirstOptionActive` segura o registro do clique externo até a tecla ser processada. Antes, a lista abria sem opção ativa. Agora, enquanto não há opções, a tecla preserva o índice inicial. O teste verifica a primeira opção ativa, a referência ARIA e a seleção com Enter.

- A suíte .NET em Release passou com 3.549 testes, sem falhas nem testes ignorados.
- ApiCompat passou contra SL48. O catálogo regenerado manteve os mesmos 3.330 pares de componente e parâmetro, incluindo tipo, obrigatoriedade e valor padrão. Os arquivos de catálogo não mudaram.
- As verificações de operações assíncronas, literais de localização, tokens e rotas do catálogo passaram.
- Na primeira matriz, os 47 testes passaram em Chromium e Firefox com Server e WebAssembly. Firefox com WebAssembly precisou de uma repetição após travamento do processo de teste. No WebKit com Server, 46 de 47 passaram antes da correção do AutoComplete. Após a correção, foram repetidos os cinco cenários de SL52 e SL53 nas quatro primeiras configurações, com 20 aprovações.
- Uma repetição em WebKit revelou intermitência no atalho de favoritos de SL42. O teste encontrou a saída vazia após a pesquisa. A causa original não foi isolada. Exigir foco na pesquisa após abertura por clique mostrou-se incorreto. O teste passou a clicar no atalho dentro do painel já aberto (`:popover-open`) e a verificar a seleção antes e depois da busca, sem repetir o clique nem aumentar o tempo limite. A versão final do teste passou isoladamente nas cinco configurações e a bateria completa no WebKit com Server passou em 47 de 47 casos.
- Em `/showcase/select`, o axe-core 4.10.3 não reportou violações nem itens para revisão em desktop e móvel com toque emulado na publicação local. A verificação de contraste mediu 287 elementos e excluiu dois em cada combinação de tema claro ou escuro com repouso, hover, foco e ativação. Não houve achados nas 2.296 medições.
- A publicação WebAssembly local ocorreu sem as otimizações opcionais do workload wasm-tools. A validação automatizada não incluiu dispositivo físico, leitor de tela ou serviço remoto autenticado. O Playground permanece pausado.
- O dotnet format dos arquivos C# alterados retornou código zero com aviso de carregamento da solução. A verificação final específica do projeto de navegadores também retornou zero.
