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
Ainda com cada host ativo, execute `python benchmarks/Omni.Blazor.ManagedLoad/extended.py http://127.0.0.1:53975 100`
e salve a saída em `artifacts/managed/server-extended.jsonl`. Para WASM, use 6 em vez de 100
e grave `artifacts/managed/wasm-extended.jsonl`.
Execute `python scripts/summarize_managed_load.py artifacts/managed` no mesmo commit.
Para a matriz de estabilidade, substitua o argumento final de navegador por
`firefox` ou `webkit` após instalar o motor correspondente.

## Validação isolada e latência do provedor

No controle de 500 campos, o clique pertence à página que constrói o formulário. Na variante
isolada, ValidationProbe recebe uma função que chama o mesmo OmniForm.ValidateAsync e
atualiza seu próprio contador. O contador de construção da lista passou de 500 para zero.
Ele conta avaliações de FieldId pelo componente pai. Cada campo ainda pode renderizar
quando sua validade muda. O teste exige 500 inputs com aria-invalid e, após edição, 499.

| Host | Operação | Página (ms) | Ação isolada (ms) |
|---|---|---:|---:|
| WASM | Validar | 195,8 | 84,9 |
| WASM | Revalidar | 141,5 | 32,1 |
| Server | Validar | 25,9 | 13,8 |
| Server | Revalidar | 15,6 | 16,2 |

Referência local em Chromium, três ciclos após aquecimento por variante. O controle
roda primeiro, portanto aquecimento adicional pode favorecer a segunda variante.
O ganho depende da composição da página. Não há alteração global na API de validação.
O relatório emite aviso se a mediana isolada igualar ou superar a de controle, como
ocorreu na revalidação Server. Reconstrução da lista na variante isolada, referências
retidas e divergências de validade interrompem a execução.

Em outra execução Server, 100 ciclos isolados de montagem e remoção deixaram zero
formulários monitorados vivos após duas coletas. A mediana do heap após remoção foi
18.224.128 bytes nos dez primeiros ciclos e 16.012.964 nos dez últimos. O ensaio
não mede sessões concorrentes ou retenção de outros objetos.

O DataProvider simula atrasos com Task.Delay cancelável e devolve até 1.000 registros
de 100 mil declarados. A virtualização limita o DOM dentro dessa janela. Não há rede
externa ou paginação remota contínua por rolagem neste ensaio. Para atrasos de 25,
125 e 300 ms, a primeira linha chegou em 188,9 / 146,8 / 325,9 ms no Server e
134,1 / 159,1 / 351,7 ms no WASM. Uma amostra por atraso, com inicialização na
primeira abertura e 18 células de dados observadas em cada cenário estabilizado.

Na auditoria de descarte, o Popover interrompia a remoção dos registros restantes
quando o cancelamento ocorria durante a remoção de clique externo ou Escape. A
limpeza independente passou nos dois testes que falharam antes da correção.
