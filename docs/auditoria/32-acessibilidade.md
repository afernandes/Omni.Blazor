# 32 · Acessibilidade por rota

Em 12/12/2026, o Chromium carregou as 131 rotas associadas aos 216 componentes do catálogo. Na primeira rodada, o total caiu de 1.268 para 618 ocorrências. Na segunda, passou de 618 para 214, uma redução de 65,4%. As rotas afetadas passaram de 79 para 59. Nenhuma combinação de rota e regra aumentou entre as duas últimas medições.

A [matriz atual](evidencias/evolucao/acessibilidade.json) registra as duas últimas medições, os componentes associados e as regras que ainda exigem revisão humana. A [primeira matriz](evidencias/evolucao/acessibilidade-inicial.json) preserva a comparação original.

O axe-core 4.10.3 avaliou o documento inteiro em pt-BR, a 1366 × 900, com movimento reduzido e as etiquetas wcag2a, wcag2aa, wcag21a, wcag21aa e wcag22aa. A unidade é o par regra e elemento por página. Um mesmo problema do menu pode aparecer em várias rotas. Uma rota pode servir vários componentes. As 72 páginas sem ocorrências automáticas ainda precisam de testes de teclado, leitor de tela, zoom e toque, inclusive nos estados que só aparecem após interação.

## Segunda rodada

As 93 ocorrências de button-name foram resolvidas nas 15 páginas afetadas. As ações de expansão do Gantt e do Pivot informam o estado e identificam o item. O Stepper usa a posição e o título da etapa. Os exemplos de ações por linha identificam o registro. Os nós e caixas de seleção da árvore usam o rótulo visível, e os grupos expandidos pertencem ao nó correspondente.

O ajuste do texto secundário nos temas claro e escuro e das iniciais dos avatares reduziu as ocorrências de contraste de 381 para 117. A alteração de --omni-fg-soft afeta também consumidores que usam a cor padrão. Os testes de navegador verificam os nomes nas 15 rotas e amostras de contraste em AvatarGroup, Stat e Gantt nos dois temas.

## Prioridades

Revisar os contrastes restantes em cores de destaque e estados semânticos, os campos sem rótulo e a estrutura de filhos exigidos por ARIA. Reproduzir cada problema em teste antes de alterar a biblioteca. Confirmar navegação e anúncio dos grupos com leitor de tela.

| Regra | Inicial | Rodada 1 | Rodada 2 | Rotas afetadas hoje |
|---|---:|---:|---:|---:|
| color-contrast | 1008 | 381 | 117 | 38 |
| label | 47 | 47 | 47 | 10 |
| aria-required-children | 17 | 17 | 12 | 4 |
| listitem | 12 | 12 | 12 | 4 |
| scrollable-region-focusable | 10 | 9 | 9 | 8 |
| aria-input-field-name | 6 | 6 | 6 | 1 |
| nested-interactive | 4 | 4 | 4 | 1 |
| target-size | 4 | 4 | 4 | 2 |
| link-name | 2 | 2 | 2 | 1 |
| select-name | 1 | 1 | 1 | 1 |
| aria-required-parent | 42 | 42 | 0 | 0 |
| button-name | 115 | 93 | 0 | 0 |

## Reprodução

