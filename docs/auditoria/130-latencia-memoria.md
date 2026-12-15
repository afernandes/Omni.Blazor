# Lote 130 · Latência de interação e memória do circuito

O Playground continua pausado. Os ensaios usam a biblioteca diretamente. A base é o lote 129 (`6232e79`). A comparação usa o mesmo programa de medição e dados nos dois lados.

## Trabalho por operação e regressões

| Cenário | Antes | Depois | Teste em InteractionCostTests |
|---|---:|---:|---|
| Ordenar crescente, 100.000 linhas, página de 20 | 1.847.102 comparações | 161.509 | `Sort_LargePagedSource_OrdersOnlyRequestedWindow` |
| Avançar à segunda página | 1.847.102 | 161.540 | Mesmo teste |
| Ordenar decrescente | 1.841.451 | 178.336 | Mesmo teste |
| Buscar 1 com ordenação ativa, 40.951 correspondências | 711.785 | 84.175 | `Search_OrderedLazySource_EnumeratesOnceAndOrdersOnlyFilteredWindow` |
| 100 notificações sem mudança de validade, com e sem ícone | 100 renderizações por campo | 0 | `NotifyValidationStateChanged_UnchangedValidity_SkipsUnrelatedTextBoxes` |
| Segunda mensagem no campo já inválido | 1 renderização por campo | 0 | Mesmo teste |

- A grade local conta os resultados antes da ordenação. Uma consulta sem contagem disponível é materializada uma vez. A ordenação permanece adiada até a seleção da página com `Skip` e `Take`. O LINQ ainda examina os dados e pode alocar estruturas proporcionais à entrada. Agrupamento, agregados e visualização sem paginação continuam considerando o conjunto completo.
- Executados contra a DLL do lote 129, quatro casos falharam pelos custos acima e o de estabilidade passou. Os cinco passaram com as mudanças. A origem da busca foi percorrida uma vez em ambas as medições. `Sort_DuplicateKeysAndFilteredLastPage_PreservesStableOrder` verifica empates e última página incompleta.
- A sequência de ordenação e paginação fez zero chamadas JS adicionais no bUnit antes e depois. A suíte exige esse limite e no máximo oito comparações por linha do conjunto considerado nas massas fixas. O limite depende do algoritmo do runtime e deve ser reavaliado em migrações.
- O OmniTextBox verifica se a classe de erro precisa mudar quando recebe a notificação do EditContext. O teste também exige que a primeira mensagem ative a classe e a limpeza a remova. Subclasses e outros controles mantêm a atualização anterior. A apresentação das mensagens continua independente.

## Latência no Chromium

Windows, SDK .NET 10.0.405, Release, Blazor Server local, GC de estação de trabalho. Em cada processo, cinco rodadas de aquecimento e 25 medidas por ação. Cada célula traz a mediana e o p95 em milissegundos, agregados separadamente pela mediana de três processos. O p95 de cada processo é a 24ª observação em ordem crescente. A segunda série desativa a compilação em camadas para examinar a variação do JIT.

| Ação | Padrão antes | Padrão depois | Sem camadas antes | Sem camadas depois |
|---|---:|---:|---:|---:|
| Buscar 99999 | 4,9 / 15,5 | 5,4 / 11,6 | 5,1 / 15,1 | 5,0 / 11,8 |
| Limpar busca | 1,6 / 2,3 | 1,7 / 2,0 | 1,5 / 2,0 | 1,5 / 2,0 |
| Ordenar crescente | 28,6 / 96,5 | 7,7 / 18,6 | 47,2 / 57,7 | 5,6 / 15,4 |
| Avançar página | 26,9 / 96,7 | 8,6 / 26,4 | 46,0 / 61,8 | 5,9 / 31,2 |
| Buscar 1 com ordem ativa | 20,0 / 46,1 | 10,9 / 23,4 | 24,1 / 33,1 | 10,2 / 25,2 |
| Limpar busca mantendo ordem | 24,4 / 100,2 | 9,3 / 21,9 | 47,8 / 59,1 | 6,4 / 21,2 |
| Ordenar decrescente | 23,6 / 102,4 | 10,9 / 27,0 | 45,3 / 60,8 | 6,8 / 21,3 |
| Remover ordem | 1,4 / 1,9 | 1,4 / 1,9 | 1,3 / 1,7 | 1,2 / 1,6 |
| Digitar valor inválido | 1,0 / 1,5 | 1,0 / 1,3 | 0,9 / 1,3 | 0,9 / 1,5 |
| Corrigir valor | 0,9 / 1,5 | 1,0 / 2,0 | 0,9 / 1,4 | 0,8 / 2,0 |

