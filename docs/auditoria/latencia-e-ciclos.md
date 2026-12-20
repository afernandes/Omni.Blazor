# Latência, edição virtualizada, zoom e ciclos de CRUD

## 1. Abertura do seletor

Em Release, com viewport de 1280 × 800, a página `/showcase/select` recebe ArrowDown no campo Ano. Após cinco aquecimentos, o teste mede 30 aberturas. Escape deve remover a lista e devolver o foco a cada ciclo. As três colunas mostram p50 / p95 acumulados em ms desde o evento. O último marco é um callback de animação com painel visível, sem medir a apresentação física na tela.

| Host e navegador | aria-expanded | Painel posicionado | Quadro |
|---|---:|---:|---:|
| Server WebKit | 32 / 35 | 65 / 69 | 66 / 69 |
| Server WebKit com pausa | 24 / 40 | 55 / 73 | 56 / 73 |
| WASM Chromium | 3 / 3,5 | 3 / 3,5 | 19,8 / 32,7 |
| WASM Chromium com pausa | 3,1 / 5,7 | 3,1 / 5,7 | 27,9 / 29,3 |

Com `OMNI_METRIC_SETTLE=1`, o teste espera dois quadros entre operações. No WebKit Server o tempo já aparece na atualização do DOM e no posicionamento após a renderização. No Chromium WASM predomina a espera pelo quadro. A pausa não mostrou melhora consistente. Os resultados não isolam o custo interno do motor.

## 2. Atraso de envio no Server

| OMNI_METRIC_UPLINK_MS no Chromium | aria-expanded | Painel posicionado | Quadro |
|---|---:|---:|---:|
| 0 | 1,3 / 7,3 | 3,8 / 8,7 | 7,3 / 42,5 |
| 20 | 22,1 / 23,2 | 44,2 / 45,8 | 54,9 / 58,7 |
| 60 | 65,7 / 76,3 | 133,2 / 143,7 | 139,3 / 153 |

O teste atrasa somente envios WebSocket para `/_blazor` na página e confere o tráfego afetado. A mediana até o posicionamento cresceu aproximadamente duas vezes o atraso injetado, compatível com a montagem via JS depois da renderização. O ensaio não simula a volta, perdas ou congestionamento. Antes de otimizar, medir em uma rede representativa com rastreamento do circuito.

## 3. Edição na grade

Antes, substituir os objetos por registros equivalentes durante a edição podia deixar todos os comandos de edição bloqueados. Repetir a mesma instância em um grupo também podia abrir dois editores. Agora a edição virtualizada identifica a posição da linha, inclusive na lista achatada de grupos, e cancela a edição quando a linha deixa de corresponder. A regressão bUnit cobre dez substituições por combinação de agrupamento e virtualização, além do caso de duplicação. A suíte de navegador cobre rolagem e edição separadamente.

## 4. Painéis móveis

O painel ultrapassava a área visível com zoom de 200%. O posicionamento agora usa dimensões e deslocamento de `visualViewport` e acompanha rolagem e redimensionamento. O teste exercita o módulo da biblioteca com âncora e painel de teste, toque, retrato de 390 × 844, paisagem de 844 × 390 e redução para 844 × 260 simulando o teclado. Zoom via CDP é exclusivo do Chromium. Falta validar o teclado nativo em aparelhos físicos.

## 5. Memória em CRUD

Com `OMNI_CRUD_CYCLES=100`, o Chromium cria, edita e remove clientes no DataGridForm da demo em memória. A cada dez ciclos o teste força coleta via CDP e mantém as referências fracas sobreviventes para a próxima amostra. O limite é de três diálogos vivos, equivalente a um ciclo. A execução padrão continua com um ciclo sem instrumentação.

| Host | Nós | Ouvintes | Diálogos vivos | Heap JS no ciclo 10 → 100 em bytes |
|---|---:|---:|---:|---:|
| Server | 3658 | 58 | 1 | 4304172 → 4648804 |
| WASM | 3672 | 48 | 1 | 5515872 → 5927140 |

