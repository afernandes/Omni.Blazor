# Memória, agregações, painéis e validação

Auditoria sobre `cdff012`, com alterações locais posteriores ao PR #164.
Rascunhos continuam opcionais e o Playground permanece pausado.

## 1. Isolamento de consultas de mídia

```powershell
$folder = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --heap-isolation $folder
python scripts/compare_navigation_heap.py $folder --isolation
```

A sonda compara os snapshots 2 e 12 de cada cenário após remover os elementos.
A contagem indica objetos nativos `blink::MediaQuerySet` no Chromium.
Cada componente usa um documento novo. Os controles de cópia e de marcação
mínima são sequenciais em cada documento, portanto compare as diferenças.

| Cenário | Antes | Depois | Diferença |
| --- | ---: | ---: | ---: |
| Controle HTML, OmniHidden e OmniTextBox, cada um | 21 | 21 | 0 |
| OmniIcon | 22 | 22 | 0 |
| DataGrid sem paginação, paginado, com busca, editor ou lista, cada um | 24 | 34 | +10 |
| Cópia do DOM da grade sem remontar componentes | 37 | 47 | +10 |
| Mesma cópia com folhas de estilo desativadas | 24 | 34 | +10 |
| Tabela mínima com tbody | 1 | 1 | 0 |
| Tabela mínima com thead | 3 | 13 | +10 |
| Tabela mínima com tfoot | 15 | 25 | +10 |

O último controle usa um documento vazio sem Blazor ou CSS da biblioteca.
A criação e remoção de uma seção thead ou tfoot vazia com cálculo de layout
reproduz o crescimento no navegador. A evidência é suficiente para preservar
as seções semânticas. Ela não explica necessariamente todas as alocações na
navegação completa nem demonstra retenção ilimitada.

## 2. DataGrid

O rodapé geral reaplicava a ordenação a todas as linhas filtradas. Com duas
vendas Web e uma Store, busca Web, ordenação por valor e agrupamento por região,
o novo render caiu de duas avaliações adicionais da chave para zero. Mantiveram-se
o total 130 e os dois rodapés de grupo. A seleção e a apresentação das linhas
continuam ordenadas. O agregado geral continua usando o conjunto filtrado completo.

## 3. Painéis

Em 400 × 360, com o acionador centralizado e conteúdo de 500 px, os painéis de
opções, diálogo flutuante e menu ancorado cobriam o botão. O teste de interseção
e clique falhou nos três cenários. A biblioteca agora limita a altura ao lado
mais espaçoso e habilita rolagem interna quando nenhum lado cabe por inteiro.
Caso sobrem menos de 48 px nos dois lados, mantém a contenção na janela e
pode haver sobreposição. A prova usa o módulo real com DOM controlado.
As suítes de seletores e calendários também exercitam a aplicação, inclusive
a ordem de pintura do tooltip nas datas anotadas.

## 4. Modelo externo

O teste de OmniDataForm segura uma validação, troca o EditContext ou modifica
o registro com NotifyFieldChanged, produz uma nova mensagem e só então libera
a resposta antiga. Os dois casos preservaram apenas a mensagem atual e
cancelaram o token anterior. Não há detecção automática de alterações feitas
diretamente sem notificação no mesmo objeto.

## 5. Descarte

A sonda combinou uma notificação de ResizeObserver simulada após descarte,
um quadro inicial de rolagem pendente e a montagem de painel flutuante.
As chamadas tardias caíram de duas para zero. A mudança de altura do filho
sem deslocamento passou a gerar a segunda atualização do observador ativo.
O teste verifica os callbacks globais de scroll e resize inscritos durante
a abertura, incluindo o modo de captura. A primeira versão da sonda também
contava registros alheios ao painel no WebKit.

## 6. Tempo de interação

```powershell
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~InteractionMetricsBrowserTests" --logger "console;verbosity=detailed"
```

Compile antes os dois hosts em Release. Selecione `OMNI_BROWSER_HOST` (server
ou wasm) e `OMNI_BROWSER_ENGINE` (chromium, firefox ou webkit). A prova local
usa 1280 × 800 e a página de Select. Após cinco aberturas de aquecimento,
cada uma das 30 amostras começa no evento de teclado ArrowDown. O primeiro
tempo termina quando o MutationObserver registra aria-expanded. O segundo
termina no primeiro requestAnimationFrame observado com altura positiva e
visibilidade CSS do painel. Esse indicador não garante a apresentação física
do quadro. Escape deve remover o painel e o foco deve continuar no acionador.
Percentis usam a posição arredondada para cima. Não há limite de latência no CI.

Resultados em milissegundos em uma rodada local sequencial, sem latência de
rede externa. Os tempos de quadro incluem o tempo de atualização do DOM.

| Motor | Host | DOM p50 | DOM p95 | Quadro p50 | Quadro p95 |
| --- | --- | ---: | ---: | ---: | ---: |
| Chromium | Server | 1,2 | 2,9 | 6,7 | 8,9 |
| Chromium | WASM | 2,9 | 3,4 | 47 | 49,9 |
| Firefox | Server | 2 | 2 | 3 | 11 |
| Firefox | WASM | 5 | 6 | 15 | 17 |
| WebKit | Server | 33 | 45 | 50 | 86 |
| WebKit | WASM | 4 | 6 | 22 | 28 |

No Chromium, após coleta explícita, o heap JS usado passou de 3.773.600 para
3.992.964 bytes no Server e de 4.889.336 para 5.078.512 no WASM. Nós DOM e
listeners ficaram estáveis, respectivamente 3.196 e 58 no Server, 3.232 e 48
no WASM. O heap JS não inclui o processo servidor nem mede a memória linear
total do WebAssembly. Uma rodada curta não demonstra vazamento ou superioridade
geral de um host. Vale repetir WebKit Server e Chromium WASM antes de fixar metas.

## Verificação

Em Release, 3.092 testes .NET passaram. A seleção de navegador incluiu
OverlayInteractionBrowserTests, CalendarInteractionBrowserTests,
OptionPanelBrowserTests e PopupAccessibilityBrowserTests. Os 37 casos passaram
nos dois hosts e três motores após a repetição no WebKit Server. A sonda ajustada
de descarte e o teste de métricas também passaram nas seis combinações. Sem
contar repetições, são 228 execuções de navegador. Essa seleção é menor que
a matriz crítica completa.
