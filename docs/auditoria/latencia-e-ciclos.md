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
