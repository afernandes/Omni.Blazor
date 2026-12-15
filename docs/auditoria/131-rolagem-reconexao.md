# Lote 131 · Rolagem, reconexão e validação sob carga

Base do produto em `0952cf2` (lote 130). O Playground permanece pausado. Os ensaios foram locais em Windows, SDK 10.0.405, Release. Não houve mudança de API pública.

## Entrega das medidas da grade

O observador em `omni-data.js` gravava a posição e a largura antes da conclusão de `GridViewportChanged`. Uma rejeição deixava o par em cache. Se a área visível não mudasse, o próximo evento era descartado. Agora a falha da tentativa mais recente invalida o par. O observador lê a geometria novamente no próximo quadro e faz no máximo uma repetição automática. Uma falha persistente fica registrada e permite nova tentativa diante de um novo evento. O descarte cancela o quadro pendente. Respostas obsoletas não invalidam a posição posterior.

O teste `GridViewportChanged_FailedDelivery_RetriesOnlyLatestAttachedMeasurement` usa o módulo real, um elemento com rolagem e um receptor controlado. A tabela conta invocações acumuladas antes e após disparar um evento extra na mesma posição. Chromium, Firefox e WebKit produziram os mesmos valores.

| Cenário | Lote 130 | Lote 131 |
|---|---:|---:|
| Primeira entrega falha, próxima aceita | 1 → 1 | 2 → 2 |
| Receptor indisponível em todas as tentativas | 1 → 1 | 2 → 4 |
| Rejeição antiga após nova posição aceita | 2 → 2 | 2 → 2 |
| Descarte antes da rejeição | 1 → 1 | 1 → 1 |

O cenário de recuperação falhou nos três motores antes e passou nos três depois. Em falha persistente, as duas tentativas extras da última coluna dependem do evento adicional. Não há repetição contínua em repouso.

### Intermitência no Firefox

No teste original `Scroll_BothAxes_PreservesHeaderReferencesAndRowPositions` em Server, 15 de 20 casos passaram em dez rodadas. Na primeira, a grade ficou nas colunas iniciais e a coluna 51 não apareceu em cinco segundos. Nas duas últimas, faltou a primeira linha na grade e a primeira célula esperada na planilha. A série coincidiu com compilações e alterações nos ativos locais. É um registro diagnóstico, sem atribuição causal à rejeição simulada.

O teste agora centraliza a grade, aguarda o cabeçalho medido e a área rolável nos dois eixos e solicita rolagem instantânea. Mantém o limite de cinco segundos por verificação e as asserções de índices, células e cabeçalhos. Após recompilar, passaram 20 de 20 casos nas dez repetições, mais dez execuções do teste de entrega. A CI passa a incluir esses cenários também nos trabalhos de Firefox e WebKit. A causa exata do timeout original permanece em investigação.

## Circuitos simultâneos

O projeto [Omni.Blazor.Interactions](../../benchmarks/Omni.Blazor.Interactions) executa contextos Chromium separados no mesmo servidor local. O ensaio fecha o WebSocket do Blazor no cliente para provocar reconexão automática. Na configuração de reconexão, a retenção de circuitos desconectados do host de teste é de 15 segundos.

No ensaio prolongado, três circuitos foram reconectados antes da montagem do formulário. Cada cliente fez 1.450 ciclos adicionais de montagem e desmontagem com pausa de 500 ms, sem atraso artificial na validação. Os ciclos duraram de 744,0 a 744,7 s por cliente, em paralelo. Houve três aberturas, seis conexões e três fechamentos. As 177 amostras após coleta cobriram 13.059 referências fracas, sem nenhuma viva após estabilização. O heap gerenciado do processo ficou entre 8.720.320 e 8.869.904 bytes nas três leituras iniciais e entre 9.287.288 e 9.666.224 bytes nas finais. A diferença não permite atribuir crescimento a um componente específico.

A versão final do ensaio moveu a interrupção para depois de mostrar um erro e adicionou a verificação individual das reconexões e do descarte. O comando de 1.450 ciclos abaixo repete a carga com essa verificação adicional.

Com o formulário montado, cada um dos três clientes gerou um erro, interrompeu o transporte, voltou a validar e limpou o erro. O servidor confirmou três circuitos abertos, duas conexões por circuito, três fechamentos e três descartes do componente raiz. Cada cliente completou mais 150 ciclos com pausas de 100 ms e validador de 25 ms. Nenhuma das 1.368 referências acompanhadas permaneceu viva após estabilização e coleta nas 21 amostras. O teste falha diante de contagem incorreta de validações, abertura de outro circuito, reconexão ausente ou descarte ausente.