Prepare o site WebAssembly seguindo [as instruções do lote 8](31-evolucao.md#regressão-visual-e-desempenho). Execute na raiz do repositório.

~~~powershell
npm install --prefix artifacts/axe --ignore-scripts --no-audit --no-fund axe-core@4.10.3
python scripts/audit_showcase.py artifacts/site/wwwroot artifacts/axe/node_modules/axe-core/axe.min.js --output artifacts/axe-final.json
python scripts/compare_accessibility.py docs/auditoria/evidencias/evolucao/acessibilidade.json artifacts/axe-final.json artifacts/comparison.json
~~~

O fluxo Visual regression executa a varredura completa quando iniciado manualmente. O comparador usa a coluna Rodada 2 como referência e retorna falha se uma contagem aumentar em qualquer rota, mesmo com redução no total. Mudanças de catálogo, motor ou rotas exigem revisar a referência. Uma contagem estável pode ocultar a troca de elementos afetados. Revise os seletores no arquivo bruto do ensaio.

## Resultado por página

A última coluna conta regras inconclusivas que pedem revisão humana. A tabela está ordenada pela quantidade de ocorrências restantes.

| Rota | Inicial | Rodada 1 | Rodada 2 | Revisão |
|---|---:|---:|---:|---:|
| /showcase/form-validation | 20 | 16 | 15 | 3 |
| /showcase/grid | 18 | 13 | 13 | 2 |
| /showcase/numeric | 18 | 13 | 13 | 2 |
| /showcase/taginput | 19 | 13 | 13 | 1 |
| /cadastros/categorias | 32 | 31 | 10 | 1 |
| /showcase/gantt | 53 | 49 | 9 | 2 |
| /showcase/kanban | 14 | 8 | 8 | 1 |
| /showcase/chat | 13 | 9 | 7 | 1 |
| /showcase/citation | 20 | 16 | 7 | 2 |
| /showcase/message | 23 | 19 | 6 | 1 |
| /showcase/selection-extras | 15 | 10 | 6 | 2 |
| /showcase/data-import | 15 | 11 | 5 | 1 |
| /showcase/entity-picker | 11 | 6 | 5 | 1 |
| /showcase/prompt-input | 17 | 13 | 5 | 1 |
| /showcase/stat-group | 21 | 16 | 5 | 1 |
| /showcase/container | 8 | 4 | 4 | 1 |
| /showcase/file-manager | 15 | 10 | 4 | 1 |
| /showcase/suggestion-chips | 17 | 13 | 4 | 1 |
| /showcase/appearance-toggle | 15 | 10 | 3 | 2 |
| /showcase/avatar-group | 27 | 22 | 3 | 1 |
| /showcase/bento | 13 | 9 | 3 | 1 |
| /showcase/card-group | 9 | 4 | 3 | 1 |
| /showcase/data-form-wizard | 7 | 3 | 3 | 1 |
| /showcase/data-grid-form | 7 | 3 | 3 | 1 |
| /showcase/html-editor | 7 | 3 | 3 | 1 |
| /showcase/stat | 16 | 11 | 3 | 1 |
| /showcase/streaming-text | 15 | 11 | 3 | 1 |
| /showcase/thinking-block | 16 | 12 | 3 | 1 |
| /showcase/wireframes/left-right-drawer | 4 | 4 | 3 | 0 |
| /showcase/accordion | 7 | 2 | 2 | 1 |
| /showcase/confirm-prompt | 12 | 8 | 2 | 1 |
| /showcase/diagram | 10 | 5 | 2 | 2 |
| /showcase/markdown | 6 | 2 | 2 | 2 |
| /showcase/option-card | 15 | 11 | 2 | 1 |
| /showcase/panel-menu | 12 | 7 | 2 | 1 |
| /showcase/scheduler | 2 | 2 | 2 | 2 |
| /showcase/textbox | 7 | 2 | 2 | 1 |
| /showcase/tooltip | 13 | 7 | 2 | 1 |
| /showcase/tour | 10 | 2 | 2 | 2 |
| /showcase/wireframes/appbar-toolbar | 3 | 3 | 2 | 0 |
| /showcase/workflow-designer | 6 | 2 | 2 | 2 |
| /showcase | 7 | 1 | 1 | 1 |
| /showcase/buttons | 10 | 4 | 1 | 1 |
| /showcase/card | 9 | 3 | 1 | 1 |
| /showcase/datagrid | 28 | 1 | 1 | 2 |
| /showcase/description-list | 14 | 9 | 1 | 1 |
| /showcase/document-viewer | 5 | 1 | 1 | 2 |
| /showcase/fab | 9 | 3 | 1 | 2 |
| /showcase/gantt-form | 22 | 18 | 1 | 1 |
| /showcase/global-search | 10 | 4 | 1 | 1 |
| /showcase/hidden | 6 | 1 | 1 | 2 |
| /showcase/hotkeys | 6 | 1 | 1 | 1 |
| /showcase/label-link | 8 | 2 | 1 | 2 |
| /showcase/media-query | 6 | 1 | 1 | 1 |
| /showcase/password-strength | 16 | 8 | 1 | 2 |
| /showcase/stepper | 18 | 13 | 1 | 1 |
| /showcase/virtualize | 12 | 6 | 1 | 1 |
| /showcase/wireframes/appbar-left-drawer-persistent | 3 | 3 | 1 | 0 |
| /showcase/wireframes/marketing | 1 | 1 | 1 | 0 |
| /showcase/a11y | 5 | 0 | 0 | 2 |
| /showcase/ai-conversation | 4 | 0 | 0 | 1 |
| /showcase/alert | 4 | 0 | 0 | 1 |
| /showcase/auth-layout | 5 | 0 | 0 | 2 |
| /showcase/avatar | 14 | 9 | 0 | 1 |
| /showcase/banner | 5 | 0 | 0 | 1 |
| /showcase/barcode | 5 | 0 | 0 | 2 |
| /showcase/bottom-sheet | 5 | 0 | 0 | 2 |
| /showcase/breadcrumb | 7 | 0 | 0 | 1 |
| /showcase/breakpoints | 5 | 0 | 0 | 1 |
| /showcase/carousel | 4 | 0 | 0 | 1 |
| /showcase/chart | 4 | 0 | 0 | 2 |
| /showcase/checkbox-switch-radio | 5 | 0 | 0 | 1 |
| /showcase/colorpicker | 6 | 0 | 0 | 1 |
| /showcase/command-palette | 4 | 0 | 0 | 2 |
| /showcase/context-menu | 7 | 3 | 0 | 1 |
| /showcase/culture-picker | 5 | 0 | 0 | 1 |
| /showcase/data-form | 7 | 2 | 0 | 2 |
| /showcase/datafilter | 4 | 0 | 0 | 3 |
| /showcase/datepicker | 6 | 0 | 0 | 2 |
| /showcase/dialog | 6 | 0 | 0 | 1 |
| /showcase/diff-viewer | 4 | 0 | 0 | 3 |
| /showcase/dropzone | 4 | 0 | 0 | 1 |
| /showcase/empty-state | 5 | 0 | 0 | 1 |
| /showcase/exit-prompt | 4 | 0 | 0 | 1 |
| /showcase/image | 9 | 3 | 0 | 1 |
| /showcase/kanban-form | 5 | 1 | 0 | 1 |
| /showcase/kbd | 5 | 0 | 0 | 2 |
| /showcase/layout | 6 | 0 | 0 | 1 |
| /showcase/loading | 9 | 2 | 0 | 1 |
| /showcase/localization | 6 | 0 | 0 | 2 |
| /showcase/marketing | 5 | 0 | 0 | 1 |
| /showcase/masked | 6 | 1 | 0 | 1 |
| /showcase/masonry | 5 | 0 | 0 | 1 |
| /showcase/mention-input | 4 | 0 | 0 | 2 |
| /showcase/menubar | 7 | 0 | 0 | 1 |
| /showcase/notification | 5 | 0 | 0 | 1 |
| /showcase/notification-center | 5 | 0 | 0 | 1 |
| /showcase/overlay | 5 | 0 | 0 | 1 |
| /showcase/pagination | 15 | 8 | 0 | 1 |
| /showcase/parallax | 5 | 0 | 0 | 2 |
| /showcase/picklist | 10 | 3 | 0 | 1 |
| /showcase/pivot | 14 | 9 | 0 | 1 |
| /showcase/popover | 5 | 0 | 0 | 1 |
| /showcase/progress | 5 | 0 | 0 | 1 |
| /showcase/progress-circular | 7 | 2 | 0 | 2 |
| /showcase/property-grid | 4 | 0 | 0 | 3 |
| /showcase/qrcode | 5 | 0 | 0 | 1 |
| /showcase/qty-stepper | 6 | 0 | 0 | 2 |
| /showcase/recurrence-editor | 4 | 0 | 0 | 2 |
| /showcase/result | 5 | 0 | 0 | 1 |
| /showcase/scheduler-form | 8 | 4 | 0 | 1 |
| /showcase/security-code | 7 | 1 | 0 | 1 |
| /showcase/select | 7 | 2 | 0 | 1 |
| /showcase/signature-pad | 5 | 0 | 0 | 1 |
| /showcase/skeleton | 5 | 0 | 0 | 1 |
| /showcase/slider-rating | 5 | 0 | 0 | 1 |
| /showcase/social-button | 6 | 0 | 0 | 1 |
| /showcase/sparkline | 5 | 0 | 0 | 1 |
| /showcase/speech-to-text | 6 | 1 | 0 | 3 |
| /showcase/split-toggle-button | 13 | 6 | 0 | 1 |
| /showcase/splitter | 6 | 0 | 0 | 2 |
| /showcase/stack | 6 | 0 | 0 | 1 |
| /showcase/swipearea | 5 | 0 | 0 | 1 |
| /showcase/tabs | 5 | 0 | 0 | 1 |
| /showcase/theme-picker | 4 | 0 | 0 | 2 |
| /showcase/timeline | 9 | 4 | 0 | 1 |
| /showcase/transfer-queue | 6 | 0 | 0 | 1 |
| /showcase/tree | 63 | 58 | 0 | 1 |
| /showcase/tree-grid | 8 | 3 | 0 | 1 |
| /showcase/upload | 6 | 1 | 0 | 1 |
| /showcase/virtual-keyboard | 4 | 0 | 0 | 1 |