A medição vai do disparo programático do evento à mutação esperada no DOM, incluindo a ida e volta ao servidor local. Não mede a pintura, a rede de produção ou o desempenho em WebAssembly. A grade usa 100.000 inteiros em ordem determinística e página de 20. O formulário tem 64 caixas de texto no mesmo contexto e um validador com `Task.Yield()`, sem atraso de serviço externo. A validação aguarda tanto a classe quanto o alerta.

O ganho de tempo se concentrou nas ações com ordenação. Não houve ganho consistente na busca simples nem na digitação. O p95 da correção de um valor inválido aumentou nas duas séries. O benefício demonstrado no formulário é a eliminação de renderizações redundantes. A CI executa os testes de contagem na suíte normal, sem impor limites de tempo sensíveis à máquina.

## Memória após desmontagem

O mesmo circuito alterna montagem e desmontagem da tela com grade, formulário e OmniHidden por mais 1.500 ciclos com pausa de 100 ms. Depois da fase de interação e a cada 25 ciclos, uma atualização de estabilização precede a chamada a `GC.GetTotalMemory(true)`. A primeira amostra inclui a desmontagem da fase de interação. Cada desmontagem acompanha três referências fracas, uma para a tela, uma para a grade e uma para o campo editado.

| Revisão | Duração dos ciclos | Bytes iniciais | Bytes finais | Pico de referências vivas após coleta |
|---|---:|---:|---:|---:|
| Antes | 171,0 s | 6.353.464 | 8.058.216 | 0 |
| Depois | 171,6 s | 10.061.840 | 4.245.656 | 0 |

As 61 coletas por execução cobrem 4.503 referências por revisão, descartando as já coletadas a cada amostra. A memória gerenciada inclui o servidor e o código de medição, exclui o processo do navegador e pode oscilar com a carga da máquina. Uma execução prolongada por revisão não permite atribuir a diferença em bytes às otimizações nem descartar vazamentos em sessões de horas.

## Validação local

A suíte Omni.Blazor.Tests passou com 2.799 testes. A seleção de regressão de grade, seletores e formulários executou 17 casos por combinação de Server e WebAssembly com Chromium, Firefox e WebKit. As seis combinações passaram. No primeiro ensaio em Server com Firefox, o teste de rolagem nos dois eixos excedeu cinco segundos ao aguardar a coluna 51. A repetição dos 17 casos em isolamento passou sem alterar o código ou o limite de espera. A causa do timeout permanece indeterminada. A publicação local de WebAssembly usou a configuração disponível sem a carga opcional wasm-tools.

## Reprodução

Na raiz, em PowerShell, usar o [projeto de medição](../../benchmarks/Omni.Blazor.Interactions) em ambas as revisões. Para medir a base anterior, copiar para ela apenas a pasta desse projeto, sem bin e obj.

```powershell
$project = 'benchmarks/Omni.Blazor.Interactions'
dotnet build $project -c Release
pwsh "$project/bin/Release/net10.0/playwright.ps1" install chromium
1..3 | ForEach-Object { dotnet run --project $project -c Release --no-build -- 250 }
$env:DOTNET_TieredCompilation = '0'
1..3 | ForEach-Object { dotnet run --project $project -c Release --no-build -- 250 }
Remove-Item Env:DOTNET_TieredCompilation
dotnet run --project $project -c Release --no-build -- 1500 100
dotnet test test/Omni.Blazor.Tests -c Release --filter 'FullyQualifiedName~InteractionCostTests' --logger 'console;verbosity=detailed'
```

O primeiro argumento é a quantidade de ciclos adicionais, o segundo é a pausa em milissegundos por montagem. A última linha do programa contém JSON com os tempos, amostras de memória e duração da fase de ciclos. Para investigar sessões de horas, ampliar os ciclos e incluir carga concorrente e reconexões.
