# Lote 79 · Revisão visual e prévias interativas

## Playground

A [matriz do Playground](evidencias/evolucao/playground-79.json) cobre 83 prévias diretas, 1.473 membros e 935 controles automáticos. O catálogo tem 219 componentes, dos quais 136 ainda abrem uma demonstração sob demanda. Há 52 exemplos compilados com arquivos Razor e C# separados.

| Prévia | Regressão exercitada |
| --- | --- |
| Stepper | Avançar pelo teclado, conferir a etapa ativa e confirmar o pedido. |
| Carousel | Iniciar com reprodução automática desligada e navegar pelo teclado. |
| AvatarGroup | Editar o número de participantes adicionais e verificar o indicador. |
| Overlay | Abrir, fechar e conferir a sincronização de Open. |

## Revisão de acessibilidade

A [revisão por rota](evidencias/evolucao/revisao-79.json) registra a inspeção de 70 elementos nos temas claro e escuro. O menor contraste medido foi 5,556 para 1. Dos 70 elementos, 66 vieram do axe e quatro são títulos visíveis do Scheduler, medidos separadamente porque a regra inconclusiva retornou zero alvos nessa rota. O argumento opcional `--captures` de `scripts/review_pending.py` grava as capturas para inspeção. As classificações originais do axe foram preservadas.

A inspeção revelou dois problemas que os números de contraste e os vínculos semânticos, isoladamente, não detectaram.

* **Diagram e Workflow Designer.** As conexões cruzavam as letras. Os rótulos SVG passaram a pintar um contorno na cor do fundo antes do preenchimento. A regressão compara o contorno com a superfície nos dois temas.
* **DataGrid.** A faixa de agrupamento usava o mesmo layout flexível do agrupamento de registros. A célula de Região 1 ocupava 28 px e cortava o nome. A linha recuperou o layout de tabela e a célula passou a ocupar 1.080 px para dez colunas. O cabeçalho inteiro permanece fixo. Na grade de 100 colunas, os vínculos de 228, 285 e 228 células foram conferidos no início, após rolar nos dois eixos e ao retornar.

A varredura do Playground cobriu 16 estados dinâmicos. As 66 verificações de zoom nativo a 200% e 400% passaram sem transbordamento horizontal do documento. A revisão visual em Chromium é complementar. As 21 rotas permanecem na lista de revisão até a validação com tecnologias assistivas. Faltam os anúncios de leitor de tela, a operação com dispositivo físico e a avaliação humana dos fluxos completos.
