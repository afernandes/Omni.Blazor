# Recursos do navegador e recuperação de operações

Ensaio local em Release em 19/12/2026. A recuperação de rascunhos continua opcional. O Playground permaneceu pausado.

## 1. Navegação e memória

Em um circuito do Chromium, o ensaio guardou referências fracas ao campo de nome e ao contêiner de trabalho de cada ciclo. A cada dez ciclos, após coleta forçada, verificou os nós observados e consultou os contadores do navegador pelo protocolo DevTools.

| Ciclo | Heap JS em bytes | Documentos | Nós | Eventos JS | Eventos em window / document | Nós observados ainda vivos |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | 3050940 | 2 | 45 | 34 | 3 / 14 | 0 |
| 20 | 3167540 | 2 | 45 | 34 | 3 / 14 | 0 |
| 30 | 3234584 | 2 | 45 | 34 | 3 / 14 | 0 |
| 40 | 3272224 | 2 | 45 | 34 | 3 / 14 | 0 |
| 50 | 3311256 | 2 | 45 | 34 | 3 / 14 | 0 |
| 60 | 3330952 | 2 | 45 | 34 | 3 / 14 | 0 |
| 70 | 3398844 | 2 | 45 | 34 | 3 / 14 | 0 |
| 80 | 3416248 | 2 | 45 | 34 | 3 / 14 | 0 |
| 90 | 3434344 | 2 | 45 | 34 | 3 / 14 | 0 |
| 100 | 3451100 | 2 | 45 | 34 | 3 / 14 | 0 |

Ao final, nenhuma das 500 referências .NET monitoradas permanecia viva. O heap JS aumentou 400.160 bytes entre as amostras 10 e 100. A lista de referências fracas cresce durante o ensaio. Esses dados não isolam a origem do crescimento nem descartam retenções em outros objetos.

## 2. Descarte de editor e arquivos

O teste do editor registrou sete chamadas JS quando esperava quatro. O descarte agora interrompe a continuação do comando assíncrono. No upload, o descarte libera a seleção, e um evento atrasado do campo nativo não repõe arquivos. OmniFileUploadLimitsTests também cobre a remoção de FilesExpression e a troca de nome ou formulário. A remoção limpa o identificador do modelo antigo, e o registro anterior é desfeito antes da nova associação. O componente não assume a propriedade de streams abertos pelo consumidor.

## 3. Troca de provedor

Seis casos em ProviderRaceTests cobrem sucesso e falha tardios após a troca do provedor em OmniAutoComplete, OmniSelect e OmniMultiSelect. Os provedores antigos ignoram o cancelamento de propósito. A resposta atual prevaleceu em todos os casos.

## 4. Interrupção do processo SQLite

O processo filho terminou imediatamente antes ou após o commit. Antes, a reabertura mostrou a versão 1 sem recibo. Depois, mostrou a versão 2 com recibo. A repetição da operação terminou na versão 2 nos dois casos. O teste verifica atomicidade nessas duas fronteiras e não simula falha de energia ou interrupção no interior de SQLite.

## 5. Reconexão

No host HTTP local, uma desconexão com recibo pendente exigiu reconexão e consulta do resultado. Chromium, Firefox e WebKit registraram, cada um, dois circuitos, uma reconexão, quatro POSTs no cenário completo, um commit, uma consulta de recibo, dois conflitos e cinco validações, uma cancelada. O host usa dados e identidades de teste.

Na página de validação do Showcase, uma execução em Firefox encontrou zero mensagens após a reconexão. Essa amostra isolada não distingue expiração de ausência da mensagem. O teste passou a interromper o socket quando o botão fica desabilitado no estado de validação e observar as confirmações desde antes do clique até o desaparecimento da mensagem. O cenário revisado registrou uma única confirmação em cada motor.

## 6. Estados acessíveis

Nos três seletores, a sequência de carregamento, erro, nova tentativa e resposta vazia falhava por ausência de uma mensagem com papel de status no último estado. ProviderAccessibilityTests verifica os anúncios no DOM e a separação entre mensagens e opções. Desativar o controle durante uma consulta cancelou o token e manteve o painel fechado após a resposta atrasada nos três seletores. A validação com leitores de tela continua pendente.

## Validação

Passaram os 3.066 testes do projeto Omni.Blazor.Tests e os 47 cenários selecionados em cada motor no Showcase Server. No Firefox, o conjunto passou na repetição após a mudança no teste de reconexão. Em Chromium e WebKit, o cenário revisado também passou isoladamente. Os testes do Showcase cobrem as mudanças nos seletores e no editor. A troca de vínculo do upload foi verificada em bUnit. Os scripts de segurança assíncrona, localização e tokens passaram. A verificação de espaços em branco dos arquivos C# alterados terminou com código zero e aviso de carregamento do workspace.

## Reprodução

A partir da raiz, com os navegadores Playwright instalados, execute em PowerShell.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release
dotnet build src/Forneria.Demo/Forneria.Demo -c Release
dotnet build test/Omni.Blazor.BrowserTests -c Release
$filter = 'FullyQualifiedName~CircuitRecoveryBrowserTests|FullyQualifiedName~SelectBrowserTests|FullyQualifiedName~HtmlEditorPasteBrowserTests|FullyQualifiedName~AdvancedControlAccessibilityBrowserTests|FullyQualifiedName~AdvancedDataEntryBrowserTests'
foreach ($engine in 'chromium','firefox','webkit') {
    $env:OMNI_BROWSER_ENGINE = $engine
    dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter $filter
}
Push-Location benchmarks/Omni.Blazor.Interactions
dotnet run --no-launch-profile -c Release -- --navigation
dotnet run --no-launch-profile -c Release --no-build -- --durability
foreach ($engine in 'chromium','firefox','webkit') {
    dotnet run --no-launch-profile -c Release --no-build -- --http $engine
}
Pop-Location
```
