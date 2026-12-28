# Seleção e pesquisa — SL25 a SL30

Base de comparação `795dff3` (SL24). O Playground continua pausado. Os exemplos estão em `/showcase/select`.

## Comportamento e regressões

| Lote | Antes | Depois e evidência |
| --- | --- | --- |
| SL25 | Somente o Select buscava intervalos remotos por índice absoluto. | AutoComplete e MultiSelect chegam ao item 100.000 com End. A pesquisa seguinte retorna nove opções e Home permite escolher 000001. O teste de janela pede 17 linhas em duas requisições de 10 e 7. |
| SL26 | Mudar a região exigia limpar a chave do filho no aplicativo. | Lookup e MultiLookup preservam a carga inicial e o mesmo pai. Mudar a chave cancela a consulta em andamento e limpa a seleção. No navegador, trocar Sul por Sudeste remove PR. |
| SL27 | O seletor com grade dependia do texto disponível nas colunas. | O EntityPicker pesquisa o rótulo padrão e aceita campos tipados por meio de SearchOptions. O teste encontra Café com cafe e o navegador retorna RJ ao pesquisar a coluna UF. |
| SL28 | O MultiSelect representava apenas chaves explícitas. | Para 100.000 resultados, excluir uma chave reduz a contagem para 99.999. Reincluí-la restaura o total. A sequência não acrescenta chamadas ao provedor. O teste de navegador atravessa o conjunto nos dois sentidos. |
| SL29 | A árvore entregava a coleção de objetos marcados fora do contrato tipado de formulário. | OmniTreeSelect vincula a coleção tipada. Marcar Sul seleciona três valores. Desmarcar um estado deixa um selecionado e o pai parcial. Os testes cobrem propagação opcional, leitura, atributos e validação externa. |
| SL30 | 222 componentes e 3.255 parâmetros. | 223 componentes e 3.282 parâmetros. Nenhum parâmetro anterior foi removido ou teve tipo, categoria, obrigatoriedade ou padrão alterado. O ApiCompat do SDK conferiu os assemblies Release. |

## Uso e limites

- `VirtualizeProvider` requer total correto, ordenação estável e linhas de altura fixa. Grupos, modelos de altura variável e limites menores que a janela usam paginação sequencial. A janela limita as linhas retidas pelo seletor. O provedor continua responsável pelo custo da consulta.
- Use uma chave estável e imutável em `CascadeKey`. O aplicativo fornece a fonte filtrada pelo pai. Ao mudar de pai, a seleção volta ao padrão de TValue ou à coleção vazia. Use uma chave anulável para distinguir ausência de zero.
- A busca por campos de `SearchOptions` é local. Em consultas remotas o provedor interpreta o termo.
- Para seleção global habilite `AllowSelectAllResults` e trate `ResultSelectionChanged`. O evento entrega termo, versão, total e exclusões, ou nulo ao limpar. `Value` continua reservado às chaves explícitas. Uma regra de formulário sobre a seleção global precisa validar o escopo recebido pelo evento. A opção fica indisponível com limite de seleção ou predicado de itens desabilitados.
- O servidor deve revalidar autorização, filtro e exclusões antes da operação em lote. Incremente `ProviderVersion` quando mudar a população do filtro. A contagem representa o total informado na seleção inicial.
- Em `OmniTreeSelect`, use valores do tipo declarado em todos os nós. A propagação segue os descendentes conhecidos pelo OmniTree.

## Medição em Release

`SelectionProviderVolumeTests.Search_RepeatedRemoteQueriesSL18_RetainsOnlyTheLatestWindow` executado isoladamente antes e depois. Uma busca de aquecimento seguida de 30 buscas com páginas de mil itens e 100 mil resultados declarados. Os bytes correspondem ao processo de teste. Uma amostra por versão serve como verificação de regressão e não permite inferir ganho de velocidade.

| Indicador | SL24 | SL30 |
| --- | ---: | ---: |
| Opções montadas no início e no fim | 38 | 38 |
| Chamadas com aquecimento | 31 | 31 |
| Bytes da primeira execução | 29.229.824 | 29.238.704 |
| Tempo da primeira execução em ms | 126,81 | 200,45 |
| Mediana de seis repetições em ms | 85,66 | 87,39 |
| Mediana de bytes nas repetições | 29.229.824 | 29.231.744 |

A primeira diferença de tempo motivou seis pares adicionais em processos separados, alternando a ordem SL24 e SL30. O mesmo binário de testes executou o método acima via `dotnet vstest` com uma cópia de cada versão da biblioteca. Os tempos em ms foram 93,37 / 86,98 / 74,70 / 85,80 / 85,44 / 85,52 para SL24 e 93,35 / 77,20 / 90,87 / 83,72 / 87,04 / 87,73 para SL30. A mediana aumentou cerca de 2% e 1.920 bytes. A diferença inicial de tempo não se repetiu. Este cenário mede o caminho sequencial existente. A navegação por intervalo tem cobertura funcional separada.

## Validação

- 3.497 testes de unidade e componentes em Release, sem falhas ou ignorados. A regressão de EditContext inclui aria-invalid e aria-required no seletor em árvore.
- 35 cenários de navegador por combinação, em Server com Chromium, Firefox e WebKit e em WebAssembly com Chromium e Firefox. Na primeira tentativa de Chromium WebAssembly, o caso Mesas não estabilizou a posição do controle antes das teclas Home e End. A matriz desse navegador passou integralmente na repetição isolada com os mesmos limites. A causa da intermitência permanece indeterminada.
- O axe-core 4.10.3 encontrou um botão sem nome no exemplo do EntityPicker. Após associar OmniLabel ao InputId, a publicação local em WebAssembly teve zero violações e zero itens pendentes na carga de /showcase/select em desktop e celular com toque. O teste de busca pelo nome acessível passou nas cinco combinações. A auditoria automatizada não cobre leitores de tela reais. A publicação local usou o SDK sem a carga opcional wasm-tools.
- ApiCompat, comparação de catálogo, rotas, segurança assíncrona, localização, tokens, git diff --check e dotnet format nos arquivos C# alterados. O format informou avisos ao carregar a solução e terminou com código zero.
