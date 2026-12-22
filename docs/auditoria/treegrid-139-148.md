# OmniTreeGrid • lotes 139 a 148

## 139–142 • Uma consulta por árvore

Use `QueryProvider` como fonte exclusiva, `KeySelector` com chaves globais estáveis e `HasChildren` de acordo com a árvore filtrada. O exemplo de organização em `/showcase/tree-grid` simula o serviço em memória. O serviço recebe um `TreeGridPageRequest` com os seguintes dados.

- `Query` contém busca, condições tipadas com E/OU, ordenação e campos de grupo. O servidor deve autorizar a consulta, validar campos e tipos, aplicar critérios e incluir ancestrais dos resultados. Ordene irmãos por grupos, critérios e chave estável antes de paginar. Os filtros locais não são reaplicados aos ancestrais.
- `ParentKey` nula solicita raízes. Cada chave não nula solicita somente os filhos imediatos. `Skip` e `Take` se referem a esse nível. Retorne uma página com o total de irmãos. `ChildrenPageSize` também controla as raízes. A carga incremental respeita os limites da árvore. Páginas duplicadas ou incompatíveis são recusadas. Ao mudar a consulta, respostas obsoletas são descartadas.
- Use `CaptureQuery()` para obter critérios independentes da janela. `BindExport` captura os critérios no momento da vinculação e adapta o provedor à exportação existente. Com `Export` ativo, retorne linhas em profundidade com os níveis corretos. Refaça a vinculação após alterar critérios.
- `SummaryProvider` calcula o total geral. `SubtotalProvider` recebe a mesma consulta e retorna até 100.000 subtotais. Para um ramo use a chave da linha. Para um grupo use a chave do primeiro irmão na ordem do servidor e o identificador do campo agrupado. Mude `SummaryVersion` quando a fonte externa mudar. O contador do botão de grupo continua indicando irmãos carregados. O relatório local continua restrito à projeção carregada.

## 143–145 • Gravação em lote

Use `CommitProvider` como alternativa a `BatchUpdated`. Configure `EditCopy` para isolar propriedades mutáveis. `VersionSelector` deve produzir uma revisão imutável. Validação antecipada melhora a interação, mas o servidor precisa comparar as versões dentro da transação. Use o identificador da operação para deduplicação por usuário e contexto.

| Resultado | Tratamento |
|---|---|
| Committed | Limpa o lote e libera outra edição. Atualize a fonte com os registros confirmados. |
| Rejected | Mantém alterações e apresenta a mensagem e os erros por chave e campo. A navegação reabre ancestrais e foca a linha. |
| Unavailable | Permite repetir quando o serviço confirma que a operação não foi executada. |
| Conflict | Forneça as linhas atuais em Conflicts. O painel compara original, edição e servidor. As colunas com MergeField permitem reaplicar o campo local. O servidor prevalece por padrão quando ambos alteraram o mesmo campo. |
| Unknown ou exceção durante o envio | Bloqueia edição, descarte e reenvio. Consulte o resultado pelo identificador e chame ReconcileBatch somente com a confirmação do servidor. |

Ao aplicar uma resolução, a revisão remota passa a ser a base da próxima confirmação. As demais edições são mantidas e o histórico anterior de desfazer é encerrado. O consumidor deve implementar a consulta de conciliação e a retenção dos identificadores além da vida do componente quando necessária. Nenhuma persistência automática de rascunhos foi ativada.

## 146–147 • Apresentações e colunas

Com `AllowSavedViews` e uma `PreferenceKey` distinta por tela e usuário, digite o novo nome e use Renomear ou Copiar na linha da visualização. Apenas uma pode ser padrão. `ResetPresentation` restaura as colunas declaradas sem excluir visualizações. `ViewStore` permite persistir a coleção em serviço autenticado. O armazenamento de preferências correntes continua separado. Layouts incompatíveis com o esquema atual são recusados. Use IDs estáveis e altere a chave ou migre a coleção ao remover colunas. Os valores dos filtros e os dados editados continuam fora das visualizações.

