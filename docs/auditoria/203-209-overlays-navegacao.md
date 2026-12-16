# Lotes 203 a 209 — sobreposições e navegação

Auditoria de 16/12/2026 sobre a base do PR #145. Playground pausado. As mudanças mantêm os parâmetros públicos existentes.

## Evidências e regressões

| Lote | Comportamento anterior | Resultado e cobertura |
| --- | --- | --- |
| 203 | O diálogo pai retomava o foco ao abrir o filho. Escape podia chegar ao diálogo antes do popover interno. | A pilha registra o filho antes de focá-lo. Escape fecha primeiro o popover interno, depois o externo e por fim o diálogo. `OverlayInteractionBrowserTests` verifica essa ordem e a restauração do foco nas duas ordens de fechamento. |
| 204 | Um popover de 300 × 222 px ficava cortado em contêineres aninhados com 180 × 140 px disponíveis. | A interseção das áreas de recorte deixa 164 × 124 px úteis com margem de 8 px. O painel oferece rolagem e volta ao tamanho original ao ampliar o espaço. `Popover_NestedClippingContainers_StaysInsideIntersectionAndRecoversOnResize` verifica os três efeitos. Mantidos os cenários de tooltip nas datas anotadas dos dois seletores. |
| 205 | O Drawer mantinha assinaturas definidas na inicialização após mudança de variante, breakpoint ou fechamento automático. | `OmniDrawerTests` cobre as mudanças em execução e o fechamento por navegação. A assinatura de viewport é liberada ao sair de Responsive. |
| 206 | O menu não coordenava o foco de teclado e podia percorrer itens indisponíveis. Havia regiões de navegação sem nomes distintos. | `OmniMenuTests` e `Menu_KeyboardInPopover_SkipsDisabledItemsAndWraps` cobrem descarte, entrada por Tab, setas circulares, Home, End e retorno ao gatilho. MenuBar e PanelMenu têm regiões identificáveis. |
| 207 | Reutilizar a mesma mensagem em uma notificação persistente e outra temporizada permitia cancelar o temporizador errado. | Cada ocorrência tem identidade e duração próprias. `NotificationServiceTests` e `OmniNotificationHostTests` cobrem expiração, descarte, repetição, duração inválida, nome de fechamento e papéis de anúncio. |
| 208 | Accordion ignorava o recolhimento externo, o cabeçalho da aba continuava com o título anterior e o Stepper parava em etapas desabilitadas. | `OmniAccordionItemTests` verifica recolhimento e conteúdo inerte. `OmniTabsTests` verifica atualização de título e ícone. `OmniStepperTests` cobre avanço e retorno entre etapas disponíveis. O seletor compacto usa um grupo de botões. |
| 209 | Quatro das 12 rotas tinham violações do axe. Além dos menus e do Stepper, o exemplo do Drawer tinha problemas de hierarquia, regiões, agrupamento e contraste de 3,18 para 1. | `OverlayAccessibilityBrowserTests` verifica as 12 rotas a 1280 × 800 em tema claro e 360 × 800 em escuro, com axe e tolerância de 1 px de transbordamento horizontal. `Drawer_NarrowViewport_KeepsVariantSelectorReachable` percorre as quatro variantes. |

## Medições complementares

Em Chromium com toque emulado a 360 × 800, nos dois temas, a largura do conteúdo coincidiu com a largura disponível em Persistent (174 px), Mini (299 px), Temporary e Responsive (360 px). Antes do ajuste do espaçamento da grade, Persistent ocupava 188 px para 174 px disponíveis. A varredura de contraste do catálogo não encontrou ocorrências nas 134 rotas verificadas.

Os testes de pilha e recorte montam elementos controlados no navegador e executam o módulo real. O teste de Escape usa um receptor simulado para registrar a ordem das chamadas. O menu, os seletores de data e o Drawer usam páginas do showcase. A verificação automática não inclui leitor de tela ou dispositivo físico.

## Validação local em Release

- Biblioteca com 2.910 testes aprovados, gerador de catálogo com 66, scripts com 36 e verificações visuais dos scripts com 3. Os controles de tokens, literais e segurança assíncrona passaram. O formatador sinalizou avisos de carregamento do workspace e terminou com código zero nos arquivos C# alterados.
- Na primeira execução da suíte da biblioteca, `ResetViewStateAsync_SaveInFlight_RemovesAfterSave` falhou. O grupo de persistência passou em cinco repetições isoladas (25 execuções) e as execuções completas posteriores passaram. A causa da intermitência permanece em aberto.
- O filtro de navegador reuniu `OverlayInteractionBrowserTests`, `OverlayAccessibilityBrowserTests`, `Hover_AnnotatedDate`, `Dialog_KeyboardDismissal`, `Drawer_ChangeVariant`, `Tabs_ManualActivation`, `DataGridFormBrowserTests` e `Minimap_ResponsiveCanvas`.
- Chromium Server, WebKit Server e Chromium WebAssembly passaram nos 30 cenários por ambiente.
- No Firefox 159 do Playwright no Windows, 29 de 30 passaram. Em `DataGridFormBrowserTests.cs:97`, o processo da página encerrou durante a execução do axe sobre o editor “Novo cliente”. A falha também ocorreu com o módulo de overlays do PR #145 injetado no host atual e em uma sondagem isolada com a regra `aria-allowed-role`. Isso não determina a causa do encerramento. Com Firefox 162 em ambiente isolado, os mesmos 30 testes passaram. Nenhuma regra foi desabilitada e a versão do projeto foi mantida.
