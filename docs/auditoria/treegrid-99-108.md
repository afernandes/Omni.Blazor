# TreeGrid • lotes 99–108

## 99 • Auditoria dos contratos

- OmniDataGrid.Editing.cs usa índice e identidade da linha em IsEditingRow. BeginEdit e SaveAsync bloqueiam reentrada. Uma expansão pode deslocar o índice de qualquer nó posterior. No TreeGrid a referência de edição é a chave estável de HierarchyState.GetKey.
- OmniDataGridColumn.EditTemplate e RowUpdated fornecem o padrão de composição. O TreeGrid usa o mesmo tipo de template e evento. Uma cópia independente permite cancelar sem reverter mutações no objeto original.
- HierarchyState centraliza os limites, o cache e a expansão. Alterações estruturais pertencem ao consumidor, que conhece autorização, persistência e nós que ainda não foram baixados.
- DataGridStateStorageService já encapsula o armazenamento local. Os exportadores Spreadsheet e Reporting já recebem tabelas tipadas. Reutilizar essas fronteiras evita duplicar JS, serialização de documentos e paginação de PDF.

## 100–102 • Edição e estrutura

- **100.** `EditCopy` deve copiar também os objetos mutáveis que o editor altera. `EditTemplate` recebe essa cópia. `RowUpdated` recebe uma segunda cópia validada para persistência. A chave permanece estável. Cancelar descarta o editor.
- **101.** `RequestChangeAsync` entrega inclusão, remoção ou mudança de pai a `ChangeRequested`. O componente recusa duplicatas e ciclos visíveis. O servidor precisa validar permissão, unicidade e ancestralidade na árvore completa. Atualize as raízes ou recarregue os ramos afetados após persistir.
- **102.** `ValidateEditAsync` recebe um token de cancelamento. Uma mensagem mantém o editor aberto. Durante a validação, os campos ficam inativos e Cancelar continua disponível. O componente ignora resultados tardios e bloqueia salvamentos simultâneos.

## 103–105 • Seleção, busca e exportação

- **103.** `Multiple` usa `SelectedKeys` e `SelectedKeysChanged`. A propagação opcional em `CascadeSelection` alcança descendentes disponíveis mesmo em ramos recolhidos. Recalcula os ancestrais sem baixar páginas adicionais. Na projeção da busca remota, a seleção é individual.
- **104.** `SearchProvider` devolve caminhos completos, da raiz até cada ocorrência. A busca reúne prefixos compartilhados e recusa caminhos cíclicos ou com pais ambíguos. Limpar a consulta recupera a expansão e os erros da árvore original. O teste cobre respostas fora de ordem.
- **105.** `GetRemoteExportTableAsync` pede páginas em pré-ordem ao provedor com a consulta atual. O nível da raiz é zero na entrada e um no arquivo. O provedor deve manter a ordenação e o total estáveis durante toda a leitura. A tabela é materializada em memória com limite padrão de 100 mil células, incluindo cabeçalho e nível. Os testes conferem o conteúdo do XLSX e do PDF e a rejeição de chaves repetidas antes de escrever o XLSX.

## 106–107 • Colunas

- **106.** `AllowColumnSettings` habilita controles por teclado para mover colunas, ajustar larguras em passos de 24 px entre 96 e 1.200 px e fixar até a coluna escolhida. A geometria fixa usa 200 px como referência quando a largura declarada não é em pixels. São necessários títulos únicos e estáveis.
- **107.** `PreferenceKey` ativa a restauração e gravação de ordem, larguras e fixação em armazenamento local. Use uma chave distinta por usuário, tela e versão do conjunto de colunas. Os dados, as chaves selecionadas e os rascunhos ficam fora dessa gravação automática. Sem chave o grid não acessa o armazenamento.

## 108 • Validação integrada

### Renderização

Mesmo [programa do lote 89](evidencias/treegrid-89.cs) em Release com uma coluna, 500 raízes e nove filhos por raiz. Cada execução aquece três vezes, troca a coleção de raízes 15 vezes e exige 5.000 registros lógicos. A opção `--virtual` limita a janela a 16 linhas. A referência histórica está no [lote 98](treegrid-89-98.md).

| Execução | Mediana sem janela | Máximo sem janela | Mediana virtual | Máximo virtual |
| --- | ---: | ---: | ---: | ---: |
| 98 | 111,04 ms | 135,56 ms | 1,58 ms | 7,87 ms |
| 108 inicial | 103,85 ms | 180,52 ms | 3,45 ms | 18,70 ms |
| 108 repetição 1 | 73,15 ms | 127,74 ms | 1,90 ms | 11,14 ms |
| 108 repetição 2 | 79,51 ms | 159,71 ms | 1,97 ms | 10,25 ms |
| 108 repetição 3 | 117,52 ms | 196,08 ms | 2,04 ms | 12,20 ms |

A janela manteve 16 linhas no DOM do bUnit em todas as execuções. As medianas virtuais ficaram acima da referência histórica. A comparação alternada abaixo verifica a influência da variação local. A medição não inclui pintura pelo navegador, latência do provedor ou edição ativa.

### Comparação alternada da janela virtual

Recompilação de `a468b2a` em pasta temporária com `git archive` e build Release. O mesmo programa de medição foi executado com as DLLs de cada versão, alternando qual versão iniciava cada par. Cada célula mostra a mediana em ms de uma execução.

| Lote | Par 1 | Par 2 | Par 3 | Par 4 | Par 5 | Par 6 | Mediana das medianas |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 98 | 21,12 | 7,06 | 4,94 | 4,60 | 6,66 | 2,89 | 5,80 |
| 108 | 7,54 | 9,43 | 5,44 | 11,22 | 6,35 | 4,45 | 6,945 |

O lote 108 demorou mais em quatro dos seis pares. Houve grande dispersão nos dois binários, inclusive em relação às primeiras medições do lote 108. Há sinal de possível regressão. Para quantificar o impacto, repetir em máquina com carga controlada e medir também o tempo de quadro no navegador.

### Evidências

- 3.280 testes em Omni.Blazor.Tests em Release, zero falhas e zero ignorados.
- Builds Release de Server e WebAssembly sem erros ou avisos. APICompat para Omni.Blazor, Reporting e Spreadsheet sem quebra detectada nas referências locais.
- Em cada host, sete cenários do TreeGrid em Chromium, Firefox e WebKit. As execuções finais somam 42 aprovações. Cobrem teclado, expansão, janela virtual, seleção, edição, cancelamento, validação, mudanças de equipe, preferências após recarga, axe e toque simulado.
- Na primeira execução WebKit com WebAssembly houve quatro timeouts de navegação antes de aparecer o título da página. Na repetição isolada os sete passaram sem alterar os limites. A causa da intermitência continua sem confirmação.
- Verificação de formatação dos arquivos C# alterados com saída 0 e aviso ao carregar o workspace.
- Manifesto e recursos regenerados. Passaram as verificações de tokens, localização, segurança assíncrona e as duas suítes Python (49 e 29 casos).
- O Showcase usa dados locais em memória. Os testes remotos usam provedores controlados. Ficam fora desta validação um serviço externo real, leitores de tela, toque em dispositivo físico e a abertura dos documentos em aplicativos de escritório.