Não houve acúmulo de diálogos nas dez coletas. O heap JS cresceu nos dois hosts. Esses contadores não identificam a causa do crescimento nem medem diretamente o heap gerenciado do servidor ou do WASM.

## 6. Reprodução e CI

Após compilar em Release os hosts e o projeto de navegador e instalar os motores do Playwright, executar no PowerShell em uma sessão sem as opções experimentais acima.

```powershell
$env:OMNI_BROWSER_HOST = "server"
$env:OMNI_BROWSER_ENGINE = "chromium"
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter FullyQualifiedName~InteractionMetricsBrowserTests --logger "trx;LogFileName=browser.trx" --results-directory artifacts/browser-results
python scripts/check_interaction_metrics.py artifacts/browser-results/browser.trx
$env:OMNI_CRUD_CYCLES = 100
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter FullyQualifiedName~Local_crud_and_collection --logger "console;verbosity=detailed"
```

Repetir com `wasm`. No CI de Chromium, cada host publica `interaction.json` junto ao TRX. O verificador exige uma execução padrão aprovada, 30 amostras por etapa, percentis ordenados e crescimento líquido inferior a 30 nós e a 30 ouvintes após coleta. Esse limite detecta crescimento médio de uma unidade por abertura e pode perder retenções menores. Latência e heap são informativos até existir histórico dos executores do CI.

A matriz local passou em 45 casos por combinação de Server e WASM com Chromium, Firefox e WebKit, totalizando 270 execuções. Em três repetições adicionais do Chromium por host, os seis TRX passaram pelo verificador com variação zero de nós e ouvintes. O p95 do quadro variou de 40,4 a 41,7 ms no Server e de 30,7 a 33,3 ms no WASM. A suíte .NET passou em 3.097 testes e a descoberta de scripts Python em 40.

## 7. Posicionamento no navegador e sincronização

A comparação local usou Chromium Server em Release, o mesmo teste por teclado e os mesmos atrasos de envio. O Select observa a inclusão e remoção dos filhos diretos do controle. Ao registrar o gatilho também procura um painel já aberto. A troca do painel libera o observador antigo, os eventos de teclado e o registro de posicionamento. As opções continuam sendo renderizadas pelo Blazor.

| Atraso em ms | Posicionamento p50 antes → depois | Quadro p50 antes → depois | Quadro p95 antes → depois |
|---:|---:|---:|---:|
| 0 | 6,8 → 2,4 | 16,6 → 22,8 | 42,0 → 42,0 |
| 20 | 44,7 → 22,8 | 53,1 → 39,5 | 59,3 → 55,7 |
| 60 | 138,5 → 70,3 | 142,1 → 79,3 | 147,0 → 94,0 |

Cada célula representa uma execução de 30 amostras por versão. A redução no posicionamento não garantiu melhora no primeiro quadro sem atraso. O custo do novo observador em formulários com muitos campos ociosos ainda merece medição.

No ensaio por ponteiro, cada caso faz dois aquecimentos e dez medições desde pointerdown até o primeiro quadro visível. O AutoComplete exige também o estado popover aberto quando suportado. Os outros controles têm superfícies diferentes e os valores não devem ser usados para classificá-los entre si.

| Componente | p50 sem atraso antes → depois | p50 com 60 ms antes → depois |
|---|---:|---:|
| AutoComplete | 47,1 → 47,3 | 131,3 → 80,8 |
| MultiSelect | 29,2 → 29,4 | 66,2 → 65,7 |
| EntityPicker | 31,7 → 29,4 | falhou ao fechar → 66,4 |

