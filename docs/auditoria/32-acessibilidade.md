# 32 · Acessibilidade por rota

Em 12/12/2026, a terceira rodada no Chromium encerrou as 214 ocorrências automáticas das 59 rotas afetadas. O site WebAssembly carregou as 131 rotas associadas aos 216 componentes do catálogo. Nenhuma rota foi excluída. A inspeção considera o estado inicial de cada exemplo.

| Medição | Rotas com ocorrências | Pares de regra e elemento |
|---|---:|---:|
| Inicial | 131 | 1.268 |
| [Rodada 1](evidencias/evolucao/acessibilidade-inicial.json) | 79 | 618 |
| [Rodada 2](evidencias/evolucao/acessibilidade-rodada-2.json) | 59 | 214 |
| [Rodada 3](evidencias/evolucao/acessibilidade.json) | 0 | 0 |

O axe-core 4.10.3 avaliou o documento inteiro em pt-BR, a 1366 × 900, com movimento reduzido e as etiquetas wcag2a, wcag2aa, wcag21a, wcag21aa e wcag22aa. A unidade é o par regra e elemento por página. Um mesmo problema do menu pode aparecer em várias rotas. Uma rota pode servir vários componentes. As 131 páginas sem ocorrências automáticas ainda precisam de testes de teclado, leitor de tela, zoom e toque, inclusive nos estados que só aparecem após interação.

## Segunda rodada

As 93 ocorrências de button-name foram resolvidas nas 15 páginas afetadas. As ações de expansão do Gantt e do Pivot informam o estado e identificam o item. O Stepper usa a posição e o título da etapa. Os exemplos de ações por linha identificam o registro. Os nós e caixas de seleção da árvore usam o rótulo visível, e os grupos expandidos pertencem ao nó correspondente.

O ajuste do texto secundário nos temas claro e escuro e das iniciais dos avatares reduziu as ocorrências de contraste de 381 para 117. A alteração de --omni-fg-soft afeta também consumidores que usam a cor padrão. Os testes de navegador verificam os nomes nas 15 rotas e amostras de contraste em AvatarGroup, Stat e Gantt nos dois temas.

## Terceira rodada

1. Ajustamos as cores dos textos de destaque e dos indicadores semânticos, preservando a cor base das paletas. Os links em Markdown ficaram sublinhados para que sua identificação independa da cor.
2. Ligamos os rótulos aos controles, incluindo os campos de validação e tags. Os exemplos de seleção nomeiam o elemento interativo. A busca global expõe a lista somente quando existe uma opção.
3. Os exemplos de uso passaram a agrupar itens em listas. O gerenciador de arquivos expõe células nas linhas. Os botões de escala do Gantt usam aria-pressed.
4. As regiões com rolagem avaliadas recebem foco de teclado. O cartão Kanban que contém ações usa um grupo. Os alvos do agendador e da limpeza do seletor de entidades têm tamanho mínimo de 24 pixels CSS.
5. Os links recolhidos do menu preservam o nome e o seletor de usuário no chat está ligado ao rótulo visível.

O ensaio intermediário encontrou seis ocorrências em quatro rotas. A correção final incluiu os exemplos de tamanho do TagInput, o histórico do FAB e os links no Markdown e no chat.

Uma revisão dos resultados inconclusivos encontrou categorias do menu lateral sem valor ARIA explícito. O Showcase agora informa true ao expandir e false ao recolher. O teste de navegador verifica os dois estados e a reabertura.

Na validação local passaram 2.627 testes da biblioteca, 32 testes dos scripts e 34 testes de acessibilidade no Chromium. As 12 comparações visuais ficaram iguais. O novo modo estrito falhou ao receber o relatório anterior de 214 ocorrências e passou com a publicação final.

Houve timeouts intermitentes ao iniciar o WebAssembly em contextos novos. A suíte aguarda até 45 segundos pelo primeiro título do site preparado, mantendo os limites das interações. Uma execução ainda excedeu esse prazo na paginação. A repetição completa passou com o mesmo código e a mesma configuração. A causa da intermitência permanece em investigação.

## Resultado por regra

