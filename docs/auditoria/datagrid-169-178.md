# DataGrid — lotes 169 a 178

Base dos lotes 159–168, .NET 10.0.405, Windows, Release. O Playground permaneceu pausado. Nenhum parâmetro público novo.

## 169 e 170 — ciclo de vida

[Coletas de memória](evidencias/datagrid-169.json). O ensaio anterior media durante a primeira renderização após a desmontagem. A nova sonda registra também uma segunda coleta, depois que o navegador recebeu a primeira atualização do contador. Em dez amostras, com e sem janela horizontal, havia uma instância viva imediatamente e zero na segunda medição. Um dump da primeira etapa mostrou um objeto da grade sem raiz forte identificada por gcroot. Na etapa posterior já não havia instância. O resultado é compatível com retenção transitória. Não foi necessário forçar coletas na biblioteca.

Em 105 desmontagens por modo, as dez amostras após coleta tiveram zero elementos de rolagem anteriores vivos, 49 listeners JS no documento e zero sinais de eventos ativos entre os instrumentados. A observação cobre o AbortSignal do evento paste, compartilhado pelos eventos da janela, e referências fracas aos elementos. A revisão de OmniDataGrid.Columns.cs e omni-data.js conferiu DisposeAsync, cancelamento, liberação da referência .NET, desconexão de observadores e cancelamento de quadros. Os testes de entrega de viewport também passaram. A sonda não enumera todos os observadores do navegador.

Entre os ciclos 5 e 105 o aumento de tamanho próprio no snapshot concentrou-se em native e code. Sem janela, +238.398 e +159.648 bytes. Com janela, +389.938 e +221.360 bytes. As categorias não identificam o proprietário nem equivalem à memória retida exclusivamente pelo componente. Não houve acúmulo demonstrado de instâncias da grade. Ainda falta atribuir o crescimento nativo.

## 171 e 172 — agregação

DataGridColumnBuilder.Aggregate reaproveita o seletor decimal ou cria uma conversão exata para inteiros uma vez na configuração. O seletor explícito tem precedência. Count, tipos anuláveis e ponto flutuante mantêm o caminho anterior quando não há seletor específico. No Razor, informe AggregateProperty para evitar encaixotamento, como na página de agrupamento por data. Uma função que já devolve object pode ter alocado antes da chamada da grade.

Em bUnit, 50 mil itens e oito somas, a mediana por atualização local foi 9.925.904 bytes via Property e 325.688 bytes usando o seletor produzido pelo esquema. O ensaio adapta o seletor a cada coluna e verifica os oito totais. É uma comparação de caminhos de acesso, não uma redução automática para toda aplicação. O cenário remoto passou nos dois limites de alocação.

## 173 e 174 — PostgreSQL

Cinco testes aprovados sem skips com PostgreSQL 18 isolado em loopback, EF Core e Npgsql. Cobertura de 50 mil itens com filtros, chaves de desempate, grupos e totais, consulta pré-cancelada, reutilização da conexão e página parcial. Duas conexões gravaram enquanto a primeira transação permanecia aberta. A revisão obsoleta rejeitou a segunda linha, o rollback preservou a gravação concorrente, e a nova tentativa foi conferida pela outra conexão. A repetição com versão antiga afetou zero linhas.

O teste cria e remove uma tabela com nome aleatório em banco de testes. Exercita o protocolo de persistência no banco. Não simula queda da rede nem dois navegadores conectados. A reconciliação da interface continua coberta pelos testes bUnit com SQLite.

## 175 e 176 — comparação com Radzen.Blazor 13.8.1

[Medianas em milissegundos](evidencias/datagrid-176.json). Cada par apresenta Omni / Radzen. Cem linhas em ordem decrescente, duas colunas de dados, uma execução de aquecimento e sete medidas por operação após reinicialização da grade. O cronômetro começa ao acionar o comando e termina dois quadros após observar o resultado esperado. O filtro mantém os 50 números maiores que 50. O agrupamento gera duas categorias. A edição mede abrir o editor da primeira linha. Os comandos usam as APIs de cada biblioteca, incluindo restauração de estado no Omni. As medições incluem renderização e comunicação do host. Compilações e testes concorrentes podem afetar os tempos.

