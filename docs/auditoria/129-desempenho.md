# 129 · Desempenho de grade, seleção e validação

## Medições locais

Os [testes de trabalho e alocação](../../test/Omni.Blazor.Tests/Performance/ComponentWorkTests.cs) usam componentes reais no bUnit. Execução em Windows, SDK 10.0.405, runtime .NET 10.0.16, Release. A referência inicial é a árvore do lote 128 em `541e049`. Os cenários de cinco agregações e de atualização do seletor foram isolados após a primeira rodada de otimizações, antes de mudar cada um desses caminhos.

| Operação | Antes | Depois | Regressão |
| --- | ---: | ---: | --- |
| DataGrid, página de 10 em 100.000 linhas | 858.082 B | 57.798 B | `RefreshAsync_LargeLocalPage_ConstrainsAllocations`, paginação |
| DataGrid, busca global por uma linha em 100.000 | 9.630.638 B | 29.832 B | Mesmo teste, busca com espaços e diferença de caixa |
| DataGrid, página com soma sobre 100.000 linhas | 4.063.092 B | 59.809 B | Mesmo teste, soma do conjunto completo |
| DataGrid, cinco agregações em fonte de enumeração tardia | 6 leituras | 2 leituras | `RefreshAsync_MultipleAggregates_SharesOnlyCurrentFooterSnapshot` |
| Definição de coluna, dez atualizações da grade | 10 renderizações adicionais | 0 | Contagem da coluna e conferência das linhas visíveis |
| OmniSelect, valor no fim de 100.000 opções | 300.000 avaliações de valor e 3 de texto | 100.000 e 1 | `Render_SelectedValueAtEnd_ResolvesTextOnce` |
| OmniSelect, atualização de 100.000 opções locais | 415.083 B | 15.027 B | `Render_SameSizeLocalOptions_RefreshesSnapshotWithinBudget` |
| OmniValidationMessage, 100 notificações de outro campo | 100 renderizações adicionais | 0 | `NotifyValidationStateChanged_UnrelatedChanges_SkipsUnchangedMessages` |

Os valores em bytes representam a média inteira por atualização, após três aquecimentos e dez repetições com `GC.GetAllocatedBytesForCurrentThread`. Incluem o trabalho do bUnit no caminho síncrono medido. A preparação dos dados e as verificações do DOM ficam fora da medição. O limite de 200.000 B por operação dá margem à variação entre ambientes. Os resultados não medem tempo de resposta, memória retida após coleta ou consumo total de um circuito.

## O que mudou

- A grade recorta a página diretamente de listas indexadas. Fontes com filtro ou ordenação continuam materializadas quando necessário. A busca mantém a comparação ordinal sem distinção de caixa e evita uma função que capturava cada linha. O teste `RefreshAsync_LastPageShrinks_ClampsPageAndPreservesSourceOrder` cobre a redução do número de páginas.
- Após a primeira rodada, a página com soma ainda alocava 3.264.172 B por atualização. O rodapé agora compartilha os dados filtrados entre as colunas durante uma única renderização. A soma, a média e os extremos usam acumuladores decimais. Uma leitura atende à página e outra ao rodapé no teste com cinco funções. A contagem inclui os itens sem valor numérico. Os demais cálculos os ignoram.
- A definição de coluna não produz marcação. Ela continua recebendo parâmetros e avisando a grade de mudanças de visibilidade e fixação. A contagem de renderizações do fragmento da grade no bUnit permaneceu em 20 para dez atualizações. A redução medida ocorreu na definição da coluna. As linhas visíveis continuaram recebendo uma chamada de `RowClass` por atualização.
- O seletor usa o mesmo texto para o conteúdo e o nome acessível, respeitando a precedência dos parâmetros explícitos. A lista interna só reutiliza a capacidade quando o tamanho coincide. Os dados são copiados novamente, inclusive quando o consumidor altera a coleção no lugar.
- A mensagem de validação compara os textos visíveis em ordem antes de solicitar nova renderização. O teste `NotifyValidationStateChanged_OnlyHiddenMessagesChange_SkipsRenderUntilFirstChanges` cobre a exibição somente da primeira mensagem.

## Controles e reprodução

Nas duas medições, a grade local fez zero chamadas JavaScript nas dez atualizações. Em 100 ciclos de criação e descarte de OmniHidden, ocorreram 100 registros e 100 remoções, sem assinaturas pendentes. O teste `DisposeAsync_RepeatedViewportSubscriptions_ReleasesEveryListener` confere também a identidade de cada registro. Esses controles não indicaram necessidade de alterar a interoperabilidade.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~ComponentWorkTests" --logger "console;verbosity=detailed"
```

As linhas `MEASURE` mostram os números locais. Ao repetir os cenários sobre uma versão anterior com os mesmos testes, é esperado que os limites novos falhem.

## Verificação

A primeira execução da suíte falhou em `SearchAsync_RemotePagePending_CannotSelectPreviousRow` no caminho de teclado. As duas variantes passaram em cinco repetições isoladas antes de qualquer ajuste. O [teste do EntityPicker](../../test/Omni.Blazor.Tests/Components/Inputs/OmniEntityPickerTests.cs) agora aguarda o evento de teclado e verifica se o cursor acessível aponta para a nova linha. A causa da falha inicial continua indeterminada. Não houve mudança na implementação do EntityPicker.

Os dez novos casos passaram. Duas execuções consecutivas da suíte completa em Release passaram nos 2.794 testes. O manifesto regenerado permaneceu sem diferenças. A ampliação do Playground continua pausada.

A seleção final de 153 testes da grade, seletor, mensagens, EntityPicker e medições passou. A alocação ficou entre 29.832 e 29.882 B para busca e entre 59.803 e 59.809 B para página com soma, considerando as duas rodadas finais. A página simples e a atualização do seletor repetiram os números da tabela.

Os 17 cenários funcionais Playwright passaram em Chromium, Firefox e WebKit, tanto no Server quanto no WebAssembly, totalizando 102 execuções. O filtro abrange janelas da grade, pesquisas, seletores dependentes, CRUD, foco de validação e troca rápida de modelo. A publicação local de WebAssembly foi preparada em /Omni.Blazor/ sem o workload opcional wasm-tools. A verificação de formatação dos arquivos C# alterados passou com aviso de carregamento do workspace.