As referências fracas são da tela de trabalho, da grade e do campo principal. O heap após coleta forçada é compartilhado pelos clientes. Somar as medições por cliente duplicaria a memória do servidor. Os ensaios não cobrem sessões de horas, indisponibilidade prolongada, reconexão após expiração ou implantação em produção.

## Investigação do p95 da validação

Para reavaliar o aumento de 1,5 para 2,0 ms observado no lote 130, o mesmo projeto de medição foi compilado com a biblioteca do lote 129 (`a0e68f4`) e com a implementação de formulários do lote 130, preservada no 131. Quatro processos por versão e atraso, alternando a ordem das versões. Cada processo descarta cinco rodadas e mede 25 pares de entradas inválidas e válidas em um formulário com 64 campos. O p95 de cada processo é o 24º valor ordenado. A tabela usa a mediana das quatro medianas e a mediana dos quatro p95, em ms, do evento até a mudança esperada no DOM.

| Atraso | Entrada | Lote 129, mediana / p95 | Lote 130, mediana / p95 |
|---|---|---:|---:|
| Sem atraso, Task.Yield | Inválida | 1,30 / 2,60 | 1,65 / 2,40 |
| Sem atraso, Task.Yield | Corrigida | 1,35 / 2,55 | 1,50 / 2,55 |
| 25 ms, Task.Delay | Inválida | 26,65 / 28,20 | 27,45 / 28,75 |
| 25 ms, Task.Delay | Corrigida | 26,45 / 28,10 | 27,10 / 27,80 |

Sem atraso simulado, o p95 por processo para o valor corrigido variou de 1,6 a 5,7 ms no lote 129 e de 1,9 a 5,3 ms no lote 130. Com atraso, os intervalos foram de 27,5 a 36,0 ms e de 27,1 a 28,9 ms. O p95 medido dentro do validador para a correção com atraso foi de 26,11 e 25,84 ms, respectivamente. O ensaio prolongado também estava ativo na máquina. As medianas aumentaram, mas o aumento anterior do p95 da correção não se repetiu consistentemente. O lote 131 preserva o código de produção de formulários. O atraso simulado não cobre um serviço externo real.

## Reprodução

```powershell
$h = 'benchmarks/Omni.Blazor.Interactions'
dotnet build $h -c Release
pwsh "$h/bin/Release/net10.0/playwright.ps1" install chromium
dotnet run --project $h -c Release --no-build -- 150 100 3 true 25
dotnet run --project $h -c Release --no-build -- 1450 500 3 true 0
dotnet run --project $h -c Release --no-build -- 1 0 1 false 0
dotnet run --project $h -c Release --no-build -- 1 0 1 false 25
dotnet test test/Omni.Blazor.Tests -c Release
dotnet build src/Forneria.Demo/Forneria.Demo -c Release
$b = 'test/Omni.Blazor.BrowserTests'
dotnet build $b -c Release
pwsh "$b/bin/Release/net10.0/playwright.ps1" install chromium firefox webkit
$env:OMNI_BROWSER_HOST = 'server'
foreach ($engine in 'chromium','firefox','webkit') {
    $env:OMNI_BROWSER_ENGINE = $engine
    dotnet test $b -c Release --no-build --filter 'FullyQualifiedName~GridViewportDeliveryTests|FullyQualifiedName~GridWindowBrowserTests'
}
```

Os argumentos são ciclos por cliente, pausa em ms, clientes simultâneos, reconexão e atraso simulado do validador em ms. Os três últimos são opcionais e assumem 1, false e 0. A saída inclui as durações individuais do validador no servidor e um JSON de tempos e memória por cliente. Para comparar revisões, copiar a pasta do projeto de medição sem bin e obj para cada revisão e recompilar.

## Resultado local

A suíte Omni.Blazor.Tests passou com 2.799 testes. Os sete casos de GridWindowBrowserTests e GridViewportDeliveryTests passaram em cada uma das seis combinações de Server e WebAssembly com Chromium, WebKit e Firefox, totalizando 42 execuções. Essa seleção inclui a verificação de entrega e a rolagem nos dois eixos. As dez repetições anteriores foram uma investigação separada. O WebAssembly foi publicado localmente sem a carga opcional wasm-tools e preparado com o caminho base do GitHub Pages.
