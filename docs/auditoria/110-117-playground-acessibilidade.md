# Lotes 110 a 117 · Playground, memória e acessibilidade

## Lote 110 · Ouvintes após fechar diálogos e painéis

O [perfil do Chromium](evidencias/evolucao/retencao-110.json) registra contadores globais, inventários de eventos em `window` e `document` e referências fracas às raízes fechadas. Rode `python scripts/overlay_retention.py <wwwroot> <saida.json> --cycles 250` com o site preparado em `/Omni.Blazor/`.

A página de controle tem apenas um botão. Ao reproduzir o clique, a avaliação do elemento pelo Playwright e Escape, apareceram os mesmos 13 ouvintes em `window` que nas páginas do diálogo e do painel. Entre eles está `__playwright_global_listeners_check__`. O conjunto permaneceu estável até o fim. O verificador agora acusa crescimento contínuo por evento, mesmo se outro tipo diminuir.

Nenhuma raiz fechada permaneceu alcançável nas coletas dos ciclos 125 e 250. A contagem de nós variou em zero para o diálogo e seis para o painel. A memória JavaScript cresceu cerca de 1,5 MB por cenário. O controle explica a variação observada de ouvintes. A medição não exclui retenção de outros objetos ou de memória gerenciada.

## Lotes 111 a 115 · Prévias e cobertura

| Lote | O que experimentar |
| --- | --- |
| 111 | Selecione um arquivo local em FileUpload, digite com VirtualKeyboard e altere as opções de RecurrenceEditor. A demonstração de arquivos registra a quantidade selecionada e não envia o conteúdo. |
| 112 | Envie uma mensagem local em Chat, selecione OptionCard e altere o conteúdo e a composição em CardBody e CardGroup. |
| 113 | Acione pedidos em MenuBar, PanelMenuSection, PanelMenuItem e MenuSeparator e verifique a ação no histórico. |
| 114 | Em CardGroup, aplique uma lista separada por ponto e vírgula e alterne o destaque. A prévia descarta duplicatas e trata marcação como texto. O histórico mantém até cinco eventos por seleção. |
| 115 | Consulte `backlog.byCategory` no [resumo](evidencias/evolucao/resumo-117.json) para localizar cada prévia sob demanda e a rota correspondente. As listas de adições e perdas comparam identidades com a referência do lote 107. |

Das 219 entradas do catálogo, 133 têm prévia direta e 86 usam a demonstração sob demanda. São 102 exemplos compilados. A [conferência do editor](evidencias/evolucao/playground-117.json) cobre 2.081 membros e 1.341 editores automáticos. Os demais membros aparecem na documentação de API e podem exigir código. A presença de um editor não comprova que cada combinação possível de parâmetros foi exercitada.

## Lote 116 · Homologação assistiva parcial

O [roteiro humano](95-homologacao-assistiva.md) permanece aberto nas 21 rotas para NVDA, VoiceOver e toque físico. No Chromium a 360 px com toque emulado, o axe identificou áreas de rolagem sem foco no DataFilter e no Splitter. A tabela de pessoas e os dois exemplos de código receberam regiões nomeadas, verificadas por Tab e Shift+Tab. A [repetição](evidencias/evolucao/toque-116.json) passou nas 21 rotas. O fluxo visual falha se faltar alguma rota, se a execução tiver erro ou se houver violação.

## Lote 117 · FileManager

A auditoria detectou contraste de 3,53 para 1 quando a criação de pasta e o envio de arquivos já estavam habilitados e a opacidade ainda estava em 50%. A ferramenta também encontrou o indicador de carregamento dentro da grade sem linhas. A barra agora usa cor de texto secundária e borda tracejada nos controles inativos. A grade só recebe o papel e a contagem de linhas quando há itens. O estado ocupado é expresso por `aria-busy` com valor textual explícito.

A repetição em dez instantes de carregamento passou após a correção. A regressão bUnit cobre carregamento e grade preenchida. O teste no navegador verifica o estado disponível e a opacidade dos controles.

## Lote 117 · Descarte do Chat

Na primeira execução remota com a correção do FileManager, a troca de OptionCard para CardBody após passar por Chat não atualizou o trecho Razor. O log remoto não identificou a exceção de origem. Um teste isolado reproduziu uma falha de ciclo de vida que pode interromper essa sequência. O Chat descartava a referência .NET antes de concluir o registro assíncrono da tecla Enter.

A inicialização agora mantém a referência até o fim do registro. Se o componente já saiu da tela, ele remove o ouvinte uma única vez e libera a referência. Entradas tardias são ignoradas. A regressão de navegador segura a importação de `omni-data`, troca a prévia, libera a importação e confirma que enviar com Enter funciona depois de reabrir o Chat.

## Verificações

- Passaram 2.702 testes da biblioteca, 35 testes dos scripts, 28 dos utilitários de publicação e dois dos comparadores visuais.
- Os 96 cenários de Playground, acesso direto e revisão de acessibilidade passaram em Server com Chromium e em WebAssembly com Chromium, Firefox e WebKit. Foram 384 execuções.
- A revisão `890489f` passou no axe 4.10.3 em 134 rotas, 133 prévias e 25 estados dinâmicos. Passaram as verificações das 44 rotas de layout, das 70 amostras em ambos os temas, das 12 comparações visuais e dos [166 cenários de zoom](evidencias/evolucao/zoom-117.json). O resultado automático não encerra as revisões humanas.
- Os [perfis de desempenho](evidencias/evolucao/desempenho-117.json) incluem 30 ciclos do Playground e 15 de navegação. Os sete limites foram respeitados. O percentil 95 foi de 247,68 ms na grade e de 83,57 ms nas abas. Outras suítes estavam em execução na máquina.
- A verificação de espaços em branco pelo `dotnet format` terminou com código zero e aviso de carregamento do workspace. A publicação WebAssembly local usou o SDK disponível sem o workload opcional de otimização `wasm-tools`.

## Preparação da versão

O [ensaio remoto](https://github.com/afernandes/Omni.Blazor/actions/runs/49307799340) gerou `0.12.1-alpha.0.34` a partir de `890489f`. MinVer determinou a numeração de teste. O fluxo pulou a publicação no NuGet e no GitHub Packages e a criação de GitHub Release. O conteúdo de produto dessa revisão é o mesmo do fechamento do lote. A consolidação posterior inclui o teste de importação pendente no navegador, automação, referências e documentação.

No GitHub passaram 233 testes de navegador. O teste exclusivo do catálogo estático foi ignorado no host Server. Na primeira verificação local ele detectou a ausência de `llms.txt` no diretório temporário. Após executar a etapa de cópia dos três catálogos definida em `pages.yml`, o teste passou no site estático local.

Os oito pacotes e oito arquivos de símbolos passaram na conferência de integridade. Os seis hashes disponíveis no relatório conferem. A compatibilidade binária e o consumidor passaram. A comparação acumulada com `v0.12.0` encontrou 166 adições, nenhuma remoção e a alteração de `--omni-fg-soft`. A revisão desse token e a avaliação humana pendente devem constar da decisão de lançamento.
