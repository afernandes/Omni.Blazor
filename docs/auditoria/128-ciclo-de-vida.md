# 128 · Descarte de componentes e operações pendentes

## O que foi reproduzido

| Área | Falha | Correção e cobertura |
| --- | --- | --- |
| Viewport | Quando o componente saía antes da resposta de `subscribeViewport`, o serviço ainda mantinha um assinante. Uma desconexão antiga também podia interferir na nova. | [Testes do viewport](../../test/Omni.Blazor.Tests/Components/Layout/ViewportLifetimeTests.cs) verificam a remoção imediata em OmniDrawer, OmniSplitView, OmniHidden, OmniBreakpointProvider e OmniParallax. Cada grupo de assinantes usa uma chave própria. O último descarte inicia a desconexão. |
| Notificações de tamanho | Uma mudança aninhada podia entregar a largura antiga depois da nova. A lista copiada para envio ainda incluía componentes removidos por outro callback. | A revisão do evento interrompe a entrega obsoleta. O descarte remove o callback. Durante a desconexão, o receptor permanece inerte até a liberação da referência .NET. |
| OmniDrawer | O registro do menu podia terminar depois da remoção do drawer. | O teste retarda o registro e exige uma única chamada de remoção mesmo com dois descartes. |
| OmniCarousel e OmniParallax | Uma referência JavaScript recebida após o descarte ficava sem dono. O carrossel podia emitir eventos de seleção após o descarte. | [Testes dos componentes visuais](../../test/Omni.Blazor.Tests/Components/Display/DisplayLifetimeTests.cs) verificam a liberação no JavaScript e no .NET, o avanço usado pelo timer, a rolagem e o descarte durante a seleção. |
| OmniNotificationCenter | Uma exceção do provedor durante o cancelamento interrompia a próxima carga ou o descarte. Uma consulta previamente cancelada ainda acionava o provedor. | [Testes de notificações](../../test/Omni.Blazor.Tests/Components/Display/NotificationLifetimeTests.cs) verificam recuperação, descarte reentrante e cancelamento anterior à consulta. Exceções de callbacks de cancelamento são registradas. |
| OmniCommandPalette | Atalhos e entradas tardias podiam reabrir a paleta ou reiniciar a busca após o descarte. | [Testes da paleta](../../test/Omni.Blazor.Tests/Components/Overlay/CommandPaletteLifetimeTests.cs) verificam que o registro tardio é removido e a entrada é ignorada. |

## Evidências e limites

- 24 casos bUnit adicionados. Foram verificados 161 casos direcionados e 2.784 testes da suíte Omni.Blazor.Tests em Release, todos aprovados.
- O [teste de navegador](../../test/Omni.Blazor.BrowserTests/JsModuleBrowserTests.cs) usa o módulo real com receptores de teste. Redimensiona a janela, remove o último assinante, altera a largura sem listener, reconecta e verifica o retorno à largura anterior. Essa proteção passou com o JavaScript existente.
- O teste do carrossel exercita o avanço por chamada direta, sem depender de tempo de relógio. Os testes controlam o término das operações e observam contagens, referências e callbacks. Eles não medem o consumo de memória de um circuito de longa duração.
- O gerador de manifesto não produziu mudanças nos três arquivos de catálogo. A ampliação do Playground continua pausada.
- Build Release do Server e do projeto de navegador sem erros nem avisos. A verificação de formatação dos arquivos C# alterados passou com aviso de carregamento do workspace.
- Dez cenários Playwright passaram em Chromium, Firefox e WebKit para Server e WebAssembly, totalizando 60 execuções. O filtro incluiu JsModuleBrowserTests, Carousel, ResponsivePreview, HotkeysBrowserTests e Activate_CommandPalette. A publicação WebAssembly local usou a base /Omni.Blazor/ sem o workload opcional wasm-tools.
