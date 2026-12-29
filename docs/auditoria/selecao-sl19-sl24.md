# Seleção e pesquisa — SL19 a SL24

Base de comparação `31d5efd` (SL18). O Playground continua pausado. As demonstrações ficam em `/showcase/select` nas seções de intervalos remotos e múltiplas cidades por UF.

## Resultados por lote

| Lote | Antes | Depois |
| --- | --- | --- |
| SL19 | O Lookup tipado vinculava uma única chave. No MultiSelect, objetos e valores compartilhavam o tipo. | `OmniMultiLookup<TItem,TValue>` publica as chaves distintas na ordem da seleção. Uma inclusão produziu um evento com [3, 5] e a remoção deixou [5]. A resolução inicial da chave 3 não abriu páginas. |
| SL20 | A busca local usava o texto exibido e correspondência parcial sem distinguir caixa ou acentos. | `OptionSearch<T>` permite pesquisar campos independentes. Para “São Paulo” e “Vila São”, o termo “sao” encontra um prefixo, um sufixo e nenhuma igualdade exata. A opção de distinguir acentos elimina o prefixo sem acento. A pesquisa por “rj” encontra “Rio de Janeiro” pela UF. |
| SL21 | Com o padrão de 50 itens por página e limite de 500, End alcançava o fim da página carregada. Mesmo com mais páginas, o item 100.000 estava fora do limite. | `VirtualizeProvider` em Select e Lookup solicita o intervalo visível. No Chromium Server a primeira leitura recebeu 38 registros. O salto pediu 17 registros a partir do deslocamento 99.983, totalizando 55 registros para selecionar o código 100.000. |
| SL22 | Um timeout gerava um erro após uma chamada. | Com uma nova tentativa configurada e recuperação na segunda chamada, houve duas chamadas e zero notificações de erro. Em falha persistente o limite de três repetições resultou em quatro chamadas e uma notificação. Uma consulta substituída durante a espera não foi repetida. |
| SL23 | Conteúdo padrão nas opções de Select e MultiSelect, cabeçalhos, valor e chips. | Os testes apresentam “Pessoa Ana”, “Grupo Equipe” e “ID 3” mantendo os nomes acessíveis “Ana” e “Equipe” e a remoção pela chave. |
| SL24 | O campo de busca do MultiSelect dependia do placeholder. | O próprio input recebe um nome com a finalidade da busca e o nome do seletor. A regressão cobre teclado, filtro, foco, remoção e substituição do total de 100 mil para dois itens. |

## Contratos e limites

- Use objetos de referência para `TItem` e identificadores estáveis e únicos para `TValue`. `ValueComparer` define a igualdade das chaves. `ResolveItems` carrega os rótulos das chaves externas.
- Em buscas locais, configure `SearchOptions.Fields` com todos os campos desejados, incluindo o texto principal. O padrão mantém a pesquisa anterior. Para dados remotos, o provedor recebe o termo sem espaços nas extremidades e implementa a filtragem.
- Em intervalos remotos, o provedor deve suportar `Skip` e `Take`, manter ordenação estável e retornar o total filtrado correto. Incremente `ProviderVersion` quando o conjunto mudar. O tamanho da página limita cada leitura. A janela usa até 38 linhas de altura fixa. Agrupamento, `ItemTemplate` ou limite de retenção menor que 38 mantêm paginação sequencial. O limite de altura de rolagem do navegador continua aplicável.
- Use `RetryPolicy` somente em leituras idempotentes. Por padrão não há tentativas adicionais. Uma política habilitada trata timeout e falhas HTTP de transporte, 408, 429 e 5xx. `ShouldRetry` permite substituir o critério. A espera dobra até cinco segundos. Cancelamentos não são repetidos. A política se aplica às páginas, sem repetir a resolução de chaves ou alterações no formulário.
- `ItemTemplate` recebe o objeto disponível, `GroupHeaderTemplate` recebe o texto do grupo e `ValueTemplate` ou `ChipTemplate` recebe a chave. O conteúdo deve ser não interativo. Mantenha os seletores de texto descritivos.

