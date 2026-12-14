# Lotes 70 a 78 · Playground, acessibilidade e ensaio de release

## Notas da versão candidata

O Playground oferece [79 prévias diretas](evidencias/evolucao/playground-78.json) e 140 demonstrações sob demanda. Os 48 exemplos compilados incluem os arquivos Razor e C# para cópia. A matriz das prévias diretas cobre 1.417 membros do catálogo, com 894 controles automáticos.

| Lote | Como verificar a alteração |
| --- | --- |
| 70 | Em Form, FormField e ValidationSummary, envie sem nome, corrija o campo e envie novamente. |
| 71 | Em Menu e Popover, selecione Arquivar. O exemplo controla a abertura e o fechamento por callback. Em ConfirmPrompt, compare a entrada com a frase de confirmação. |
| 72 | Alterne abas, expanda painéis do Accordion e redimensione o Splitter. |
| 73 | Inspecione o fluxo de entrega em DiagramCanvas e os totais em StatGroup. |
| 74 | Altere a série do Chart, aplique dados inválidos e verifique a manutenção da última série válida. Em Virtualize, alterne o destaque dos produtos. Tabs e Popover registram os últimos cinco eventos. |
| 75 | Troque o tema, depois o componente. A troca de tema preserva a aba. A troca de componente reinicia a amostra e cancela a espera pela cópia anterior. |
| 76 | Confira os picos observados, o número de leituras e a diferença entre as medianas das cinco últimas e das cinco primeiras leituras. O aquecimento fica fora das estatísticas. |
| 77 | Percorra o Splitter com Tab. Os painéis expandidos recebem foco e nome acessível. Os recolhidos saem da ordem de tabulação. |
| 78 | Execute Release em modo de ensaio e confira o artefato de pacotes e os trabalhos de publicação ignorados. |

### Compatibilidade e validação

A mudança no Splitter acrescenta paradas de teclado para permitir rolar o conteúdo sem mouse. Consumidores com testes de ordem de foco devem incluir os painéis expandidos. A assinatura pública dos componentes permanece a mesma.

Os testes locais passaram em 2.693 casos da biblioteca e 38 cenários do Playground em Blazor Server com Chromium. Os mesmos 38 cenários passaram em WebAssembly com Chromium, Firefox e WebKit. A publicação local usou o SDK disponível sem a carga de trabalho opcional wasm-tools. As 12 comparações visuais ficaram dentro das tolerâncias. A auditoria automatizada não encontrou violações confirmadas nas 134 rotas, nas 79 prévias e nos [13 estados dinâmicos](evidencias/evolucao/estados-78.json). O [zoom nativo](evidencias/evolucao/zoom-78.json) cobriu 29 componentes a 200% e 400%, sem transbordamento horizontal do documento.

Permanecem 21 rotas com resultados inconclusivos. A homologação com leitores de tela e dispositivos físicos continua pendente. As medições de memória dependem da máquina e da carga durante a execução. Uma diferença estável entre as janelas observadas não garante ausência de vazamentos.

O [ensaio do commit `08835ae`](https://github.com/afernandes/Omni.Blazor/actions/runs/49178914347) usa o parâmetro explícito `dry_run=true` de `release.yml`. A publicação em feeds e a criação de uma versão pública ficam fora desse ensaio.

## Evidências dos ensaios

O [resumo de cobertura](evidencias/evolucao/resumo-78.json) passou primeiro contra a referência do lote 69. Ele é a nova referência mínima de cobertura. A revisão automatizada adicional conferiu 66 elementos em dois temas e 44 rotas sob condições de layout estreito, cores forçadas e toque emulado. Após a alteração de foco, as rotas Splitter e SwipeArea foram reavaliadas, além das prévias do Playground.

### Carga prolongada

O [relatório de desempenho](evidencias/evolucao/desempenho-78.json) mede a publicação WebAssembly local anterior ao ajuste de foco do Splitter. Os cenários não interagem com o Splitter. Os ensaios ocorreram em paralelo com outras validações e incluem o custo de automação. Os tempos servem para verificar os limites do repositório neste ambiente.

| Cenário | Ciclos | P95 em ms | Variação de nós | Variação de ouvintes |
| --- | ---: | ---: | ---: | ---: |
| Alternância de tema | 1.000 | 184,37 | 0 | 0 |
| Abertura e fechamento de diálogo | 5.000 | 140,23 | +35 | 0 |
| Navegação por DataGrid e abas | 1.000 | 378,33 e 124,56 | 0 | 0 |

A navegação ficou dentro dos sete limites. A diferença entre as janelas de memória foi de 3.844.072 bytes gerenciados e 2.794.032 bytes de JavaScript. No diálogo, 102 leituras registraram 3.065 nós e 98 registraram 3.100. A diferença entre as janelas de memória JavaScript do diálogo foi de 1.694.372 bytes. O critério de orçamento automatizado se aplica à navegação.

O [perfil do Playground](evidencias/evolucao/perfil-78.json) mede 30 ciclos após o aquecimento. O P95 foi de 84,26 ms no Gantt, 81,44 ms no Kanban, 99,82 ms no Virtualize e 66,12 ms no TagInput.
