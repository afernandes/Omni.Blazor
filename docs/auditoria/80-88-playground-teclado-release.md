# Lotes 80 a 88 · Playground, teclado e ensaio de versão

## Mudanças para quem usa o Playground

O catálogo mantém 219 componentes. Desde o [lote 79](79-homologacao-previas.md), as prévias diretas passaram de 83 para 98. Os outros 121 componentes continuam com demonstração sob demanda. A [matriz de cobertura](evidencias/evolucao/playground-88.json) registra 1.618 membros e 1.024 controles automáticos. Há 67 exemplos compilados com Razor e C# separados.

| Lote | Escopo | O que os testes exercitam |
| --- | --- | --- |
| 80 | DescriptionList, Result e Icon | Alteração de títulos e ícones |
| 81 | PanelMenu e ToolBar | Execução de comandos e atualização do histórico |
| 82 | CheckBoxList e Radio | Seleção, limpeza e restauração |
| 83 | Spreadsheet e TreeItem | Saldo calculado por fórmula e filhos da árvore |
| 84 | BottomSheet e MenuItem | Abertura, fechamento e confirmação de ação pelo serviço de diálogos |
| 85 | StreamingText, ThinkingBlock, SuggestionChips e DocumentViewer | Conteúdo local e sugestões sem chamadas a provedores de IA |
| 86 | Editores de documentos, sugestões e árvore | Preservação do último documento válido, destaque de texto e codificação de rótulos |
| 87 | Teclado, foco e rolagem | Trocas repetidas de prévia, contenção e retorno do foco, operação do painel padrão |
| 88 | Regressão, desempenho e preparação da versão | Diálogo e gaveta em desktop, referência de cobertura e ensaio de pacotes |

## Correção na biblioteca

O seletor do ciclo de vida de `OmniBottomSheet` procurava um identificador ausente do DOM. O painel, a gaveta e o diálogo agora expõem uma chave interna comum ao código de foco. O consumidor pode manter seu próprio `id`. O painel modal devolve o foco ao acionador e libera o bloqueio de rolagem que adquiriu. O painel padrão permite navegar fora dele e trata Escape quando o foco está dentro do painel.

As regressões ficam em [OmniBottomSheetTests](../../test/Omni.Blazor.Tests/Components/Overlay/OmniBottomSheetTests.cs) e [PlaygroundBrowserTests](../../test/Omni.Blazor.BrowserTests/PlaygroundBrowserTests.cs). Em uma execução inicial no Server, a troca de TreeItem para BottomSheet excedeu o tempo. O caso isolado passou. Foi acrescentada uma sequência de quatro ciclos com Spreadsheet, TreeItem e BottomSheet, mantendo os tempos de espera originais.

O [primeiro ensaio](https://github.com/afernandes/Omni.Blazor/actions/runs/49191345552) reproduziu o problema. Com a CPU do Chromium limitada a um quarto da velocidade, o log do Server mostrou uma `ObjectDisposedException` em `ConfigureViewportAsync`. A planilha saía do DOM durante a importação do módulo JS e o DataGrid tentava serializar uma referência já descartada. Agora o descarte cancela a observação antes de liberar a referência. [GridColumnWindowTests](../../test/Omni.Blazor.Tests/Components/Data/GridColumnWindowTests.cs) verifica o cancelamento e uma única desconexão. O cenário passou com `OMNI_BROWSER_CPU_THROTTLE=4` e em 120 trocas distribuídas por dez carregamentos com a mesma limitação de CPU.

## Evidências locais

- Passaram 2.696 testes da biblioteca, 25 testes dos scripts e dois testes dos comparadores visuais. Os 48 cenários do Playground e os dois casos adicionais de desktop passaram no Server com Chromium e no WebAssembly com Chromium, Firefox e WebKit, totalizando 200 execuções.
- O [resumo](evidencias/evolucao/resumo-88.json) passou na comparação com a referência do lote 78 antes de se tornar a nova referência da integração contínua.
- O axe 4.10.3 não encontrou violações nas 134 rotas, na tela inicial do Playground, nas 98 prévias e nos 20 estados dinâmicos. As 70 amostras de contraste das 21 rotas em revisão passaram nos temas claro e escuro.
- As 44 rotas de layout passaram em 640 e 320 px da esquerda para a direita e 320 px da direita para a esquerda. As [96 verificações de zoom](evidencias/evolucao/zoom-88.json) cobriram 48 componentes a 200% e 400% sem transbordamento horizontal do documento. As 12 comparações visuais registraram 0% de diferença.
- Os [perfis de desempenho](evidencias/evolucao/desempenho-88.json) registram 15 ciclos de navegação e 30 do Playground em Chromium após aquecimento. O percentil 95 foi de 471,23 ms no DataGrid e 117,00 ms nas abas. Os sete limites de navegação foram atendidos. A diferença entre medianas de nós e ouvintes de eventos foi zero nos dois perfis. A amostra curta não exclui vazamentos em uso prolongado.

## Validação humana pendente

As 21 rotas seguem abertas para avaliação humana. Conferir anúncios de abertura e fechamento, ordem de leitura, nomes e retorno ao acionador com NVDA e VoiceOver. Em dispositivos físicos, verificar toque, arraste e rolagem do painel e do conteúdo atrás dele. Os testes automatizados verificam a árvore de acessibilidade e a interação por teclado, sem comprovar os anúncios dos leitores de tela.

## Ensaio de versão

O [segundo ensaio](https://github.com/afernandes/Omni.Blazor/actions/runs/49193508150) passou na revisão `83e40a0` com `dry_run=true`. A versão de teste `0.12.1-alpha.0.31` gerou oito pacotes e oito arquivos de símbolos. A integridade dos 16 arquivos foi verificada após o download. O fluxo ignorou as etapas de publicação no NuGet e no GitHub.

A comparação com `v0.12.0` registrou 166 adições ao catálogo, nenhuma remoção e uma alteração no token de cor `--omni-fg-soft`. Esse conjunto inclui alterações anteriores aos lotes 80 a 88. O manifesto permaneceu idêntico ao da integração do lote 79. As verificações de compatibilidade binária executadas passaram. Antes da publicação, revisar o impacto visual do token em aplicações que personalizam o tema.
