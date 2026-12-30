# Seleção — SL37 a SL42

Base de comparação SL36 (`ad89807`). Os recursos ficam desligados por padrão. O exemplo interativo está na seção **Seleção em lote** de `/showcase/select`. O Playground continua pausado.

## Comportamento e regressões

| Lote | Antes | Depois e cobertura |
| --- | --- | --- |
| SL37 | Inclusão individual ou por filtro | Com `AllowPaste`, o usuário pode colar códigos separados por vírgula, ponto e vírgula, tabulação ou quebra de linha. A entrada aceita até 32.768 caracteres e 500 códigos distintos, sem diferenciar caixa. `PasteKey` define a chave local. O resolvedor remoto `ResolvePastedItems` recebe uma chamada por tentativa. Falta de código, ambiguidade local, item desabilitado e excesso de seleção impedem a alteração inteira. O teste de troca de versão descarta o retorno tardio. |
| SL38 | Busca sem opções encerrava a interação | Com `Searchable` e `CreateItem`, a digitação faz zero criações. A confirmação explícita cria e seleciona um item. A aplicação valida, persiste e atualiza a fonte. Mudança da busca cancela o pedido e impede seleção tardia. O cancelamento do cliente não desfaz uma gravação já confirmada pelo servidor. |
| SL39 | Acesso pela lista ou pesquisa | `FavoriteValues` e `RecentValues` sugerem até dez chaves de cada lista, priorizando favoritos. O teste elimina duplicados, ausentes, selecionados e desabilitados. Em uma fonte remota somente as opções carregadas ficam disponíveis como atalhos. `RecentValuesChanged` entrega as dez chaves mais recentes. A aplicação controla o armazenamento. |
| SL40 | Ordem da fonte e rótulos simples | `OptionSearch.Relevance` ordena resultados locais por pontuação decrescente, preservando empates. O provedor controla a ordem remota. `HighlightMatches` destaca trechos do rótulo em AutoComplete e MultiSelect. As regressões cobrem acentuação, sufixo, caracteres HTML e ordem. O template de item tem precedência. |
| SL41 | Painel ancorado em todas as larguras | Com `AdaptivePanel`, até 600 px o painel fica na base da área visível, limitado a 90% de sua altura. O teste usa 360 px com toque e 1.280 px com teclado. No WebKit, ao tocar em Fechar, o foco podia ficar no corpo da página. A recuperação passou a abranger esse caso quando a folha está aberta, sem tomar o foco de outro controle. |
| SL42 | Sem verificação da fronteira em lote | 501 códigos distintos geram zero consultas de resolução. Um lote de 500 mais um repetido faz uma chamada por tentativa, zero alterações na falha e uma única alteração com 500 valores após repetir. A regressão local de 10 mil itens também verifica que os novos controles continuam ausentes no uso padrão. |

## Medições

Uma execução anterior às alterações de AutoComplete remoto registrou 177,85 ms, 29.231.744 bytes alocados, 31 chamadas e 38 opções montadas no início e no fim. Para comparar versões, os dois cenários abaixo usam o mesmo assembly de testes Release e alternam as DLLs SL36 e SL42 em seis pares de processos isolados. Os valores são medianas. O contador de alocações mede o processo inteiro durante as consultas, sem inferir memória retida.

| Cenário bUnit | Tempo SL36 | Tempo SL42 | Alocação SL36 | Alocação SL42 |
| --- | ---: | ---: | ---: | ---: |
| MultiSelect padrão, 20 buscas em 10.000 opções locais | 410,07 ms | 404,43 ms | 4.814.376 B | 4.844.692 B |
| AutoComplete remoto, 30 buscas de mil itens com total informado de 100 mil | 152,91 ms | 160,19 ms | 29.231.744 B | 29.230.500 B |

Os testes `Search_DefaultMultiSelectSL42` e `Search_RepeatedRemoteQueriesSL18` fazem uma consulta de aquecimento antes do cronômetro. No cenário local houve aumento de 0,63% nas alocações. O remoto manteve 31 chamadas incluindo o aquecimento, com 38 opções montadas antes e depois. O tempo remoto mediano aumentou 4,76%. A faixa observada passou de 124,50–198,19 ms para 137,43–225,22 ms. Os intervalos se sobrepõem e os dados não demonstram melhoria de velocidade. A referência medida precede o ajuste de contraste do TreeSelect em `e6bc148`, componente fora dos dois cenários.

## Validação

- 3.523 testes .NET aprovados. ApiCompat do SDK sem quebra binária. Os 3.304 parâmetros anteriores preservam tipo, categoria, obrigatoriedade e padrão no catálogo com 3.314 parâmetros.
- 41 cenários de Playwright por combinação. Server com Chromium, Firefox e WebKit. WebAssembly publicado localmente com Chromium e Firefox. Na rodada final, 40 passaram por combinação e a asserção adicional de SL28 consultou o atributo ARIA no texto interno. O teste corrigido aguarda a seleção global e verifica o estado da opção antes de cada Enter. Passou separadamente nas cinco combinações. Total consolidado de 205 verificações.
- A publicação local do WebAssembly usou o SDK sem a carga opcional wasm-tools. O axe-core 4.10.3 não apontou violações nem itens para revisão no estado inicial de /showcase/select em desktop e toque emulado. A auditoria de contraste do CI aplicada localmente à rota passou em repouso, hover, foco e ativação, nos temas claro e escuro. O estado inicial no tema escuro do TreeSelect havia registrado 1,023 para mínimo de 4,5 antes de usar a superfície de entrada do tema.
- Verificações de segurança assíncrona, localização, tokens e rotas concluídas. O dotnet format concluiu com aviso de carregamento da solução. Dados controlados, sem aparelho físico, leitor de tela real, serviço autenticado ou teste de persistência externa.
