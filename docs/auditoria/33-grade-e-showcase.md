# 33 · DataGrid, desempenho e exemplos interativos

## Grade de planejamento

Em `/showcase/datagrid`, a seção Planejamento de estoque apresenta 120 produtos em 98 lojas. Produto e Total permanecem nas extremidades durante a rolagem. As opções de virtualização horizontal e vertical são independentes.

- `VirtualizeColumns` monta as colunas congeladas e as que intersectam a janela mais `ColumnOverscan` pixels de cada lado (240 por padrão). As lacunas conservam a largura da tabela e os índices de redimensionamento e de acessibilidade continuam lógicos. Larguras relativas, ausentes e editores de linha ativos acionam o layout completo.
- `AllowCellRange` permite selecionar por clique, arraste, Shift e setas. Escape limpa a seleção. As coordenadas são baseadas em zero e se referem exclusivamente à página plana atual, na ordem de exibição. A troca da página ou das colunas invalida a seleção. Grupos, árvores e edição ativa ficam fora desse modo.
- `SelectRangeAsync`, `CopyRange` e `PasteRangeAsync` oferecem acesso por código. O TSV é texto simples. Cópia substitui tabulações e quebras dentro das células por espaços. O aplicativo deve tratar valores não confiáveis antes de enviá-los a planilhas externas.
- A colagem começa no canto superior esquerdo, aceita até 10.000 células e 1.048.576 unidades UTF-16. O transporte do Blazor Server pode impor um limite menor. O componente exige `ValidatePaste` e `CellsPasted`. O primeiro valida o retângulo inteiro sem escrever. O segundo recebe o lote uma vez e é responsável por aplicá-lo atomicamente. `PasteRejected` recebe o motivo de validação ou os códigos `shape`, `bounds`, `size` e `busy`.

O exemplo aceita inteiros de 0 a 999999, guarda dez edições para desfazer e refazer e recalcula os totais. As fórmulas SUM, AVERAGE, MIN e MAX usam as lojas da seleção. L e C identificam a linha e a loja a partir de 1. O painel permite exibir o total global e os pares de produto e loja com quantidade zero. A configuração é mantida durante a sessão da página. Não há execução de código ou avaliação de expressões livres.

## Relatório de estoque

O botão **Exportar para OmniReport** baixa o arquivo `omni-estoque.tsv`. A [amostra independente](../../samples/StockReport/Program.cs) valida os 120 registros e gera um novo PDF com o total consolidado. A amostra fica fora da solução e requer o código do OmniReport ao lado deste repositório. A revisão usada foi `0c744b3`. Para outra localização, defina a variável de ambiente `OmniReportRoot`. A biblioteca e o showcase continuam sem dependências do gerador de relatórios.

```powershell
dotnet run --project samples/StockReport -- omni-estoque.tsv estoque.pdf
python -m pip install pymupdf
python samples/StockReport/regression.py
```

A regressão usa dados determinísticos, verifica a presença de cada produto uma única vez, a paginação, a soma de 7.260 unidades e as recusas de quantidade negativa e destino existente. O teste de navegador valida separadamente o TSV baixado após editar o estoque.

## Outras páginas

- Em `/showcase/theme-picker`, o estúdio salva um tema no armazenamento local da origem. A importação aceita o JSON anterior de seis campos e o atual de nove campos. A tipografia usa três opções predefinidas, sombra de 0 a 32 px e transição de 0 a 600 ms em passos de 25 ms. A prévia respeita a preferência por movimento reduzido.
- Em `/showcase/alert`, `/showcase/card` e `/showcase/progress`, os controles atualizam o exemplo Razor e a prévia.
- Em `/showcase/workflow-designer`, o botão de download serializa o estado atual do editor usando o mesmo contrato versionado dos snapshots.

## Medição e regressão

```powershell
dotnet test test/Omni.Blazor.Tests --filter FullyQualifiedName~GridColumnWindowTests
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~GridWindowBrowserTests|FullyQualifiedName~ThemeStudioBrowserTests|FullyQualifiedName~ShowcaseEvolutionBrowserTests"
python -m unittest discover -s scripts -p test_showcase_budgets.py
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario navigation --cycles 15 --budgets scripts/navigation-budgets.json
```

Prepare o site como no [roteiro de evolução](31-evolucao.md). O fluxo Visual regression executa os testes dos limites em PRs e o perfil em execução manual. O relatório `artifacts/showcase-navigation.json` registra o aquecimento separadamente. As variações de memória, nós e listeners comparam as medianas das primeiras e últimas cinco amostras. Os tempos usam o percentil 95. As alocações por ciclo usam a diferença do contador acumulado dividida pelos intervalos medidos. O heap gerenciado inclui objetos ainda não coletados. A medição local serve para detectar regressões e requer calibração em um executor dedicado antes de ser usada como garantia de desempenho.

## Evidências locais de 12/12/2026

A compilação Release em cópia isolada terminou sem erros ou avisos. A execução da solução, excluindo `PublishedRouteSweepBrowserTests`, passou em 2.890 testes. O teste de catálogo ignorado no servidor passou entre os dez testes do WebAssembly publicado. O site foi preparado com a base `/Omni.Blazor/` e os três arquivos de catálogo na raiz, como no fluxo Pages.

As doze imagens de referência existentes permaneceram iguais. O axe 4.10.3 não registrou violações nas sete rotas alteradas em desktop e celular. As regras marcadas para revisão humana coincidiram com as do [levantamento anterior](32-acessibilidade.md). A correção de `OmniDataGridForm` associa o estado expandido do menu à chave da linha acionada. O teste de navegador confere que somente essa linha fica expandida, a posição do menu e a restauração de foco ao fechá-lo.

Nos [15 ciclos de navegação](evidencias/evolucao/grade-wasm.json), o percentil 95 foi de 378,81 ms para a grade e 114,02 ms para as abas. A variação mediana do heap gerenciado foi de 1.901.872 bytes. As contagens de nós e listeners permaneceram estáveis. Todos os limites configurados foram atendidos nessa execução.