Com `AllowColumnSettings`, pesquise por título ou categoria, oculte e exiba campos, mova-os pelos botões, restaure larguras ou ajuste ao texto renderizado. O ajuste estima a largura a partir da janela atual. O menu de contexto do cabeçalho também abre com Shift+F10 e fixa ou libera o prefixo de colunas. Ocultar campos controla apresentação. O servidor deve continuar aplicando permissões de acesso.

## 148 • Medições reproduzíveis

Execute `dotnet run -c Release --project benchmarks/Omni.Blazor.TreeGrid` com .NET 10. A primeira parte usa bUnit, oito colunas, nove filhos por raiz, todas as raízes expandidas e 16 linhas no DOM. A cada atualização substitui a coleção de raízes, descarta duas execuções de aquecimento e calcula a mediana de nove execuções. Para comparar com o lote 138, foi executado o trecho local do programa com o mesmo binário de medição alternando as DLLs na ordem 138, 148, 148, 138.

| Linhas | Campos agrupados | 138 em ms, execuções 1 e 2 | 148 em ms, execuções 1 e 2 |
|---:|---:|---:|---:|
| 10.000 | 0 | 8,52 e 5,57 | 7,45 e 7,44 |
| 10.000 | 8 | 112,95 e 63,38 | 90,02 e 129,91 |
| 50.000 | 0 | 30,88 e 22,16 | 18,67 e 28,92 |
| 50.000 | 8 | 364,04 e 531,13 | 459,49 e 390,81 |

Havia outras verificações na máquina durante a comparação. A dispersão impede afirmar melhora ou regressão consistente. O custo de reconstruir oito níveis de grupos continua relevante mesmo com a virtualização. Para consultas grandes, priorize páginas no servidor. Esses números não medem pintura no navegador.

### SQLite e concorrência

A segunda parte usa SQLite em memória com duas conexões, índice por pai e chave e um milhão de registros. O TreeGrid carrega duas páginas de 100 raízes e nove filhos por meio de três chamadas. A primeira consulta, limitada aos primeiros 100.000 registros, levou 116,55 ms. A consulta sobre o milhão levou 51,06 ms. São amostras únicas com custos diferentes de aquecimento e sem transporte HTTP. O milhão de registros permanece no banco.

O ensaio de escrita usa o contrato de transação diretamente. Uma segunda conexão altera a versão do último dos 1.000 registros. A tentativa detecta o conflito e reverte os 999 primeiros. Após atualizar a revisão, a gravação levou 24,96 ms. A repetição com o mesmo identificador não alterou os dados. A edição interativa e os estados do componente são testados separadamente. Não houve teste de mil editores simultâneos, banco de produção ou dispositivos físicos.

### Regressão e compatibilidade

- Compilação Release dos hosts Server e WebAssembly e do projeto de navegador sem erros nem avisos. Os 3.323 testes de unidade e componentes passaram, dos quais oito são novos casos do TreeGrid.
- Os 16 cenários selecionados passaram nas seis combinações de host e motor (Chromium, Firefox e WebKit), totalizando 96 execuções. O primeiro ensaio da busca paginada clicava na raiz enquanto os filhos recarregavam e fechava o ramo restaurado. O teste passou a verificar a expansão, o filho filtrado e o fim da paginação antes de abrir o próximo nível. A matriz completa foi repetida. O outro novo cenário cobre ajuste de largura, ocultação, restauração e fixação por teclado.
- Testes Python aprovados (49 + 29), verificações de segurança assíncrona, literais e tokens aprovadas. Foram regenerados o catálogo e 552 chaves de localização. ApiCompat do pacote principal contra a versão 0.13.0 passou. A comparação do catálogo com a revisão bb80a16 identificou seis parâmetros adicionais, sem mudanças nem remoções nos contratos anteriores.
- A verificação de formatação detectou CRLF no C# gerado pela localização. Após normalizar para LF, as verificações de espaços e de formatação completa dos arquivos C# alterados em src e test passaram com código zero. O carregamento da solução pelo formatador emitiu aviso.
