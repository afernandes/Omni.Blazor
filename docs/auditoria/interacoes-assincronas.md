# Interações assíncronas e navegação por teclado

Execução local de 19/12/2026 em Release. O Playground permaneceu pausado e a recuperação de rascunhos continua opcional.

## 1. Crescimento do heap no Chromium

O cenário --navigation-long repete o percurso do [ensaio inicial](recursos-navegador.md) em um circuito. A cada dez ciclos verifica dois nós por ciclo após coleta forçada e descarta as vinte referências fracas do lote. As [50 amostras](evidencias/heap-navegacao-500.csv) registram as contagens do protocolo DevTools.

| Ciclo | Heap JS em bytes | Crescimento desde a linha anterior |
| ---: | ---: | ---: |
| 10 | 3.053.896 | — |
| 100 | 3.458.580 | 404.684 |
| 200 | 3.524.812 | 66.232 |
| 300 | 3.573.500 | 48.688 |
| 400 | 3.590.616 | 17.116 |
| 500 | 3.612.300 | 21.684 |

O crescimento entre 10 e 100 foi de 400.160 bytes no ensaio anterior e 404.684 neste. Limitar a lista de referências não eliminou o aumento. O ritmo caiu após os primeiros 100 ciclos, com variações nos intervalos seguintes. Os contadores ficaram em 45 nós, 2 documentos e 34 registros de eventos, 3 em window e 14 em document. Nenhum dos mil nós amostrados ficou vivo na verificação de seu lote. Ao fim, o ensaio encontrou zero das 2.500 referências .NET ainda vivas.

A comparação entre duas execuções não atribui causalidade. Para localizar a origem do crescimento residual, comparar objetos retidos e seus caminhos até as raízes do GC em snapshots do heap após o aquecimento. Não há evidência suficiente para introduzir cache ou outra otimização no código da biblioteca.

## 2. Upload

OmniFileManagerTests reproduziu quatro combinações de troca de provedor ou pasta com êxito ou erro tardio. A troca agora cancela a operação anterior, libera a nova origem e impede que a conclusão antiga altere seu estado. Um teste adicional simula falha de transporte e envia um arquivo substituto. UploadFileContentTests cobre cancelamento durante cópia e fechamento do stream. O cancelamento local não desfaz uma gravação que o servidor já aceitou.

## 3. DataGrid

As ações da linha ficavam bloqueadas após cancelamento do callback. O teste SaveAsync_CancelledCallback_RestoresOnlyCurrentEditor verifica que a linha original permanece editável, que uma instância substituta não herda a edição e que é possível cancelar novamente. A confirmação de alterações no armazenamento externo continua sob responsabilidade do consumidor.

## 4. Formulários

A troca do validador durante o envio permitia aprovação pela regra anterior. A remoção de uma regra mantinha sua mensagem. OmniFormTests cobre a invalidação do envio, a execução da nova regra, a preservação de mensagens externas e a ausência de notificação na montagem com regra inalterada.

## 5. Sobreposição e foco

A matriz inclui diálogos e popovers aninhados, Escape, retorno de foco, painéis recortados, tooltips sobre calendários, teclado e verificações automatizadas com axe. O teste de paginação reproduziu que a quinta opção não aparecia ao avançar além das quatro opções iniciais. O painel mantém o foco no controle e atualiza aria-activedescendant ao carregar a página seguinte.

## 6. Acessibilidade por teclado

OmniSelect e OmniAutoComplete aceitam seta para baixo no fim da página e Enter para repetir uma consulta com erro. A repetição por clique continua coberta. No OmniCalendar, o texto de Tooltip ou de title promovido fica disponível como descrição do botão do dia e do grupo com foco. A descrição acompanha as setas sem depender de hover. A homologação humana com NVDA e VoiceOver continua pendente.

O menu flutuante leva o foco à primeira ação habilitada e o devolve ao acionador com Escape. A composição de texto e a tecla já tratada pelo controle interno não devem fechar o menu. O MultiSelect obtém aria-expanded e aria-controls do estado real do painel para que a remoção e a atualização do acionador ocorram juntas. Um observador de mutações no teste verifica esse instante.

No calendário, com AutoFocus, o teste registrou três chamadas de foco para montagem, seta e Page Down. Com a remoção da chamada após cada navegação, registrou só a inicial. Isso evita que o calendário capture novamente o foco depois de Tab.

### Estabilidade da medição no WebKit

Em uma investigação local com doze aberturas da lista Mesa, três execuções tiveram deslocamento da página apesar do bloqueio da ação nativa de End e da rolagem interna correta de 152 pixels. A preparação agora cria o contexto no tamanho de tela alvo, aguarda seis quadros estáveis com o controle visível e evita repetir a rolagem a cada quadro. Nas doze repetições seguintes, a posição permaneceu estável. O teste não reposiciona o controle depois da tecla e conserva a tolerância de um pixel.

## Resultado local

Passaram 3.083 testes .NET em Release. No Showcase Server, a rodada final de Release passou em 60 de 60 cenários por motor, em Chromium, Firefox e WebKit. Houve também uma execução focada de Debug com 17 de 17 por motor. Na preparação do teste de borda, o WebKit reportou 510,1875 pixels para o fim de um controle em uma tela de 510 pixels. A preparação arredonda a coordenada para o pixel mais próximo antes de validar a posição inicial. As verificações após a tecla continuam exigindo a opção visível, o foco correto e o vínculo com a opção ativa.

Passaram as verificações de segurança assíncrona, localização, tokens e sintaxe do módulo de navegação. A verificação de formatação C# terminou com sucesso e aviso de carregamento do workspace. A CI do PR 161 cobre a revisão anterior, separada deste lote.

## Reprodução

```powershell
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --navigation-long
dotnet test test/Omni.Blazor.Tests -c Release
dotnet build src/Forneria.Demo/Forneria.Demo -c Release
$filter = 'FullyQualifiedName~OptionPanelBrowserTests|FullyQualifiedName~SelectBrowserTests|FullyQualifiedName~OverlayInteractionBrowserTests|FullyQualifiedName~OverlayAccessibilityBrowserTests|FullyQualifiedName~PopupAccessibilityBrowserTests|FullyQualifiedName~ChoiceKeyboardBrowserTests|FullyQualifiedName~CalendarInteractionBrowserTests|FullyQualifiedName~DemoUploadHostTests|FullyQualifiedName~CircuitRecoveryBrowserTests|FullyQualifiedName~FabMenuBrowserTests'
foreach ($engine in 'chromium','firefox','webkit') {
    $env:OMNI_BROWSER_ENGINE = $engine
    dotnet test test/Omni.Blazor.BrowserTests -c Release --filter $filter
}
```