MultiSelect manteve a implementação. No EntityPicker o foco da busca podia chegar antes do registro do Escape no overlay. A tecla foi perdida em duas execuções com atraso. O tratamento local respeita composição de texto e não deve renderizar a grade remota em cada tecla. Os tempos por ponteiro acima foram coletados após a primeira correção do fechamento e antes do ajuste específico de navegação remota. O teste final espera o foco da busca para enviar Escape depois de encerrar a medição e confirma o retorno do foco ao gatilho antes do próximo ciclo. Na repetição com 60 ms após o ajuste de navegação, as medianas foram 97,0 ms no AutoComplete, 67,7 ms no MultiSelect e 80,4 ms no EntityPicker. A variação entre execuções limita conclusões sobre diferenças pequenas. As regressões bUnit também exercitam Escape no gatilho e durante a inicialização.

Para reproduzir, executar o filtro da seção 6 em Server com `OMNI_METRIC_UPLINK_MS` igual a 0, 20 ou 60. Para isolar o teclado, filtrar `Open_KeyboardAfterWarmup`. Para os demais, filtrar `Open_PointerAfterWarmup`. O verificador do CI aceita apenas a execução padrão.

## 8. Alocações sobreviventes

Com `OMNI_CRUD_CYCLES=100`, a partir do décimo ciclo, o teste usa amostragem de alocações do Chromium com intervalo de 4096 bytes e profundidade de 12 quadros. O relatório mostra os oito maiores grupos sobreviventes por arquivo e função. O grupo runtime inclui pilhas sem origem HTTP identificável. Os tamanhos são estimativas e não reconciliam todo o heap.

| Host | Heap JS do ciclo 10 ao 100 | Maior grupo amostrado | Nós / ouvintes / diálogos vivos ao final |
|---|---:|---:|---:|
| Server | 4.302.668 → 4.647.032 | runtime 75.360 bytes | 3658 / 58 / 1 |
| WASM | 5.520.296 → 5.904.492 | runtime 84.904 bytes | 3672 / 48 / 1 |

Também apareceram funções de inserção de componentes do Blazor. A amostragem não identifica caminhos de retenção nem prova vazamento. Para isolar a diferença, comparar snapshots completos com um controle sem operações e inspecionar as referências de objetos que crescem entre janelas idênticas.

## 9. Limites provisórios do CI

Os TRX disponíveis contêm p95 de quadro de 56,4 ms no Server na [execução 50540225692](https://github.com/afernandes/Omni.Blazor/actions/runs/50540225692) e 46,3 ms no Server e 43,8 ms no WASM na [execução 50542177145](https://github.com/afernandes/Omni.Blazor/actions/runs/50542177145). A primeira foi cancelada após a conclusão do teste de medição. Os demais artefatos mais antigos examinados não continham essa série. Em uma execução posterior, [50559735038](https://github.com/afernandes/Omni.Blazor/actions/runs/50559735038), os artefatos registraram 43,9 ms no Server e 32,7 ms no WASM, ambos sem crescimento líquido de nós ou ouvintes.

O CI registra host, commit, execução e p95 no artefato e publica o resumo por host. Dado o baixo número de execuções, o dobro do maior p95 observado é apenas um limiar de aviso, 112,8 ms no Server e 87,6 ms no WASM. Revisar com dados de mais execuções independentes antes de impedir integrações por latência. Os critérios de integridade e retenção da seção 6 permanecem obrigatórios.

## 10. Validação local do lote

Passaram 3.100 testes .NET, 41 testes Python e 39 casos em cada combinação de Server e WASM com Chromium, Firefox e WebKit. Os três ensaios de abertura por ponteiro foram reconferidos nos seis ambientes com a espera pelo retorno de foco entre ciclos. A matriz móvel usou toque automatizado nos controles reais Select, AutoComplete, DatePicker e DateRangePicker, rotação e redução da altura útil. O zoom via CDP foi aplicado apenas no Chromium. A validação física de teclados móveis permanece em aberto.

No CI da main após a integração do PR 165, a execução 50559705562 falhou no Windows ao consultar o destaque do ReportViewer. O teste local agora aguarda o evento de busca e a renderização da mesma linha esperada. Uma falha local em Firefox Server ao remover um registro motivou a espera do foco no menu antes do clique. Ambas as mudanças preservam a expectativa funcional. Ainda falta confirmar o resultado dessas alterações em CI remoto.
