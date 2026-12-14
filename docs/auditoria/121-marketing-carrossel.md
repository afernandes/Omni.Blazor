# Lote 121 · Marketing e itens de carrossel

A categoria Marketing passa a ter prévia direta para todos os seus componentes. O [relatório do editor](evidencias/evolucao/playground-121.json) contabiliza 148 prévias em 219 componentes, 2.257 membros e 1.459 controles automáticos. Há 117 exemplos compiláveis. O [resumo](evidencias/evolucao/resumo-121.json) agrupa as 71 demonstrações sob demanda por categoria.

## Roteiro de regressão

| Componente | Experimento | Resultado esperado |
| --- | --- | --- |
| Hero | Edite o título e o conteúdo. Abra os detalhes, feche e restaure. | O título muda na hora. O botão comunica a expansão e o histórico registra as ações. Restaurar recolhe os detalhes. |
| Mosaic | Aplique `Recife; Natal; recife`, destaque a primeira cidade e tente `Natal;;Recife`. | O mosaico mantém dois cartões, com destaque apenas no primeiro. A lista inválida preserva a última prévia válida e seu código. |
| MosaicCard | Edite o nome, a informação complementar e o ícone. Ative Featured e Wide. | As variantes alteram o primeiro cartão. O segundo mantém a referência visual. |
| CarouselItem | Edite o conteúdo do primeiro item, avance e volte com Enter nos controles. | A etapa muda, o histórico registra a posição e o conteúdo editado permanece até a restauração. |

Os campos de texto tratam marcação digitada como texto. Os testes de Hero e Mosaic verificam a ausência de elementos HTML injetados e a codificação do trecho Razor. Os exemplos completos incluem a composição com os componentes pais.

## Acessibilidade

A verificação do Playground cobriu 148 prévias e 25 estados. As [196 medições de zoom](evidencias/evolucao/zoom-121.json) a 200% e 400% ficaram sem estouro horizontal. A [homologação assistiva humana](95-homologacao-assistiva.md) continua separada dos testes automatizados.

## Entrega e regressão

O [PR #126](https://github.com/afernandes/Omni.Blazor/pull/126) integrou o lote 120 em `2fad5e6`. O lote 121 foi desenvolvido em paralelo.

Passaram 2.705 testes da biblioteca, 36 testes dos scripts e 113 testes de navegador por configuração (Server com Chromium e WebAssembly com Chromium, Firefox e WebKit), totalizando 452 execuções de navegador sem falhas. A formatação passou com aviso de carregamento do workspace.

A varredura axe não registrou violações nas 134 rotas nem nas 21 rotas com toque emulado. A revisão de layout cobriu 44 rotas. As 21 rotas sinalizadas para avaliação humana continuam pendentes.
