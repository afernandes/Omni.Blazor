# PivotGrid e TreeGrid • lotes 79–88

## 79 • Comparação de contratos

Referência reproduzível no XML do pacote Radzen.Blazor 13.8.1 usado pelo benchmark GridBrowser, tipo RadzenPivotDataGrid. A comparação é de API, sem inferir paridade visual ou de velocidade.

| Área | Radzen | Omni antes dos lotes | Decisão |
| --- | --- | --- | --- |
| Campos | AllowFieldsPicking, FieldsPickerHeaderTemplate | AllowConfiguration, rotação e reordenação por botões | Adicionar restauração dos padrões e destinos de arraste |
| Filtros | AllowFiltering, LogicalFilterOperator, FilterCaseSensitivity | Busca textual global | Selecionar membros de cada dimensão |
| Totais | ShowColumnsTotals, ShowRowsTotals | Parâmetros e funções por medida | Permitir ajustes durante a análise |
| Detalhes | Comparação restrita aos contratos acima | DrillThrough local e IDs remotos, seleção de página | Preservar contexto da consulta |
| Saída | Sem inferência sobre adaptadores externos | LayoutKey local, exportadores do DataGrid | Compartilhar layout e projetar a matriz visível |
