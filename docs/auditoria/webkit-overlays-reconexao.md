# Teclado, overlays, comandos, seletores, reconexão e memória

Rodada de 17/12/2026 iniciada a partir dos cinco commits do PR #155, com o Playground pausado. As verificações do PR cobrem apenas sua própria revisão.

## 1. WebKit e foco do menu de ações

Em [DataGridFormBrowserTests](../../test/Omni.Blazor.BrowserTests/DataGridFormBrowserTests.cs), o cenário de reabertura continua exigindo foco no primeiro item, navegação com seta, Escape e restauração do botão. O diagnóstico retém até 64 eventos de teclado, ponteiro e foco. Em caso de falha, registra a revisão do menu e o elemento ativo e salva o trace em TestResults/focus. O CI inclui esses arquivos no artefato de falhas. Os valores digitados não são coletados pelo registro de eventos. O trace contém imagens e DOM do showcase.

O cenário original passou em cinco execuções isoladas no WebKit com WebAssembly. O episódio da rodada anterior permanece sem causa confirmada. Os dois casos de teclado abaixo foram reproduzidos separadamente.

## 2. Ciclo de vida e foco

- O descarte durante setupOverlay podia desmontar a camada antes de concluir a ativação. OverlayLifecycle, compartilhado por Drawer, SplitView, Overlay e BottomSheet, serializa as transições e registra se adquiriu o bloqueio de rolagem. Uma camada que não bloqueou a rolagem não a libera ao sair.
- A alteração externa de Open no Popover exibia o painel sem registrar Escape ou clique externo. Além disso, o retorno tardio de OpenChanged podia remover os registros de uma reabertura. A sincronização agora acompanha a renderização e o descarte aguarda a operação em andamento.
- Durante a montagem de um novo popover, o Escape podia ser capturado pelo registro antigo. O teste no módulo real registrava "old" e agora exige "local". A sequência de abertura de três menus do SplitButton também exercita o retorno ao respectivo gatilho.

Regressões em [OverlayLifecycleTests](../../test/Omni.Blazor.Tests/Services/OverlayLifecycleTests.cs), [OmniPopoverTests](../../test/Omni.Blazor.Tests/Components/Overlay/OmniPopoverTests.cs) e [OverlayInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/OverlayInteractionBrowserTests.cs).

## 3. Reentrada em comandos

Button, ação primária do SplitButton e MenuItem executavam duas chamadas quando o segundo acionamento chegava antes da conclusão do primeiro. [AsyncActivationTests](../../test/Omni.Blazor.Tests/Components/Buttons/AsyncActivationTests.cs) exige uma chamada pendente, aria-busy enquanto ela executa e uma segunda chamada válida depois. A proteção é local à instância e ao tempo de vida da tarefa retornada. A aplicação continua responsável pela idempotência do processamento remoto.

## 4. Seletores

Select, MultiSelect e AutoComplete continuavam oferecendo a próxima página quando o provedor devolvia uma página vazia com total antigo. A consulta para no último deslocamento alcançado e mantém as opções anteriores. Uma página curta com itens permite avançar. A troca da fonte cancela a consulta anterior sem acrescentar resultados atrasados. Também se verifica estouro no cálculo de deslocamento.

No WebKit com Server, a instrumentação observou Enter no MultiSelect antes de o módulo registrar o listener. Sem o módulo, os testes de Enter, Espaço e seta para baixo falhavam. Agora o componente recebe a tecla durante a inicialização e o módulo impede um segundo acionamento quando já está instalado.

Regressões em [OptionRequestRaceTests](../../test/Omni.Blazor.Tests/Components/Inputs/OptionRequestRaceTests.cs), [OmniMultiSelectTests](../../test/Omni.Blazor.Tests/Components/Inputs/OmniMultiSelectTests.cs) e [ChoiceKeyboardBrowserTests](../../test/Omni.Blazor.BrowserTests/ChoiceKeyboardBrowserTests.cs).

## 5. Reconexão do Server

[CircuitRecoveryBrowserTests](../../test/Omni.Blazor.BrowserTests/CircuitRecoveryBrowserTests.cs) encerra o WebSocket do circuito e exige um novo socket e o fim da recuperação no mesmo documento. Os dois novos cenários preservam uma confirmação pendente, o retorno de foco e a reutilização do gatilho, além do rascunho do editor e de uma inclusão interrompida na transição de aria-busy. Depois da recuperação, a consulta deve mostrar um único registro correspondente. O provedor é o do showcase. Os testes não simulam perda definitiva do circuito nem comprovam unicidade em um banco de produção.

## 6. Retenção em uso prolongado

O [perfil do Chromium](evidencias/retencao-overlays-500.json) foi obtido com Playwright e CDP, em um host WebAssembly Release local. O teste usou dez ciclos de aquecimento antes da abertura de referência, depois 500 ciclos medidos por fluxo. As amostras dos ciclos 0, 250 e 500 foram coletadas com o painel fechado após dois quadros de renderização e coleta explícita de lixo. No Drawer, o objeto transitório é o backdrop. O painel lateral continua montado por projeto.

| Fluxo | Nós DOM nas três amostras | Listeners nas três amostras | Elementos vivos no fim | Heap JS inicial em bytes | Ciclo 250 | Ciclo 500 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Dialog | 3.096 | 42 | 0/500 | 5.067.476 | 5.509.156 | 5.593.464 |
| BottomSheet | 3.182 | 43 | 0/500 | 5.112.944 | 5.561.416 | 5.645.876 |
| Popover | 2.880 | 42 | 0/500 | 5.062.388 | 5.498.472 | 5.600.532 |
| Drawer | 331 | 43 | 0/500 | 4.439.680 | 4.782.656 | 4.855.160 |
| Menu de contexto | 3.579 | 47 | 0/500 | 5.167.884 | 5.620.900 | 5.742.844 |

O crescimento do heap JS na segunda metade foi menor que na primeira nos cinco cenários. O perfil inclui a instrumentação e a própria lista de referências fracas. Não houve retenção crescente de elementos monitorados ou de listeners. Essas amostras não demonstram estabilização completa do heap, nem avaliam o heap gerenciado, sessões simultâneas ou uso por horas.

Para reproduzir, inicie o host WebAssembly em Release e passe sua origem ao script. O script usa somente páginas do showcase.

```powershell
dotnet run --project src/Forneria.Demo/Forneria.Demo.Wasm -c Release -- --urls http://127.0.0.1:5184
# Em outro terminal
python scripts/showcase_overlay_retention.py http://127.0.0.1:5184 perfil.json --cycles 500
```


## Validação local

- Builds Release do Server, WebAssembly e BrowserTests concluídos sem erros ou avisos.
- A seleção de regressões de navegador passou em 153 execuções. Em cada motor (Chromium, Firefox e WebKit), foram 28 no Server, incluindo cinco de reconexão, e 23 no WebAssembly.
- A suíte completa da biblioteca passou com 3.026 testes e nenhum ignorado. Em uma execução concorrente com os navegadores, houve dois estouros de tempo em OmniEntityPickerTests e OmniTransferQueueTests. Ambos passaram em três repetições isoladas e na execução completa posterior. A causa dos estouros continua sem confirmação.
- Passaram os 66 testes do manifesto e as duas execuções de descoberta Python (28 em scripts/tests e 37 em scripts). A regeneração do catálogo não produziu diferenças.
