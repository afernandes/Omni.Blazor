# Carga gerenciada, concorrência e recuperação

Medições locais em Release, Windows, .NET 10 e Chromium. A página de carga só é compilada
com `-p:OmniManagedLoad=true`. Usa coleta forçada e deve ser executada isoladamente em loopback.
Os builds normais de Server e WebAssembly foram recompilados sem a classe de medição.

## Referência local

Um aquecimento e três ciclos medidos por cenário e por host. Tempos em ms até a mudança
observável no DOM, incluindo o transporte em Server. A pintura física não foi medida.
Os deltas de memória são medianas em bytes contra a coleta anterior à montagem no mesmo ciclo.

| Host | Campos | Montagem | Validação | Revalidação | Δ montado | Δ após liberar |
|---|---:|---:|---:|---:|---:|---:|
| Server | 50 | 6,2 | 4,3 | 2,9 | 241288 | 123544 |
| Server | 100 | 9,0 | 6,1 | 3,8 | 450144 | 181232 |
| Server | 500 | 78,2 | 23,1 | 16,5 | 2072640 | 643616 |
| WASM | 50 | 18,3 | 21,9 | 17,5 | 135392 | 88 |
| WASM | 100 | 32,1 | 44,6 | 31,1 | 303360 | 16 |
| WASM | 500 | 184,7 | 217,2 | 156,2 | 1646312 | 16 |

Cada OmniForm monta controles OmniTextBox reais. A validação registra uma mensagem por
campo vazio. Após editar o primeiro e tirar o foco, o teste exige uma mensagem a menos.
O tempo de revalidação exclui a digitação.

| Grade com 100 mil itens | Montagem | Abrir editor | Atualização | Δ montado | Δ após liberar |
|---|---:|---:|---:|---:|---:|
| Server | 14,2 | 2,4 | 2,1 | 4914712 | 4984 |
| WASM | 80,9 | 12,4 | 11,5 | 2505080 | 16 |

A grade virtualizada apresentou 17 ações de edição no DOM. Durante um salvamento suspenso,
o host substitui os dados cinco vezes. O teste exige uma gravação, editor fechado e V5 no
modelo do host. A mediana de atualização usa 15 eventos. O cenário cobre concorrência
no componente com dados locais. Conflitos de gravação no servidor são exercitados separadamente.

Em todos os 32 ciclos, as referências fracas aos formulários e grades estavam mortas na
segunda coleta após a remoção. O limite é de cinco coletas, com dois quadros de intervalo
entre elas. A leitura imediata pode incluir referências da renderização anterior.
`GC.GetTotalMemory(false)` inclui todo o heap gerenciado da instância. Em um ensaio
exploratório separado de 24 ciclos com 500 campos no Server, a leitura imediata passou de
12.337.400 para 17.335.048 bytes. Os oito últimos valores ficaram entre 17.333.480 e
17.349.048 bytes. Isso justifica acompanhar séries mais longas antes de atribuir a variação
a um vazamento ou definir um limite de desempenho.

## Recuperação e descarte

- Em Chromium, Firefox e WebKit, a API local devolve 503 e recebe uma única nova tentativa
  para dois envios simultâneos do mesmo valor. O teste verifica seis validações no fluxo
  completo, uma cancelada, uma gravação efetiva e dois conflitos.
- Cada navegador interrompe dez validações trocando de página. As dez são canceladas,
  sem submissões aceitas nem telas monitoradas vivas na coleta final.
- Na expiração do circuito, o WebKit revelou uma exceção de cancelamento em
  `teardownOverlay` mesmo com recibo recuperado. Antes da correção, um dos quatro casos
  de OverlayLifecycle falhou. O descarte agora tolera esse cancelamento e libera a rolagem.
  O fechamento normal continua propagando o cancelamento.

## Reprodução

O fluxo [Managed load and recovery](../../.github/workflows/managed-load.yml) pode ser
disparado manualmente ou por tag `v*`. Ele executa os três cenários de estabilidade em
Chromium, rejeita falhas registradas pelo host e salva logs, JSONL e Markdown por commit.
Os tempos são referências para comparação em máquinas equivalentes, sem limites arbitrários.

Para repetir localmente, instale Playwright 1.66.0 e Chromium e execute os comandos do
fluxo. Com cada host de carga iniciado separadamente, use
`python benchmarks/Omni.Blazor.ManagedLoad/measure.py http://127.0.0.1:53975` e salve a
saída UTF-8 em `artifacts/managed/server.jsonl` ou `artifacts/managed/wasm.jsonl`.
Execute `python scripts/summarize_managed_load.py artifacts/managed` no mesmo commit.
Para a matriz de estabilidade, substitua o argumento final de navegador por
`firefox` ou `webkit` após instalar o motor correspondente.
