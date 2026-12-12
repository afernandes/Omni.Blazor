# 11 · Desempenho e eficiência

**Ensaio de controle de A15** — A expansão e a reconstrução da série histórica abaixo produziram só 10 de 100 e 910 de 1.000 linhas. Não usar essas duas séries como referência de desempenho. Consulte o [controle de cardinalidade](28-plano-lotes-3-a-6.md#a15--ensaio-de-controle-da-cardinalidade).

## Experimento reproduzível

[BenchmarkDotNet](evidencias/benchmark.md), Release, SDK 10.0.405 em Windows. Executar `dotnet run -c Release --no-build --project benchmarks/Omni.Blazor.Benchmarks -- --filter '*DataGridHierarchy*' --job Short --inProcess`. O primeiro ensaio fora do processo atingiu o timeout de build de 120 s sem amostras. A segunda execução mediu oito combinações em processo, com outras atividades na máquina. Interpretar como exploração. A dispersão e os intervalos de erro impedem usar pequenas diferenças como orçamento.

Operação | 100 linhas, média / alocação | 1.000 linhas, média / alocação
---|---:|---:
Lista plana | 7,362 µs / 20,70 KB | 43,562 µs / 176,17 KB
Árvore recolhida | 1,180 µs / 3,24 KB | 4,821 µs / 20,70 KB
Árvore aberta | 1,860 µs / 4,20 KB | 44,144 µs / 132,46 KB
Reconstrução | 2,441 µs / 5,59 KB | 74,645 µs / 190,69 KB

A operação cria o estado da hierarquia e materializa linhas, sem renderizar Razor, navegar, consultar rede ou transferir batches SignalR. A árvore recolhida expõe menos itens. Os cenários hierárquicos reutilizam IDs entre raízes e filhos (A15), portanto validar o tamanho da saída e as chaves antes de interpretar ganho. O caso plano oferece uma referência independente. A alocação cresce com a entrada. Não há demonstração de gargalo de interação ou vazamento.

## Custos web

O [pacote](evidencias/distribuicao.csv) contém CSS de 377.963 bytes, 53.168 em gzip isolado, e 185.438 bytes de JavaScript descomprimido somados. Módulos são lazy. Essa soma não representa download inicial. O relatório de [rotas](evidencias/rotas.csv) registra tamanho do DOM em main, incluindo shell, exemplos e documentação. Comparar contagem de elementos em hosts mínimos antes de atribuir custo a uma grade.

OmniDataGrid.razor 292–299 usa OmniVirtualize com ItemSize, RowHeight e OverscanCount. Para 10 mil e 100 mil registros, comparar provider paginado, coleção local e hierarquia aberta com mesma altura útil. Instrumentar contagem de linhas visíveis, requisições descartadas, duração p50/p95 e alocação por atualização. Medir também coluna com texto longo após mudar densidade. Se o DOM estiver limitado e a CPU crescer, investigar preparação de dados antes de alterar renderização.

## Próxima medição

Separar inicialização fria e quente. Fixar hardware e repetir fora do processo. Capturar GC, alocações e retenção após 100 montagens de mídia e overlay, com e sem reconexão. Em Server comparar 1, 20 e 100 circuitos sintéticos. Em WASM medir entrada e rolagem com CPU limitada. Só introduzir pooling, Span ou cache quando um perfil indicar custo dominante e houver um teste de equivalência e descarte. Evitar reter arrays de dados de usuários entre circuitos.

## Nova medição após A15

A [tabela corrigida](../../benchmarks/README.md#datagrid-hierarchy) registra o trabalho e a alocação por operação. A execução de validação rejeitou a colisão induzida e materializou 10 e 100 linhas recolhidas e 100 e 1.000 linhas expandidas e reconstruídas. O cenário em processo tem três iterações, com dispersão elevada. Por exemplo, a reconstrução de 1.000 linhas levou em média 119,152 µs com desvio padrão de 12,075 µs. Não estabelecer limite de CI de latência a partir dessa amostra. A verificação automatizada de cardinalidade é determinística.
