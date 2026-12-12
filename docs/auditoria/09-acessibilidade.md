# 09 · Acessibilidade

Referência normativa em [WCAG 2.2](https://www.w3.org/TR/WCAG22/) e [WAI-ARIA](https://www.w3.org/TR/wai-aria-1.2/). O APG orienta interação. Um desvio do padrão de teclado, isoladamente, não prova falha de todos os critérios associados.

## Resultados do axe 4.14.1

Execução no main do Chromium, 150 páginas por perfil. Uma rota conta no máximo uma vez por regra. A saída armazena número de nós, primeiro alvo e diagnóstico por regra, além de verificações incompletas. O escopo inclui navegação compartilhada. A configuração clara usou 1366 px, a escura 320 px.

Regra | Claro | Escuro | Interpretação
---|---:|---:|---
color-contrast | 140 | 42 | Inclui menu e navegação da demo. A07 tem exemplo localizado.
scrollable-region-focusable | 8 | 125 | Entre os 133 primeiros alvos, 113 são a tabela de API. A08.
button-name | 17 | 17 | Rever ações só com ícones e exemplos por rota.
label | 12 | 12 | Conferir associação de controles antes de atribuir ao input.
aria-required-children | 5 | 6 | Inspecionar árvore, Gantt, pesquisa e stepper em estado estável.
listitem | 4 | 4 | Conferir ancestrais no DOM final e em portais.
nested-interactive | 2 | 2 | A02 confirmado no splitter. Revisar segundo contexto separadamente.

[Relatório por rota](evidencias/rotas.jsonl) inclui ainda select-name, aria-required-parent, aria-required-attr, link-name, target-size, aria-allowed-attr, aria-input-field-name, aria-progressbar-name e label-content-name-mismatch. O último apareceu apenas na largura maior. Não somar contagens como defeitos independentes.

## Verificação dirigida

- A02, 4.1.2 e 1.3.1. O [padrão de divisor](https://www.w3.org/WAI/ARIA/apg/patterns/windowsplitter/) prevê posição atual e identificação do painel. Em /showcase/splitter o axe contou 15 separadores sem aria-valuenow a 320 px. O DOM contém também botões internos. Validar com movimento por setas, Home, End e recolhimento, cuidando das ações opcionais.
- A03, 1.3.1 e 4.1.2. No [padrão de abas](https://www.w3.org/WAI/ARIA/apg/patterns/tabs/) as setas percorrem as abas. No [ensaio](evidencias/experimentos.md) Tab e Enter ainda permitiram seleção. Não classificar como bloqueio total de teclado. Três alvos inexistentes prejudicam a relação programática.
- A04 e A05, 4.1.2. Uma imagem de avaliação contém atributos de valor indevidos. Cinco progressbars inspecionadas sem aria-label em exemplos e alerta de nome ausente. Verificar nome computado, inclusive aria-labelledby, antes de adotar fallback.
- A07, 1.4.3. Em /showcase/citation, texto normal de 11 px em #399d57 sobre #e7f3eb atingiu 3,0 para mínimo de 4,5. Confirmar também estados de hover, seleção e fundos personalizados.
- A08, risco em 2.1.1. Testar acesso ao último campo da tabela só por teclado, em cada motor. Para 2.5.8, verificar tamanho de 24 CSS px, espaçamento e exceções no EntityPicker. Não exigir 44 px como limiar AA universal.

## Validação humana pendente

Percorrer com NVDA e Firefox, VoiceOver e Safari. Registrar nome, papel, estado, sequência e anúncio após alteração. Testar alto contraste nativo, foco não encoberto pelo cabeçalho fixo, zoom de 200% e 400%, redução de movimento, mensagens assíncronas e retorno de foco ao sair de [modal](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/). A emulação de navegador não substitui esses ambientes. Não há declaração de conformidade integral.

## Contraprova com fatores separados

A [segunda rodada](evidencias/cruzamento.jsonl) inverteu os temas. Nas [600 observações](evidencias/rotas.csv) não houve overflow da raiz. A regra de região rolável apareceu em 125 de 150 páginas a 320 px contra oito a 1366 px em cada tema. Para contraste, claro e escuro tiveram respectivamente 140 e 139 páginas sinalizadas a 1366 px, contra 20 e 42 a 320 px. A navegação lateral oculta em largura pequena é uma explicação plausível para parte da diferença. Comparar nós equivalentes antes de atribuir causa ao tema.
