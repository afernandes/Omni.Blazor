# OmniTreeGrid • lotes 89–98

## 89–91 • Janela de renderização

O [programa de medição](evidencias/treegrid-89.cs) usa um console net10.0 em Release com Microsoft.AspNetCore.App, bUnit 2.15.2, AngleSharp 1.11.1 e as bibliotecas locais Omni.Blazor e Omni.Localization. Foram 500 raízes com nove filhos cada, uma coluna, três aquecimentos e 15 amostras, trocando a coleção de raízes. O programa exige que VisibleRowCount permaneça em 5.000. Execute sem argumentos e depois com `--virtual`.

| Execução local | Linhas no DOM do bUnit | Mediana | Máximo |
| --- | ---: | ---: | ---: |
| Antes da virtualização | 5.000 | 93,77 ms | 108,56 ms |
| Janela inicial do lote 91 | 16 | 1,73 ms | 8,94 ms |
| Lote 98, virtualização desligada | 5.000 | 111,04 ms | 135,56 ms |
| Lote 98, virtualização ligada | 16 | 1,58 ms | 7,87 ms |

A medição inclui recomposição e renderização em bUnit, sem pintura, rede ou custos do navegador. A janela reduz a quantidade de elementos. A construção da lista lógica continua limitada por MaxVisibleRows e MaxDepth.

- Virtualize é opcional. ViewportRows aceita de 1 a 100 e usa 12 por padrão, com até quatro linhas extras de cada lado. Use templates de uma linha que caibam em 48 px.
- Home, End e setas permitem navegar para fora da janela, inclusive voltar ao pai. A seleção acompanha a chave estável. A posição acessível inclui o cabeçalho. Falhas de carga têm nova tentativa dentro da própria linha virtual.
- Exemplo interativo em `/showcase/tree-grid`. Procure o código 5009 para ver o grupo 5000 e seu último filho.

## 92–94 • Dados e consultas

ChildrenPageProvider recebe o pai, OmniItemsRequest e CancellationToken e devolve OmniItemsPage. Use uma única origem de filhos. ChildrenPageSize começa em 50. A página seguinte usa o número já recebido como Skip. O limite efetivo combina MaxChildrenPerNode e MaxCachedItems. A ordem precisa ser estável entre páginas e cada chave deve ser única em toda a árvore. Recolher o ramo cancela uma carga pendente. Uma página inválida não substitui a anterior.

Filter mantém os caminhos até as correspondências, sem alterar as chaves expandidas. A busca alcança filhos locais e páginas já carregadas dentro dos limites de percurso. Não consulta todos os ramos de um serviço remoto. LevelComparer recebe o nível zero para raízes e ordena somente irmãos. Para refazer a consulta, substitua o delegate quando o critério mudar.

## 95–96 • Estado e arquivos

CaptureLayout produz TreeGridLayout com chaves expandidas, chave selecionada e títulos das colunas visíveis em ordem. O aplicativo escolhe onde persistir o objeto. Use títulos únicos e estáveis. Para chaves que não sejam strings, forneça funções inversas de codificação e decodificação. ApplyLayoutAsync recebe um resolvedor de seleção para obter o registro atual e valida a configuração antes de aplicá-la.

GetExportTable percorre a lista lógica, incluindo linhas fora da janela. A primeira coluna registra o nível a partir de 1. A ordem de percurso preserva a hierarquia. Colunas usam Property para valores tipados ou TextSelector para texto. Templates visuais precisam de um desses seletores. ExportXlsxAsync e ExportPdfAsync usam os pacotes opcionais Spreadsheet e Reporting. Incluem somente ramos exibidos e páginas carregadas, sem novas requisições. O limite padrão de 100.000 células inclui o cabeçalho.

## 97 • Intermitências

No WebKit com WebAssembly, o diagnóstico anterior de timeout já mostrava foco no H1. O teste agora consulta o marcador de foco a cada 50 ms, independentemente de requestAnimationFrame. Uma regressão suspende os quadros de animação e exige o evento real de foco.

No Firefox com Server, o teste anterior expirou com o status de salvamento vazio. A regressão de teclado agora posiciona o controle e usa Enter para salvar e restaurar. Os textos esperados e os limites de tempo foram mantidos. As causas históricas específicas não foram demonstradas.

## 98 • Validação integrada

| Verificação | Resultado |
| --- | --- |
| Suíte Omni.Blazor.Tests em Release | 3.268 aprovados, nenhum ignorado |
| Navegadores em Server | Chromium 9/9, Firefox 9/9, WebKit 9/9 |
| Navegadores em WebAssembly | Chromium 9/9, Firefox 9/9, WebKit 9/9 |
| Regressões Python | 49 em scripts e 29 em scripts/tests |
| APICompat 0.13.0 | Omni.Blazor, Reporting e Spreadsheet sem quebra detectada |
| Builds Release dos dois hosts | Sem erros ou avisos |
| Formatação dos arquivos C# alterados | Código de saída 0, com aviso de carregamento do workspace |
| Contratos | Manifesto e recursos gerados, verificações de segurança assíncrona, localização e tokens |

Os testes de navegador cobrem a janela de 5.000 linhas, pesquisa até o último código, navegação, seleção, restauração, axe e viewport tátil simulado. A matriz é focada nas áreas alteradas. Ainda não há homologação em dispositivos físicos, com leitores de tela ou em aplicativos de escritório. Os resultados não garantem ausência de intermitências futuras.