## Medição de regressão

A prova `Search_RepeatedRemoteQueriesSL18_RetainsOnlyTheLatestWindow` executa uma consulta de aquecimento e 30 pesquisas no AutoComplete remoto em Release, sem debounce, com 100 mil registros informados e páginas de mil. Use o mesmo filtro de classes nas duas revisões.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~SelectionProviderVolumeTests|FullyQualifiedName~OmniSelectTests|FullyQualifiedName~OmniMultiSelectTests|FullyQualifiedName~OmniAutoCompleteTests|FullyQualifiedName~OmniLookupTests" --logger "console;verbosity=detailed"
```

| Indicador | SL18 | SL24 |
| --- | ---: | ---: |
| Opções montadas no início e no fim | 38 | 38 |
| Chamadas ao provedor com aquecimento | 31 | 31 |
| Bytes alocados no processo | 29.250.832 | 29.004.928 |
| Tempo observado em ms | 91,31 | 70,99 |
| Testes aprovados no filtro | 105 | 120 |

Os indicadores estáveis são o número de opções e de chamadas. A alocação inclui o processo de testes e a duração depende da carga da máquina. Uma execução por revisão não estabelece ganho estatístico de velocidade nem mede memória retida após coleta.

## Compatibilidade e acessibilidade

- O ApiCompat do SDK comparou as DLLs Release da base e da revisão sem detectar quebra. A base foi compilada a partir do arquivo Git com MinVer 0.13.1-alpha.0.59. O catálogo manteve os 3.197 parâmetros anteriores, incluindo tipo, categoria, obrigatoriedade e valor padrão. São 58 entradas adicionais, incluindo o novo componente, totalizando 222 componentes.
- A suíte .NET em Release passou em 3.488 testes. Foram verificadas também as regras de segurança assíncrona, localização e tokens.
- Nos fluxos via Playwright, o teste de intervalos verifica a opção ativa no DOM, sua visibilidade, o vínculo de `aria-activedescendant`, a confirmação por Enter e o limite de 38 opções montadas. A busca por UF verifica o nome acessível da opção, transferência de foco, Escape e remoção do chip. A viewport desses dois testes é de 360 × 800. Não houve teste manual com leitor de tela ou aparelho físico.

| Hospedagem | Navegador | Cenários aprovados | Registros recebidos até End | Último deslocamento |
| --- | --- | ---: | ---: | ---: |
| Server | Chromium | 30 | 55 | 99.983 |
| Server | Firefox | 30 | 55 | 99.983 |
| Server | WebKit | 30 | 55 | 99.983 |
| WebAssembly | Chromium | 30 | 89 | 99.983 |
| WebAssembly | Firefox | 30 | 89 | 99.983 |

Os totais de transferência incluem a primeira página e eventuais ajustes da janela pelo navegador. O provedor é simulado em memória. A prova mede registros entregues, sem inferir bytes de rede. As 150 execuções incluem uma regressão já existente de integração com o Playground. Nenhuma alteração foi feita nessa área.

## Inventário de rotas

A comparação visual do PR #203 encontrou uma diferença de catálogo na rota `/showcase/select`. Os resultados de axe 4.10.3 permaneceram sem violações nas 134 rotas quando a lista recebeu `OmniLookup`. O teste de inventário falhou antes da correção e passou depois. SL24 acrescenta `OmniMultiLookup` à mesma rota, preservando as contagens históricas. O teste de inventário verifica todas as rotas antes da comparação.

O artefato WebAssembly de SL24 foi publicado localmente em Release, sem as otimizações opcionais de wasm-tools. Playwright 1.66.0 e axe 4.10.3 verificaram a rota /showcase/select em Chromium a 1.366 px e 360 px com toque emulado. Ambos registraram zero violações e zero regras pendentes de revisão na página inicial da rota. Os estados interativos foram verificados separadamente nos testes de navegador.
