# DataGrid • lotes 149 a 158

## 149 e 150 • Auditoria e decisão de arquitetura

Comparação das revisões locais Omni f927e3a e Radzen b400e7bd4. Linhas de referência antes das alterações. A comparação é de código e contratos, sem medição de desempenho do Radzen.

| Área | Radzen.Blazor | Omni.Blazor | Decisão |
|---|---|---|---|
| Filtros | RadzenDataGridColumn.razor.cs:747 e 1514, LogicalFilterOperator e SecondFilterOperator | OmniDataGrid.Filters.cs:13, AdvancedFilter combinado com colunas. OmniTreeGrid.Analysis.cs:42, SetFilterGroups | Compartilhar operadores e precisão. Preservar as expressões aninhadas de OmniDataFilter e o modelo de grupos da árvore. |
| Consultas | RadzenDataGrid.razor.cs:2710, LoadData.InvokeAsync | OmniDataGrid.razor.cs:282 e OmniDataGrid.Export.cs:129 montavam o estado separadamente. OmniTreeGrid.Remote.cs usa ParentKey. | Centralizar a captura para tela e exportação. Manter janelas planas e pedidos de irmãos distintos. |
| Grupos | RadzenDataGrid.razor.cs:4185, SaveSettings | OmniDataGrid.Groups.cs:15, ReadServerGroups. Um pai sem TotalCount e sem Items era exibido com zero mesmo com filhos. | Validar contagens por nível e isolar agregados devolvidos pelo provedor. |
| Apresentação | RadzenDataGrid.razor.cs:1744 e 4185, AllowColumnPicking e SaveSettings | OmniDataGrid.Layout.cs:84, painel de configuração. OmniDataGrid.Views.cs:107, edição de metadados. OmniTreeGrid.Views.cs mantém apresentações sem dados de consulta. | Reutilizar medição e validação de nomes. Respeitar os formatos de armazenamento existentes. |
| Edição | RadzenDataGrid.razor.cs:3531, 3559 e 3633, EditRows, UpdateRow e CancelEditRows | OmniDataGrid.Editing.cs:315, CommitBatchAsync usa coordenadas de células. OmniTreeGrid.Transactions.cs trabalha com cópias de linhas. | Compartilhar a semântica dos resultados e preservar a unidade de edição de cada grade. |

## 151 a 153 • Filtros, consulta e totais

- O conjunto padrão de operadores numéricos e de data das grades inclui Between e NotBetween. Uma configuração explícita de operadores continua tendo precedência. Os filtros de calendário comparam datas sem a hora. O avaliador avançado compara decimais e inteiros de 64 bits sem passar por double quando os dois operandos são representáveis como decimal. A regressão inclui centavos acima de 2⁵³ e limites inclusivos.
- `CaptureQuery(skip, top)` reúne busca normalizada, ordenação, filtros, níveis de grupo e consulta avançada. Tela, exportação, seleção de todos os resultados e facetas partem dessa captura. Use top zero para operações sem página. Caminhos expandidos são específicos da consulta de tela. O provedor deve aplicar filtros e ordenação antes de paginar e validar campos e permissões.
- A grade copia os dicionários de agregados na conclusão da carga para que uma reutilização pelo provedor não altere uma resposta publicada. Os valores devem ser imutáveis. Quando o pai omite TotalCount, a soma dos filhos recebidos estabelece o mínimo conhecido. Um total explícito menor que esse mínimo é inválido. Para subtotais completos, envie as contagens e agregações de toda a consulta.

## 154 e 155 • Colunas e visualizações

`FitColumnAsync` mede o texto da janela renderizada pelo mesmo módulo que atende o TreeGrid e respeita os limites da coluna. `ResetColumnWidthAsync` restaura a largura original, inclusive em rem ou porcentagem. Os métodos recebem índice visível. O menu de coluna oferece as duas opções quando o redimensionamento está habilitado.

`CopyPersonalViewAsync(id, name)` cria um identificador novo a partir do layout salvo. A cópia começa sem favorito, índice de página, busca ou filtros. Use includeCriteria somente para copiar também os critérios persistidos. A gravação usa o contrato de persistência pessoal preexistente. A operação de salvar uma visualização pessoal no DataGrid continua incluindo os critérios atuais. O TreeGrid mantém sua política própria de nunca persistir valores de filtros.

## 156 e 157 • Transações e validação

Habilite AllowCellRange e AllowBatchEditing e forneça ValidatePaste. `CommitProvider` é opcional e recebe a precedência apenas no lote. Fora dele, CellsPasted mantém a gravação imediata. As coordenadas são da página atual, iniciadas em zero. Resolva as chaves de negócio a partir de cada Item e autorize as alterações no servidor.

