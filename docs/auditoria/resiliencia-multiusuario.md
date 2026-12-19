# Reinicialização, concorrência e ciclo de vida

## Como reproduzir

Na raiz, com o .NET 10 e os navegadores do Playwright instalados, execute em PowerShell.

```powershell
$projeto = 'benchmarks/Omni.Blazor.Interactions'
dotnet run --project $projeto -c Release --no-launch-profile -- --durability
dotnet test test/Omni.Blazor.Tests -c Release --filter 'FullyQualifiedName~OmniSchedulerTests|FullyQualifiedName~OmniTreeGridTests|FullyQualifiedName~OmniGanttTests'
```

O modo de durabilidade usa registros sintéticos, processos Kestrel filhos em loopback e arquivos temporários SQLite. A biblioteca distribuída não depende do SQLite.

1. O primeiro processo grava a versão 2 e interrompe a resposta. O teste aguarda a saída do processo antes de iniciar o segundo com o mesmo arquivo. Consulta o recibo, repete o POST com o identificador original e relê a linha. Os três resultados devem apontar para o mesmo nome e versão. É uma reinicialização normal depois da perda da resposta. Queda de energia e interrupção no meio de uma transação permanecem fora do ensaio.
2. Dez pares de pedidos idênticos e dez pares de alterações diferentes partem de uma barreira comum, com duas conexões físicas abertas por rodada. Cada par produz uma única alteração. O perdedor recebe o recibo já gravado ou encontra uma versão obsoleta, sem criar recibo próprio. O SQLite serializa escritores dentro da transação.
3. Em um cenário com dois usuários e duas empresas, cada empresa recebe um arquivo e cada usuário uma chave de proprietário. O ensaio usa uma única origem e tela. Verifica ausência de leitura cruzada, reutilização do identificador em outra empresa, importação autorizada e limpeza do rascunho sem apagar o do colega. Sem slot, não há retomada. O host fornece os identificadores sintéticos. Em uma aplicação real, é preciso obter a identidade da sessão autenticada, revalidar permissão sobre o registro e isolar também tela e origem antes de importar.

## Componentes avançados

- **Scheduler** — uma chamada tardia a SelectViewAsync reativava uma visualização removida e produzia uma segunda carga após descarte. O componente ignora chamadas de visualizações desligadas. O provedor pode propagar `args.CancellationToken` de LoadData para o acesso a dados. A próxima carga, a remoção da visualização ativa e o descarte cancelam a operação. A aplicação continua responsável por não publicar resultados de um provedor que ignore o cancelamento.
- **Gantt** — uma chamada tardia de redimensionamento ainda atingia o consumidor. No navegador, após perda de foco e remoção do painel, os dois arrastes cancelados continuavam ativos e a liberação do botão disparava duas chamadas obsoletas. O módulo agora encerra os ouvintes, o observador e o cursor. A regressão exige zero chamadas obsoletas e uma para o arraste normal. O componente também ignora o retorno tardio após Dispose.
- **TreeGrid** — o cancelamento cooperativo já tinha cobertura. Um teste adicional libera os filhos depois do descarte, mesmo com o provedor ignorando o token. O componente não publica os filhos, não renderiza nem inicia outra carga. Não foi necessária alteração no componente.

## Sessão contínua de duas horas

O host de referência foi compilado em Release após a implementação dos ensaios de isolamento. Uma cópia isolada executou em Chromium com três circuitos simultâneos. Cada circuito abriu uma conexão, reconectou uma vez e montou e desmontou 7.200 vezes o Workload com 100 mil registros e 64 campos. A pausa foi de um segundo por ciclo. O ensaio se refere à carga da grade e dos campos. As regressões de Scheduler, Gantt e TreeGrid foram executadas separadamente.

```powershell
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- 7200 1000 3 true 0
```

| Circuito | Tempo do laço | Inicial em bytes | Metade em bytes | Final em bytes |
| --- | ---: | ---: | ---: | ---: |
| 1 | 7.327,1 s | 18.538.344 | 9.182.728 | 8.614.096 |
| 2 | 7.327,3 s | 14.629.352 | 9.183.344 | 8.410.752 |
| 3 | 7.327,2 s | 14.673.256 | 9.182.032 | 8.186.656 |

As [amostras de memória](memoria-2h.csv) indicam o heap gerenciado compartilhado em instantes diferentes. Os valores das colunas não devem ser somados. O índice exclui duas montagens de preparação. Em 21.600 ciclos, as 867 amostras após coleta forçada registraram zero referências vivas a Workload, OmniDataGrid e OmniTextBox. Os três circuitos fecharam com descarte registrado. Essa medição não cobre memória nativa nem o heap JavaScript.

## Acessibilidade

A regressão DataForm_ExportedThemeAndInvalidSubmission_KeepsContrastAndKeyboardFocus importa configurações clara e escura no Theme Studio, aplica a regra CSS exportada ao formulário e verifica a superfície calculada. Envia por Enter, exige o estado inválido, ativa o link do resumo pelo teclado e verifica foco e regras do axe. A avaliação humana com leitor de tela continua separada.

## Validação local

Passaram os 3.050 testes da biblioteca e os 66 do manifesto. As classes DataFormBrowserTests, AdvancedControlAccessibilityBrowserTests, ThemeMatrixBrowserTests e NavigationFocusBrowserTests passaram em 37 testes por motor no Blazor Server, totalizando 111 execuções. A regressão JavaScript de arraste foi executada separadamente em Chromium. Os ensaios de HTTP passaram nos três motores e o de recuperação em Chromium com o recurso ligado e desligado. A verificação de formatação passou com aviso ao carregar o workspace.
