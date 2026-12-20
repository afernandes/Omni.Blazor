# Rolagem remota contínua do OmniDataGrid

## Quando usar

Ative `Virtualize` e `RemoteVirtualize` com `DataProvider`, altura delimitada e linhas
planas de altura uniforme. O [exemplo do Showcase](../../src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/DataGridContinuousExample.razor)
mostra seleção e ordenação sobre um milhão de registros. A opção vem desligada.

O provedor deve aplicar pesquisa, filtros e ordenação estável antes de usar
`Skip` e `Top`, devolver o total filtrado em `TotalCount` e respeitar o token
de cancelamento. Use uma chave única como desempate da ordenação. A primeira
busca pede 32 registros. As seguintes usam o tamanho medido da área visível
e a margem de `OverscanCount` em cada lado. Uma resposta incompleta ou com
chaves repetidas exibe uma ação para tentar novamente.

Seleção e edição de linha exigem `KeySelector` estável e não nulo. Ao sair
da janela, a grade conserva o objeto em edição e volta a associá-lo pela chave.
Uma mudança de consulta volta ao início e cancela a edição que ainda não está
sendo salva. Não há persistência automática de rascunhos. Use `RefreshAsync`
para recarregar a posição atual quando os dados do provedor mudarem.

Colunas congeladas e virtualização horizontal podem ser usadas em conjunto.
Agrupamento, hierarquia, detalhes expansíveis e seleção de intervalos são
rejeitados antes da consulta. A navegação com teclado é opcional e requer
chave estável. Consulte o [ensaio de foco e HTTP](grade-http-acessibilidade.md).
As limitações de linhas fixadas do modo virtualizado continuam valendo. O deslocamento comprime os
espaçadores acima de 8 milhões de pixels CSS, preservando a altura das linhas.
A barra de rolagem em conjuntos grandes representa uma posição aproximada.

## Medições

No [ensaio anterior](validacao-janelas-circuitos.md), o modo padrão com
`MaxUnpagedItems=1000` terminava no registro 1.000 de 100.000. Esse limite
continua válido com a opção desligada. Com a nova opção, a última linha
ficou visível tanto com 100.000 quanto com 1.000.000 de registros.

O teste `GridRowsChanged_SmallSteps_BoundsRequestsAndPrefetch` avança a
primeira linha de 100 até 120, com dez linhas visíveis. A contagem exclui
a carga inicial e inclui registros repetidos em janelas sobrepostas.

| Margem por lado | Chamadas | Registros solicitados |
| --- | ---: | ---: |
| 0 | 21 | 210 |
| 4 | 5 | 90 |

A grade reutiliza uma única janela e a solicitação em curso quando ela
cobre a área visível. Fora dela, invalida a solicitação anterior antes de
cancelá-la. Não há cache de páginas antigas nem busca especulativa paralela.
A medição conta chamadas e registros, sem estimar tempo de rede ou memória.

## Reprodução

Execute `dotnet test test/Omni.Blazor.Tests -c Release --filter FullyQualifiedName~GridContinuousWindowTests`.
O fluxo `managed-load.yml` compila os hosts com `OmniManagedLoad=true` e executa
`continuous.py` contra cada host local. Os dados sintéticos são recriados
por chamada com atrasos de 25, 120 e 300 ms. O ensaio não usa banco externo.

Em Release local, Chromium, Firefox e WebKit passaram nos dois volumes em
Blazor Server e WebAssembly. Nos 12 cenários havia 14 linhas de dados
montadas no meio da grade. O roteiro verifica o índice ARIA da última linha,
a seleção e a edição após sair e voltar, o cancelamento da edição, a última
coluna e a visibilidade da coluna congelada. Medir apenas a linha em edição
havia deixado o último registro montado fora da área visível. A mediana de
até cinco linhas e o reposicionamento no fim após redimensionar a tabela
corrigiram esse caso.