| Host e motor | Ordenar | Filtrar | Agrupar | Abrir edição |
|---|---:|---:|---:|---:|
| Server Chromium | 42,9 / 48,8 | 39,3 / 46,6 | 57,3 / 60,3 | 40,3 / 44,6 |
| Server Firefox | 51 / 40 | 40 / 42 | 79 / 71 | 39 / 42 |
| Server WebKit | 67 / 146 | 66 / 107 | 124 / 237 | 83 / 82 |
| WASM Chromium | 112 / 120,3 | 70,1 / 84,4 | 153,2 / 133,8 | 69,3 / 113,6 |
| WASM Firefox | 323 / 207 | 191 / 127 | 415 / 224 | 191 / 207 |
| WASM WebKit | 100 / 102 | 51 / 76 | 112 / 134 | 73 / 79 |

As 24 comparações tiveram resultados funcionais esperados em ambas as grades. Omni teve mediana menor em 17. A principal diferença desfavorável ocorreu no Firefox com WASM. Uma segunda rodada curta repetiu a direção nas três operações de consulta. Antes de otimizar, repetir com ordem alternada e perfilar restauração do estado, processamento da consulta e atualização do DOM separadamente.

## 177 — experiência de uso

No Chrome com largura de 390 px, Tab levava o foco ao botão Salvar com a borda direita em 402,09 px, além do limite de 389 px da área de rolagem. A célula de ações agora fica fixa na extremidade lógica enquanto um botão apresenta foco visível. A regressão exige que Salvar e Cancelar fiquem inteiramente visíveis ao navegar com Tab e que Enter em Cancelar feche o editor. A rodada após a correção passou nas seis combinações. A inspeção incluiu capturas de 390 e 1.280 px. A coluna ainda pode exigir rolagem horizontal antes do foco. O cenário usa controles de medição, sem persistência do editor.

No showcase Server, 16 testes de GridWindowBrowserTests e GridViewportDeliveryTests passaram, incluindo larguras mistas, RTL, navegação, agrupamento e virtualização. A prova específica da correção posterior usa o host comparativo.

## 178 — matriz de cobertura e lacunas

| Capacidade | Evidência | Próxima verificação |
|---|---|---|
| Ordenação, filtros, agrupamento e abertura de edição | Comparação em seis ambientes | Firefox WASM, múltiplos critérios e custo do estado |
| Virtualização horizontal | Comparativo 160 e desmontagem 169 | Janela equivalente e rolagem contínua |
| Virtualização vertical combinada | Carga Omni no lote 163 | Carga comparativa nos dois eixos |
| Edição transacional | SQLite, PostgreSQL e bUnit | Duas sessões completas com falha de transporte |
| Colunas e preferências | APIs verificadas por contracts.py | Restaurar configurações entre sessões nas duas bibliotecas |
| Hierarquia, pivô e planilha | Entradas de API verificadas | Fluxos equivalentes com dados empresariais |

A presença de APIs não comprova equivalência funcional. Os resultados de desempenho são locais. Não constituem limites universais de CI.

## Reprodução

Use Python Playwright com seus motores instalados. GRID_BROWSER_CHANNEL permite Chrome local e GRID_FIREFOX e GRID_WEBKIT aceitam executáveis. O host WASM usa o DevServer do SDK do projeto. Para PostgreSQL, configure OMNI_TEST_POSTGRES apenas para um banco de testes com permissão de criação de tabelas.

~~~powershell
dotnet test test/Omni.Blazor.Tests -c Release
dotnet test test/Omni.Blazor.PostgresTests -c Release
dotnet run -c Release --project benchmarks/GridRefresh -- --check
dotnet run -c Release --no-build --project benchmarks/GridRefresh -- --typed --check
dotnet build benchmarks/GridBrowser -c Release
dotnet build benchmarks/GridWasm -c Release
python benchmarks/GridBrowser/contracts.py
python benchmarks/GridBrowser/operations.py
$env:GRID_HEAP = "1"
$env:GRID_OMNI_ONLY = "1"
python benchmarks/GridBrowser/measure.py
~~~
