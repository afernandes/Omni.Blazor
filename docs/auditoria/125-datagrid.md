# 125 · Carregamento remoto do DataGrid

O lote corrige a coordenação das consultas no [OmniDataGrid](../../src/Omni.Blazor/Components/Data/OmniDataGrid.razor.cs). Mantém os contratos de `DataProvider`, `DataLoadFailed` e `RefreshAsync`. A reprodução usa tarefas controladas nos [testes de janela remota](../../test/Omni.Blazor.Tests/Components/Data/GridRemoteWindowTests.cs).

## Falhas reproduzidas

| Cenário | Comportamento anterior | Resultado esperado e verificado |
| --- | --- | --- |
| Troca para dados locais durante uma atualização | Uma resposta remota tardia substituía 42 por 99. Se falhasse, a atualização propagava a falha antiga. | A troca cancela a consulta imediatamente. O valor local permanece, sem alerta nem chamada de erro para a consulta antiga. |
| Dados locais após erro remoto | A grade mantinha o alerta e o botão de nova tentativa. | A grade remove a mensagem e mostra os dados locais. |
| Busca geral ou filtro de coluna durante a carga da segunda página | A requisição continuava válida até o fim do intervalo de espera. | A edição invalida a página pendente imediatamente. A atualização usa o filtro atual e volta à primeira página. |
| Atualização depois de descartar a grade | O provedor ainda era chamado. | A atualização termina sem iniciar uma consulta. |
| Falha da consulta atual em `RefreshAsync` | A exceção chegava ao chamador, mas a interface permanecia ocupada. | A grade exibe a nova tentativa, sinaliza o erro uma vez e preserva a exceção original. O botão recupera os dados. |

## Concorrência e limites

A grade invalida a consulta antes de notificar o cancelamento. Assim uma nova atualização iniciada pelo próprio callback de cancelamento tem prioridade. Uma atualização explícita também consome a espera pendente do filtro. O provedor pode ignorar o token. Nesse caso, a grade descarta o resultado ou a falha quando a tarefa termina.

A suíte acrescenta dez casos. Sete falharam antes das respectivas correções. Os demais cobrem reentrada no cancelamento, falha após descarte e conclusão normal da busca com espera. Os testes de navegador cobrem as telas de grade. Os testes bUnit controlam a ordem das respostas, sem depender de latência de rede.

## Validação local

- `dotnet test test/Omni.Blazor.Tests -c Release --no-restore --filter "FullyQualifiedName~Grid"` passou em 210 testes.
- `dotnet test test/Omni.Blazor.Tests -c Release --no-build` passou em 2.719 testes, incluindo os 210 acima.
- `dotnet build src/Forneria.Demo/Forneria.Demo -c Release --no-restore` terminou sem erros nem avisos.
- `dotnet format` aprovou os arquivos C# alterados com aviso de carregamento do workspace.
- `dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~Grid"` passou em 19 cenários no Server com Chromium e em 19 no WebAssembly com Chromium. A publicação local usou o caminho `/Omni.Blazor/` e não incluiu as otimizações opcionais de `wasm-tools`.

## Menu de ações e testes entre navegadores

O WebKit mantinha o foco fora do botão “Mais ações” depois de Escape. Mesmo aguardando o foco por cinco segundos, o teste falhou. O módulo de sobreposição agora identifica o botão associado ao menu por `aria-controls` antes que a renderização remova o vínculo. O teste verifica o foco e o estado expandido. Os 19 cenários em WebAssembly passaram no WebKit após a correção.

No Firefox 159, o evento sintético de cópia usa um objeto de transferência diferente daquele entregue ao construtor. O teste agora escreve e lê o objeto do próprio evento. Essa verificação cobre a integração da grade com os eventos de cópia e colagem, sem acessar a área de transferência do sistema.

O Firefox 159 com o driver padrão do Playwright 1.65.2 no Windows passou em 18 dos 19 cenários. A página encerrou durante a execução do axe no editor “Novo cliente” do DataGridForm. O encerramento também ocorreu no Server e em uma publicação local anterior ao lote. A causa não foi determinada. Nenhuma regra de acessibilidade foi desativada.

Na comparação com o Firefox 153 e o driver Playwright 1.62.0, os 19 cenários passaram no mesmo WebAssembly, inclusive a análise do editor. Essa comparação foi local e manteve as versões do projeto intactas.