1. BatchVersionSelector captura o token imutável na primeira alteração da linha. Revalide o token dentro da transação e use OperationId para deduplicação. Não altere os itens originais antes do sucesso integral.
2. Committed confirma todo o lote. Rejected aceita mensagens por linha ou célula. Unavailable permite repetir apenas quando há certeza de que nada foi escrito.
3. Em Conflict, devolva um GridBatchIssue por célula divergente com ServerText e Revision. Informe todas as divergências da linha com a mesma revisão. ResolveCellConflict mantém o texto local ou adota o texto do servidor, conserva as demais células e encerra o histórico da revisão anterior. O próximo envio executa a validação novamente.
4. Unknown ou exceção no envio bloqueia novas gravações. Consulte o servidor por UnconfirmedOperation e chame ReconcileBatch com o resultado confirmado. A proteção compartilhada com o TreeGrid vive na instância. O consumidor é responsável por manter a conciliação após fechar a página.
5. Um erro de linha é associado à primeira célula alterada na linha. O resumo mostra a contagem e até cinco atalhos. NavigateToErrorAsync seleciona e revela a coordenada, inclusive fora da janela horizontal. A grade mantém o contrato de descartar o rascunho da página ao trocar o conjunto de linhas ou a ordem das colunas.

Os exemplos em /showcase/datagrid usam dados controlados. A aplicação de estoque exercita o novo provedor em memória. A simulação de respostas incertas e concorrência usa bUnit. Esta rodada não homologou uma API de produção.

## 158 • Benchmark

O [programa de medição](evidencias/datagrid-158.cs) usa .NET 10, Release e bUnit. Foram comparadas a biblioteca compilada a partir de git archive f927e3a e a versão dos lotes 149–158, alternando as DLLs com o mesmo programa. O build temporário de referência não tinha metadados Git para SourceLink. A grade exibiu 25 linhas, oito colunas e oito somas. O modo local processou 50 mil itens. O provedor simulado declarou um milhão e gerou apenas a página e agregados, sem HTTP ou banco. Cada execução teve dez aquecimentos e 50 chamadas medidas de RefreshAsync. Os tempos usam Stopwatch e os bytes incluem alocações do processo de teste.

| Modo e par | 148 mediana / p95 em ms | 158 mediana / p95 em ms | 148 bytes | 158 bytes |
|---|---:|---:|---:|---:|
| Local 1 | 12,50 / 14,94 | 10,80 / 14,19 | 9925520 | 9925840 |
| Local 2 | 17,22 / 38,74 | 12,41 / 21,30 | 9925520 | 9925840 |
| Local 3 | 11,92 / 15,31 | 13,21 / 37,87 | 9925520 | 9925840 |
| Provedor 1 | 3,48 / 4,42 | 2,03 / 2,47 | 660344 | 661448 |
| Provedor 2 | 0,70 / 1,18 | 2,08 / 3,42 | 661496 | 661448 |
| Provedor 3 | 4,27 / 5,48 | 0,57 / 1,58 | 660344 | 661448 |

Ordem dos pares 148/158, 158/148 e 148/158. Houve testes simultâneos na máquina. Os resultados alternam entre ganho e perda e não sustentam uma conclusão de aceleração. A mediana das alocações cresceu 320 bytes no cenário local e 1.104 bytes no provedor. A agregação local de 50 mil registros continua alocando cerca de 9,9 MB por atualização e merece medição isolada por tipo de coluna.

### Repetições sem os testes de navegador

Medianas em milissegundos por execução, mantendo os mesmos três pares.

| Runtime e modo | Lote 148 | Lote 158 |
|---|---|---|
| Padrão, local | 14,92 / 8,74 / 9,11 | 9,29 / 9,00 / 9,03 |
| Padrão, provedor | 0,37 / 1,60 / 0,73 | 1,75 / 1,57 / 1,74 |
| DOTNET_TieredCompilation=0, local | 11,53 / 9,21 / 9,69 | 11,81 / 10,65 / 9,32 |
| DOTNET_TieredCompilation=0, provedor | 0,72 / 0,52 / 0,53 | 0,99 / 0,70 / 0,52 |

A desativação da compilação em camadas foi restrita aos processos da medição. A dispersão diminuiu no provedor, mas o lote 158 permaneceu mais lento em dois de três pares nos dois ensaios sem navegadores. Investigar o custo de materializar a consulta e copiar agregados antes de ampliar essas operações. A comparação não isola causalidade nem mede latência de rede.

### Verificações

- 3.336 testes de unidade e componentes passaram, incluindo 13 casos adicionais. As regressões cobrem limites numéricos, calendário, consulta exportada, grupos, agregados, apresentação, conflitos, descarte, resposta perdida, envio concorrente e reconciliação.
- Os 27 casos de navegador selecionados passaram nas seis combinações de Server e WebAssembly com Chromium, Firefox e WebKit. As 162 execuções incluem os novos testes de ajuste e restauração de largura e retorno do foco a uma célula inválida fora da janela horizontal.
- Builds Release dos dois hosts e do projeto de navegador sem avisos. Passaram 78 testes Python, verificações de assincronismo, tokens e localização. A formatação dos C# alterados em src e test passou após correções de espaços. O formatador avisou sobre o carregamento da solução.
- O ApiCompat do pacote principal passou contra 0.13.0. O catálogo comparado com f927e3a acrescentou apenas CommitProvider e BatchVersionSelector ao OmniDataGrid. Manifesto e 553 chaves de localização regenerados. Nenhum pacote publicado.