| Regra | Inicial | Rodada 1 | Rodada 2 | Rodada 3 |
|---|---:|---:|---:|---:|
| color-contrast | 1008 | 381 | 117 | 0 |
| label | 47 | 47 | 47 | 0 |
| aria-required-children | 17 | 17 | 12 | 0 |
| listitem | 12 | 12 | 12 | 0 |
| scrollable-region-focusable | 10 | 9 | 9 | 0 |
| aria-input-field-name | 6 | 6 | 6 | 0 |
| nested-interactive | 4 | 4 | 4 | 0 |
| target-size | 4 | 4 | 4 | 0 |
| link-name | 2 | 2 | 2 | 0 |
| select-name | 1 | 1 | 1 | 0 |
| aria-required-parent | 42 | 42 | 0 | 0 |
| button-name | 115 | 93 | 0 | 0 |

## Reprodução

Prepare o site WebAssembly seguindo [as instruções do lote 8](31-evolucao.md#regressão-visual-e-desempenho). Execute na raiz do repositório.

~~~powershell
npm install --prefix artifacts/axe --ignore-scripts --no-audit --no-fund axe-core@4.10.3
python scripts/audit_showcase.py artifacts/site/wwwroot artifacts/axe/node_modules/axe-core/axe.min.js --output artifacts/axe-final.json
python scripts/compare_accessibility.py docs/auditoria/evidencias/evolucao/acessibilidade.json artifacts/axe-final.json artifacts/comparison.json --require-clean
~~~

O fluxo Visual regression executa a varredura em PRs que alteram os caminhos monitorados e em execuções manuais. O modo --require-clean reprova qualquer ocorrência, inclusive uma já presente na referência. O comparador rejeita rotas ausentes, erros de medição e divergências de catálogo ou versão do axe. Os seletores das ocorrências ficam no artefato da execução.

## Revisão humana

O axe registrou resultados inconclusivos em 41 rotas. Cada entrada review na matriz identifica as regras que precisam de conferência. Priorizar navegação com NVDA e VoiceOver, foco em conteúdo dinâmico, zoom, toque físico e os estados abertos de menus, diálogos e seletores. A ausência de violações automáticas não certifica conformidade WCAG.

| Verificação inconclusiva | Rotas | Conferência sugerida |
|---|---:|---|
| color-contrast | 19 | Conferir a cor efetiva com transparências e os fundos sobrepostos. |
| aria-valid-attr-value | 10 | Conferir as referências a elementos nos estados aberto e fechado. |
| th-has-data-cells | 9 | Identificar quais células de dados correspondem a cada cabeçalho. |
| target-size | 8 | Verificar área clicável e espaçamento em tela de toque. |
| aria-prohibited-attr | 4 | Verificar a função acessível do elemento e os atributos aceitos. |
| form-field-multiple-labels | 3 | Ouvir o nome anunciado e conferir se os rótulos são complementares. |

Uma rota pode aparecer em mais de uma linha. A correção da categoria do menu reduziu o número de rotas com valores ARIA inconclusivos de 126 para 10.

## Resultado por página

A última coluna conta as regras inconclusivas por página na terceira rodada.

| Rota | Inicial | Rodada 1 | Rodada 2 | Rodada 3 | Revisão |
|---|---:|---:|---:|---:|---:|
| /cadastros/categorias | 32 | 31 | 10 | 0 | 0 |
| /showcase | 7 | 1 | 1 | 0 | 0 |
| /showcase/a11y | 5 | 0 | 0 | 0 | 1 |
| /showcase/accordion | 7 | 2 | 2 | 0 | 0 |
| /showcase/ai-conversation | 4 | 0 | 0 | 0 | 0 |
| /showcase/alert | 4 | 0 | 0 | 0 | 0 |
| /showcase/appearance-toggle | 15 | 10 | 3 | 0 | 1 |
| /showcase/auth-layout | 5 | 0 | 0 | 0 | 1 |
| /showcase/avatar | 14 | 9 | 0 | 0 | 0 |
| /showcase/avatar-group | 27 | 22 | 3 | 0 | 0 |
| /showcase/banner | 5 | 0 | 0 | 0 | 0 |
| /showcase/barcode | 5 | 0 | 0 | 0 | 1 |
| /showcase/bento | 13 | 9 | 3 | 0 | 0 |
| /showcase/bottom-sheet | 5 | 0 | 0 | 0 | 1 |
| /showcase/breadcrumb | 7 | 0 | 0 | 0 | 0 |
| /showcase/breakpoints | 5 | 0 | 0 | 0 | 0 |
| /showcase/buttons | 10 | 4 | 1 | 0 | 0 |
| /showcase/card | 9 | 3 | 1 | 0 | 0 |
| /showcase/card-group | 9 | 4 | 3 | 0 | 0 |
| /showcase/carousel | 4 | 0 | 0 | 0 | 0 |
| /showcase/chart | 4 | 0 | 0 | 0 | 1 |
| /showcase/chat | 13 | 9 | 7 | 0 | 0 |
| /showcase/checkbox-switch-radio | 5 | 0 | 0 | 0 | 0 |
| /showcase/citation | 20 | 16 | 7 | 0 | 1 |
| /showcase/colorpicker | 6 | 0 | 0 | 0 | 0 |
| /showcase/command-palette | 4 | 0 | 0 | 0 | 1 |
| /showcase/confirm-prompt | 12 | 8 | 2 | 0 | 0 |
| /showcase/container | 8 | 4 | 4 | 0 | 0 |
| /showcase/context-menu | 7 | 3 | 0 | 0 | 0 |
| /showcase/culture-picker | 5 | 0 | 0 | 0 | 0 |
| /showcase/data-form | 7 | 2 | 0 | 0 | 2 |
| /showcase/data-form-wizard | 7 | 3 | 3 | 0 | 0 |
| /showcase/data-grid-form | 7 | 3 | 3 | 0 | 1 |
| /showcase/data-import | 15 | 11 | 5 | 0 | 0 |
| /showcase/datafilter | 4 | 0 | 0 | 0 | 3 |
| /showcase/datagrid | 28 | 1 | 1 | 0 | 1 |
| /showcase/datepicker | 6 | 0 | 0 | 0 | 2 |
| /showcase/description-list | 14 | 9 | 1 | 0 | 0 |
| /showcase/diagram | 10 | 5 | 2 | 0 | 1 |
| /showcase/dialog | 6 | 0 | 0 | 0 | 0 |
| /showcase/diff-viewer | 4 | 0 | 0 | 0 | 2 |
| /showcase/document-viewer | 5 | 1 | 1 | 0 | 1 |
| /showcase/dropzone | 4 | 0 | 0 | 0 | 0 |
| /showcase/empty-state | 5 | 0 | 0 | 0 | 0 |
| /showcase/entity-picker | 11 | 6 | 5 | 0 | 0 |
| /showcase/exit-prompt | 4 | 0 | 0 | 0 | 0 |
| /showcase/fab | 9 | 3 | 1 | 0 | 2 |
| /showcase/file-manager | 15 | 10 | 4 | 0 | 0 |
| /showcase/form-validation | 20 | 16 | 15 | 0 | 2 |
| /showcase/gantt | 53 | 49 | 9 | 0 | 1 |
| /showcase/gantt-form | 22 | 18 | 1 | 0 | 0 |
| /showcase/global-search | 10 | 4 | 1 | 0 | 0 |
| /showcase/grid | 18 | 13 | 13 | 0 | 0 |
| /showcase/hidden | 6 | 1 | 1 | 0 | 1 |
| /showcase/hotkeys | 6 | 1 | 1 | 0 | 1 |
| /showcase/html-editor | 7 | 3 | 3 | 0 | 0 |
| /showcase/image | 9 | 3 | 0 | 0 | 0 |
| /showcase/kanban | 14 | 8 | 8 | 0 | 0 |
| /showcase/kanban-form | 5 | 1 | 0 | 0 | 0 |
| /showcase/kbd | 5 | 0 | 0 | 0 | 1 |
| /showcase/label-link | 8 | 2 | 1 | 0 | 1 |
| /showcase/layout | 6 | 0 | 0 | 0 | 0 |
| /showcase/loading | 9 | 2 | 0 | 0 | 0 |
| /showcase/localization | 6 | 0 | 0 | 0 | 2 |
| /showcase/markdown | 6 | 2 | 2 | 0 | 1 |
| /showcase/marketing | 5 | 0 | 0 | 0 | 0 |
| /showcase/masked | 6 | 1 | 0 | 0 | 0 |
| /showcase/masonry | 5 | 0 | 0 | 0 | 0 |
| /showcase/media-query | 6 | 1 | 1 | 0 | 0 |
| /showcase/mention-input | 4 | 0 | 0 | 0 | 1 |
| /showcase/menubar | 7 | 0 | 0 | 0 | 0 |
| /showcase/message | 23 | 19 | 6 | 0 | 0 |
| /showcase/notification | 5 | 0 | 0 | 0 | 0 |
| /showcase/notification-center | 5 | 0 | 0 | 0 | 0 |
| /showcase/numeric | 18 | 13 | 13 | 0 | 1 |
| /showcase/option-card | 15 | 11 | 2 | 0 | 0 |
| /showcase/overlay | 5 | 0 | 0 | 0 | 0 |
| /showcase/pagination | 15 | 8 | 0 | 0 | 0 |
| /showcase/panel-menu | 12 | 7 | 2 | 0 | 0 |
| /showcase/parallax | 5 | 0 | 0 | 0 | 1 |
| /showcase/password-strength | 16 | 8 | 1 | 0 | 1 |
| /showcase/picklist | 10 | 3 | 0 | 0 | 0 |
| /showcase/pivot | 14 | 9 | 0 | 0 | 0 |
| /showcase/popover | 5 | 0 | 0 | 0 | 0 |
| /showcase/progress | 5 | 0 | 0 | 0 | 0 |
| /showcase/progress-circular | 7 | 2 | 0 | 0 | 1 |
| /showcase/prompt-input | 17 | 13 | 5 | 0 | 0 |
| /showcase/property-grid | 4 | 0 | 0 | 0 | 2 |
| /showcase/qrcode | 5 | 0 | 0 | 0 | 0 |
| /showcase/qty-stepper | 6 | 0 | 0 | 0 | 1 |
| /showcase/recurrence-editor | 4 | 0 | 0 | 0 | 2 |
| /showcase/result | 5 | 0 | 0 | 0 | 0 |
| /showcase/scheduler | 2 | 2 | 2 | 0 | 2 |
| /showcase/scheduler-form | 8 | 4 | 0 | 0 | 0 |
| /showcase/security-code | 7 | 1 | 0 | 0 | 0 |
| /showcase/select | 7 | 2 | 0 | 0 | 1 |
| /showcase/selection-extras | 15 | 10 | 6 | 0 | 1 |
| /showcase/signature-pad | 5 | 0 | 0 | 0 | 0 |
| /showcase/skeleton | 5 | 0 | 0 | 0 | 0 |
| /showcase/slider-rating | 5 | 0 | 0 | 0 | 1 |
| /showcase/social-button | 6 | 0 | 0 | 0 | 0 |
| /showcase/sparkline | 5 | 0 | 0 | 0 | 0 |
| /showcase/speech-to-text | 6 | 1 | 0 | 0 | 2 |
| /showcase/split-toggle-button | 13 | 6 | 0 | 0 | 0 |
| /showcase/splitter | 6 | 0 | 0 | 0 | 1 |
| /showcase/stack | 6 | 0 | 0 | 0 | 0 |
| /showcase/stat | 16 | 11 | 3 | 0 | 0 |
| /showcase/stat-group | 21 | 16 | 5 | 0 | 0 |
| /showcase/stepper | 18 | 13 | 1 | 0 | 0 |
| /showcase/streaming-text | 15 | 11 | 3 | 0 | 0 |
| /showcase/suggestion-chips | 17 | 13 | 4 | 0 | 0 |
| /showcase/swipearea | 5 | 0 | 0 | 0 | 0 |
| /showcase/tabs | 5 | 0 | 0 | 0 | 0 |
| /showcase/taginput | 19 | 13 | 13 | 0 | 0 |
| /showcase/textbox | 7 | 2 | 2 | 0 | 0 |
| /showcase/theme-picker | 4 | 0 | 0 | 0 | 1 |
| /showcase/thinking-block | 16 | 12 | 3 | 0 | 0 |
| /showcase/timeline | 9 | 4 | 0 | 0 | 0 |
| /showcase/tooltip | 13 | 7 | 2 | 0 | 0 |
| /showcase/tour | 10 | 2 | 2 | 0 | 0 |
| /showcase/transfer-queue | 6 | 0 | 0 | 0 | 0 |
| /showcase/tree | 63 | 58 | 0 | 0 | 0 |
| /showcase/tree-grid | 8 | 3 | 0 | 0 | 0 |
| /showcase/upload | 6 | 1 | 0 | 0 | 0 |
| /showcase/virtual-keyboard | 4 | 0 | 0 | 0 | 0 |
| /showcase/virtualize | 12 | 6 | 1 | 0 | 0 |
| /showcase/wireframes/appbar-left-drawer-persistent | 3 | 3 | 1 | 0 | 0 |
| /showcase/wireframes/appbar-toolbar | 3 | 3 | 2 | 0 | 0 |
| /showcase/wireframes/left-right-drawer | 4 | 4 | 3 | 0 | 0 |
| /showcase/wireframes/marketing | 1 | 1 | 1 | 0 | 0 |
| /showcase/workflow-designer | 6 | 2 | 2 | 0 | 1 |
