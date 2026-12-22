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
