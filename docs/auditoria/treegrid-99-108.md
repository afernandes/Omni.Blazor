# TreeGrid • lotes 99–108

## 99 • Auditoria dos contratos

- OmniDataGrid.Editing.cs usa índice e identidade da linha em IsEditingRow. BeginEdit e SaveAsync bloqueiam reentrada. Uma expansão pode deslocar o índice de qualquer nó posterior. No TreeGrid a referência de edição é a chave estável de HierarchyState.GetKey.
- OmniDataGridColumn.EditTemplate e RowUpdated fornecem o padrão de composição. O TreeGrid usa o mesmo tipo de template e evento. Uma cópia independente permite cancelar sem reverter mutações no objeto original.
- HierarchyState centraliza os limites, o cache e a expansão. Alterações estruturais pertencem ao consumidor, que conhece autorização, persistência e nós que ainda não foram baixados.
- DataGridStateStorageService já encapsula o armazenamento local. Os exportadores Spreadsheet e Reporting já recebem tabelas tipadas. Reutilizar essas fronteiras evita duplicar JS, serialização de documentos e paginação de PDF.
