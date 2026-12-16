# Persistência do DataGrid e acessibilidade no Firefox

Investigação local no Windows em 16/12/2026, iniciada sobre o commit `e5aae94` do PR #146. Os resultados abaixo complementam os [lotes 203 a 209](203-209-overlays-navegacao.md). Playground pausado.

## Ordem da gravação e da remoção

Em `DataGridPersistenceOrderTests.ResetViewStateAsync_SaveInFlight_RemovesAfterSave`, uma execução da suíte registrou `storageRemove` antes de o teste concluir a gravação simulada. A grade serializa gravação e remoção com `_viewStatePersistGate`, liberado em `finally` mesmo quando a gravação falha.

O manipulador padrão do bUnit 2.15.2 encerra invocações pendentes após `BunitContext.DefaultWaitTimeout`. Em uma reprodução controlada, mantivemos o teste anterior sem responder a `storageSet` até 300 ms além desse limite. A tarefa terminou com `JSRuntimeInvocationNotSetException`, liberando a fila. Isso explica como a asserção antiga podia falhar. O log original registrou apenas a asserção e não permite confirmar a exceção daquela execução.

O teste agora sinaliza a entrada da chamada para `omni.grid.sample` e controla a conclusão com `PendingGridSaveHandler`. Ele confirma que a busca voltou ao estado inicial enquanto a gravação e o reset permanecem pendentes. Verifica que nenhuma remoção ocorreu antes da liberação e exige uma gravação e uma remoção ao final. O teste cobre respostas `true` e `false` do armazenamento. O prazo de cinco segundos protege a espera do teste sem concluir a operação simulada.

O ensaio com os mesmos 300 ms adicionais passou nos dois casos. Retiramos o atraso do teste permanente. Em 15 execuções isoladas, passaram os 90 casos de ordenação. A implementação da grade e os limites globais do bUnit permaneceram intactos.

## Encerramento do Firefox durante o axe

Reproduzimos `TargetClosedException: Page crashed` no Firefox 159 do Microsoft.Playwright 1.65.2 ao analisar o editor “Novo cliente”. O teste original e a regressão ampliada falharam na análise do editor. Havia registro semelhante no diálogo do [EntityPicker](127-seletores.md).

Atualizamos a referência central de Microsoft.Playwright para 1.66.0, usada pelos testes de navegador e pelo benchmark de interação. O instalador dessa versão usa Firefox 162, revisão 1586. O teste agora abre, analisa e fecha o editor duas vezes na mesma página antes de continuar com o menu e a confirmação de exclusão. Preservamos todas as regras do axe, sem novas tentativas automáticas em caso de falha.

No Firefox 162, o teste ampliado passou em três execuções isoladas. Os cenários de DataGridForm e EntityPicker passaram tanto em Server quanto em WebAssembly. O CI passa a instalar o Firefox no job de Windows e a executar esses dois cenários no Server. A comparação identifica uma combinação funcional de navegador e driver. A causa interna do encerramento no Firefox 159 continua indeterminada.

## Reprodução local

Com .NET 10 e PowerShell na raiz, execute em Release. Repita o último comando com `OMNI_BROWSER_HOST` definido como `wasm` para verificar o segundo host.

```powershell
dotnet build Omni.Blazor.slnx -c Release
dotnet test test/Omni.Blazor.Tests -c Release --no-build --filter "FullyQualifiedName~DataGridPersistenceOrderTests"
pwsh test/Omni.Blazor.BrowserTests/bin/Release/net10.0/playwright.ps1 install firefox
$env:OMNI_BROWSER_ENGINE = "firefox"
$env:OMNI_BROWSER_HOST = "server"
dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter "FullyQualifiedName~DataGridFormBrowserTests.DataGridForm_showcase_has_no_axe_violations|FullyQualifiedName~AdvancedDataEntryBrowserTests.EntityPicker_selects_a_local_entity_and_dialog_is_accessible"
```

## Validação complementar

| Execução local | Resultado |
| --- | --- |
| Suíte da biblioteca em Release | 2.911 aprovados em cada uma das três execuções |
| Matriz descrita nos lotes 203 a 209 | 30/30 em Chromium Server, Chromium WebAssembly, Firefox Server e WebKit Server |
| Filtros do CI para Firefox e WebKit no Server | 132/132 em cada navegador |
| Compilação do benchmark de interação com a nova dependência | 0 erros, 0 avisos |

As matrizes têm testes em comum. O verificador de formatação dos arquivos C# alterados terminou com código zero e avisos de carregamento do workspace. Os controles de segurança assíncrona, tokens e localização passaram.

### Observação independente sobre a altura das linhas

Na primeira execução do PR #146 no Firefox Linux, `GridHeaderBrowserTests.Loading_AllDensities_KeepsNumericAlignmentAndRestoresData` mediu uma diferença de 6,45 px para o limite de 3 px. O mesmo teste passou em cinco repetições no Firefox 159 do Windows. Em cinco medições por densidade no Firefox 162 local, as alturas com dados e com skeleton foram respectivamente 35,40 e 33,85 px em compact, 45,40 e 43,85 px em comfortable e 53,40 e 51,85 px em spacious. A diferença foi de 1,55 px nos 15 casos. A causa da divergência no Linux permanece indeterminada. Mantivemos o limite de 3 px.
