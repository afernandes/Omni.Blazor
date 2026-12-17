# Memória, reconexão, consultas remotas e composição de texto

## Navegação prolongada

Medição em Windows, Chromium e Blazor Server, sobre o conteúdo do PR #152 antes das correções adicionais de composição. Cada ciclo sai de TextBox, abre Numeric e volta a TextBox no mesmo documento e circuito. O host executa os binários Release em ambiente Development. Uma primeira série de 300 ciclos terminou com zero referências vivas entre os 300 campos amostrados. Na segunda série, a lista de referências fracas foi esvaziada a cada coleta para limitar o efeito da instrumentação.

Para reproduzir a segunda série, use Python com Playwright e Chromium instalados, o SDK .NET 10 e dotnet-gcdump no PATH. Na raiz do repositório, execute

```powershell
dotnet build src/Forneria.Demo/Forneria.Demo -c Release
python benchmarks/navigation_memory.py --cycles 1000
```

O script cria e encerra seu próprio servidor local. Cada amostra aguarda 350 ms, solicita duas coletas via CDP e conta quantos dos primeiros campos numéricos visitados desde a última amostra ainda são alcançáveis por WeakRef. Depois executa dotnet-gcdump report no PID do host. As coletas forçadas alteram a execução. Esta medição avalia retenção após coleta e não representa latência ou consumo de pico.

| Ciclos | Heap JS usado (bytes) | Heap .NET (bytes) | Objetos .NET |
| ---: | ---: | ---: | ---: |
| 10 | 2763820 | 14144517 | 126806 |
| 25 | 2844212 | 12499899 | 126676 |
| 50 | 2860020 | 12694415 | 126839 |
| 100 | 2872388 | 12487491 | 126651 |
| 150 | 2894420 | 12986911 | 126698 |
| 200 | 2903348 | 12330951 | 126722 |
| 250 | 2916884 | 12223095 | 126652 |
| 300 | 2941940 | 12478595 | 126574 |
| 350 | 2961324 | 12472243 | 126513 |
| 400 | 2978360 | 12106451 | 126448 |
| 450 | 2979532 | 12118787 | 126570 |
| 500 | 2979448 | 12724279 | 126648 |
| 550 | 2986600 | 12002239 | 126418 |
| 600 | 2982112 | 12594647 | 126506 |
| 650 | 2987944 | 12236799 | 126449 |
| 700 | 2987944 | 11903643 | 126340 |
| 750 | 2990020 | 11508880 | 125551 |
| 800 | 2991044 | 11827528 | 125585 |
| 850 | 2993576 | 12152336 | 125611 |
| 900 | 2993560 | 12157932 | 125740 |
| 950 | 2993612 | 12160868 | 125722 |
| 1000 | 2994064 | 11837372 | 125648 |

Nas 22 amostras houve 3.438 nós DOM, 41 listeners JS, oito instâncias de DotNetObjectReference e 12 de OmniTextBox. Nenhum dos mil campos observados continuou vivo na amostra correspondente e o relatório gerenciado não listou instâncias de OmniNumeric. O crescimento do heap JS foi de 215.628 bytes do ciclo 10 ao 500 e 14.616 bytes do 500 ao 1.000. O heap .NET oscilou sem tendência sustentada de alta. Os dados não justificam mudar o gerenciamento de memória desse fluxo. A medição não cobre várias sessões simultâneas, o heap do WebAssembly ou uso contínuo por horas.

Após a correção do tratamento de composição, uma nova execução de 300 ciclos confirmou nas oito amostras os mesmos 3.438 nós, 41 listeners e oito referências de interop. Os 300 campos monitorados foram liberados. No ciclo 300, o heap JS passou de 2.941.940 bytes na série longa anterior para 2.953.240 bytes na nova execução. O heap .NET mediu 12.478.595 e 14.284.836 bytes, respectivamente. São processos distintos e as diferenças estão dentro da variação observada durante os testes. Não foram usadas como critério de aprovação.

## Reconexão e dados remotos

- CircuitRecoveryBrowserTests interrompe o WebSocket do circuito e exige outro socket no mesmo documento. Aguarda o fim da recuperação do circuito, pois o WebKit já tinha o transporte aberto enquanto a tela de reconexão ainda estava visível. Verifica uma confirmação durante validação assíncrona, o resultado de uma busca e da consulta seguinte, e a edição de célula com confirmação do rascunho após reconexão. São operações do showcase com dados controlados. Não há repetição automática de gravações, simulação de perda definitiva do circuito ou garantia de idempotência no servidor.
- GridRemoteWindowTests simula falha de comunicação ao recuperar uma página removida. A exceção é reportada uma vez e o botão de nova tentativa recupera a página restante. A sequência de paginação, busca, ordenação e atualização cancela a requisição antiga e descarta sua falha tardia. Os dois testes passaram com a lógica existente.

## Regressões de teclado e foco

- Na busca do grid, seta e Enter durante a composição selecionavam a segunda linha. Agora o cursor permanece na primeira e apenas Enter após a composição seleciona a linha.
- Em dois diálogos sobrepostos, Enter durante a composição acionava Salvar. Os testes do módulo de overlays usam elementos de teste controlados. Cobrem Tab e Shift+Tab, restauração do foco ao fechar cada camada, Enter como Tab, confirmação, cancelamento e Escape em popovers aninhados.
- Usando Input.imeSetComposition e Input.insertText no Chromium, o último input ainda estava marcado como composição e era seguido apenas por compositionend. Antes, a máscara mostrava 123456 e o Numeric mostrava 123. Depois, os mesmos passos produziram 123.456 e 1,23. O listener dá prioridade ao evento final nativo e evita o envio complementar se o evento chegar, o valor mudar ou o listener for removido. Os testes reproduzem as duas sequências e o descarte.
- O teste de toque em 360 × 800 verifica os limites horizontais das teclas do primeiro teclado padrão após o recolhimento do menu móvel, digitação e Backspace. A emulação e o protocolo do Chromium não substituem validação com teclado do sistema operacional e aparelhos físicos.

## Resultado local após as correções

- Builds Release de Server e WebAssembly concluídos sem avisos ou erros. A verificação de formatação nos arquivos C# passou com aviso ao carregar o workspace.
- 2.962 testes da biblioteca e 42 testes dos scripts passaram. As verificações de segurança assíncrona e localização passaram.
- Em Chromium, Firefox e WebKit, 14 casos por motor em Server e 11 em WebAssembly passaram na rodada final, totalizando 75 execuções. Os três casos adicionais dependem do circuito do Blazor Server.
- Para repetir a seleção, use o projeto test/Omni.Blazor.BrowserTests em Release com OMNI_BROWSER_HOST definido como server ou wasm e OMNI_BROWSER_ENGINE como chromium, firefox ou webkit. Filtre pelos métodos que contêm CompositionEnd_Optional, Numeric_Composition, Masked_Composing, TagInput_ComposingEnter, Dialog_Composition, VirtualKeyboard_Narrow, Escape_NestedPopovers, Dialog_StackedOverlays, Numeric_RepeatedNavigation e Numeric_auto_decimal_separator. Em Server, inclua também CircuitRecoveryBrowserTests.
