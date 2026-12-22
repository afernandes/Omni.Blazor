# TreeGrid • lotes 129–138

## 129 a 131 • Colunas e consulta

- Em `OmniTreeGridColumn`, defina `ColumnId` único, imutável e independente do idioma. Sem ele, `Title` continua servindo de identificador. Títulos traduzidos continuam no cabeçalho, nos rótulos acessíveis e nos documentos. Ao substituir títulos antigos por IDs diferentes, migre os nomes das preferências ou use uma nova chave.
- `SetFilterGroups` recebe um `FilterLogic` entre colunas e grupos com lógica própria entre condições. Cada grupo deve referenciar uma única coluna. O predicado local `Filter` continua obrigatório quando informado. O atalho `SetColumnFilters` mantém a conjunção anterior. Os conjuntos de valores aceitam qualquer alternativa correspondente.
- O painel permite duas condições por coluna, com E ou OU. `FilterType` escolhe texto, número decimal, data, booleano ou seleção. Para seleção forneça `FilterOptions`. Use `Property` para manter o tipo original do valor. Os intervalos incluem os dois extremos.
- Regressões cobrem mudança de idioma, composição e rejeição de grupos inválidos, seletores tipados, adição e remoção de condição. O exemplo de planejamento usa um editor numérico em Horas.

## 132 e 133 • Grupos

`GroupByColumns` aceita até oito colunas em ordem de prioridade. O painel acrescenta ou remove uma coluna por vez. A ordenação de cada grupo é estável e precede os critérios de desempate. Os grupos separam irmãos por pai e pelo caminho completo de valores. O indicador apresenta a contagem de irmãos. A contagem não inclui descendentes.

O botão no início do grupo recolhe suas linhas. Os botões acima da tabela permitem restaurá-las. A projeção mantém os índices consecutivos, sem linhas sintéticas, inclusive na janela virtual. O agrupamento não altera as chaves de expansão da hierarquia. O arraste de linhas fica desativado em modo agrupado. Os testes conferem ramos homônimos, expansão, índices e custo linear das chamadas ao seletor de grupo.

## 134 • Total da consulta remota

`SummaryProvider` recebe um `TreeGridQuery` com busca, grupos de filtros, ordenação e agrupamentos. A consulta independe de paginação e expansão. Um novo pedido cancela o anterior e descarta respostas tardias. Falhas são anunciadas com opção de repetir. O descarte cancela o trabalho. `RemoteSummary` só apresenta uma resposta concluída. `GrandTotalTemplate` usa esse valor quando o provedor está configurado. Os subtotais e `GetSummary` continuam vinculados à visão local.

O provedor é responsável pela consulta no servidor, pelas permissões e pelas restrições externas. Delegates locais como `Filter` não são serializados. Reproduza essas condições no serviço e altere `SummaryVersion` ao atualizar dados externos. A regressão compara uma linha visível com um total de mil registros em um provedor controlado.

## 135 e 136 • Confirmação em lote

`VersionSelector` captura um token de versão imutável ao iniciar a edição. `CheckVersionsAsync` recebe as versões originais por chave. Um conflito impede a gravação, mantém o lote e sinaliza as linhas em `ConflictingKeys`. `ValidateBatchAsync` recebe as cópias em conjunto e pode devolver uma mensagem. O exemplo verifica 40 horas considerando também as atividades sem alterações. Cancelamento, recarga e descarte invalidam a validação pendente. O histórico conserva a revisão ao desfazer e refazer.

A verificação prévia não garante exclusão de concorrência entre leitura e escrita. Preserve a revisão em `EditCopy`, confira-a novamente na transação de `BatchUpdated` e trate a falha no consumidor.

## 137 • Visualizações salvas

`AllowSavedViews` e `PreferenceKey` habilitam visualizações nomeadas. Use uma chave distinta por usuário e tela. `SaveViewAsync` cria ou substitui por nome, `ApplyView` restaura a apresentação e `DeleteViewAsync` remove o registro salvo. A coleção admite até 20 nomes com 64 caracteres cada e 65.536 caracteres de JSON no armazenamento local. Falhas de escrita não confirmam alterações na lista.

A visualização guarda ordem, largura, fixação, ordenação e campos agrupados. A busca, os filtros, a seleção, as chaves de expansão e os dados editados ficam fora do salvamento. A troca de chave isola as visualizações. O exemplo exercita recarga e exclusão no navegador.

## 138 • Comparação e homologação

O [programa de medição](evidencias/treegrid-138.cs) usa .NET 10, Release e bUnit. Execute o mesmo binário com a DLL do lote 128 (`0bb52d9`) e a atual, alternando a ordem em quatro pares por modo. Use `--plain` ou `--group` (agrupamento por ID com valor módulo 3). São 500 raízes expandidas com nove filhos cada, 5.000 linhas lógicas e 16 renderizadas. Após 20 aquecimentos, cada execução substitui a coleção 100 vezes. Os tempos usam Stopwatch e as posições 50 e 94 das amostras ordenadas, a partir de zero. Os bytes representam a mediana das alocações do processo inteiro, incluindo bUnit.

| Modo e par | 128 mediana / p95 (ms) | 138 mediana / p95 (ms) | 128 bytes | 138 bytes |
|---|---:|---:|---:|---:|
| Simples 1 | 1,68 / 4,72 | 1,32 / 2,12 | 484576 | 484672 |
| Simples 2 | 1,42 / 4,46 | 1,32 / 4,47 | 484576 | 484672 |
| Simples 3 | 1,29 / 1,87 | 1,38 / 2,36 | 484576 | 484672 |
| Simples 4 | 1,34 / 4,16 | 1,41 / 2,35 | 484576 | 484672 |
| Agrupado 1 | 4,79 / 11,87 | 5,15 / 9,99 | 2797752 | 1011048 |
| Agrupado 2 | 5,92 / 13,04 | 5,43 / 10,54 | 2798256 | 1011048 |
| Agrupado 3 | 6,09 / 12,79 | 5,08 / 12,47 | 2798256 | 1011048 |
| Agrupado 4 | 8,43 / 13,51 | 5,19 / 10,31 | 4750872 | 1011048 |

A primeira implementação agrupada piorou as quatro medianas, chegando a 10,37 ms. A revisão da representação dos intervalos reduziu alocações, mas ainda perdeu em três pares. A versão final projeta as chaves na ordenação em vez de recalculá-las a cada comparação. Uma regressão limita as chamadas ao seletor. A mediana das medianas agrupadas passou de 6,005 para 5,17 ms (−13,9%, melhora em três pares), com queda de 63,9% nas alocações. Sem agrupamento houve empate em número de pares, 1,38 contra 1,35 ms e mais 96 bytes por operação. O resultado simples é inconclusivo. A medição não inclui pintura no navegador nem latência de rede.

### Regressão

- 3.315 testes de unidade e componentes aprovados em Release, incluindo 12 novos casos.
- 14 casos por combinação de Server e WebAssembly com Chromium, Firefox e WebKit. As 84 execuções passaram, incluindo restauração e exclusão de visualizações, grupos aninhados, filtro numérico e rejeição do lote acima do limite. A cobertura de toque usa viewport emulado.
- Builds Release dos dois hosts sem erros nem avisos. Compatibilidade de API verificada para Omni.Blazor, Spreadsheet e Reporting. Passaram os 78 testes Python e as verificações de código assíncrono, localização e tokens.
- Formatação dos arquivos C# alterados em src e test verificada com código zero e aviso de carregamento do workspace. Manifesto e recursos de localização regenerados.
- Provedores de teste controlados. A integração com uma base transacional real e dispositivos físicos permanece fora desta medição.
