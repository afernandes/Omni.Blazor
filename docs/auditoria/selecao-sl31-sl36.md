# Seleção e pesquisa — SL31 a SL36

Base de comparação `36fd990`, correspondente à integração de SL30. O Playground continua pausado. Os exemplos de uso estão em `/showcase/select`.

## Contratos e evidências

| Lote | Comportamento anterior | Alteração e critério de regressão |
| --- | --- | --- |
| SL31 | A seleção por filtro publicava um evento, mas o campo obrigatório via apenas a coleção de chaves explícitas. | A seleção de todos, a exclusão do último resultado e a reinclusão notificam o EditContext. O teste restaura 100 mil resultados com uma exclusão sem consultar o provedor. A restauração anterior que termina depois de uma limpeza não volta a validar o campo. |
| SL32 | Uma consulta distante podia sobrescrever a janela mantida após o retorno. Uma página vazia usava o deslocamento como total mesmo após uma redução. | Voltar à primeira janela cancela a consulta distante. No deslocamento 99.990, um provedor que informa três registros deixa o total em três. |
| SL33 | Um pai ainda em carregamento podia parecer uma alteração de chave na edição. | CascadePending adia a resolução. O teste observa zero resoluções enquanto aguarda, uma ao completar a chave e uma única limpeza na troca real. O exemplo encadeia região, cidade e pontos de entrega. |
| SL34 | A seleção de ramos dependia dos descendentes conhecidos pela árvore. | DescendantKeys permite marcar três chaves com zero consultas de filhos. A expansão faz uma consulta. Há regressões para resposta tardia, ciclo, nova tentativa, folha pré-selecionada e caminho de pesquisa. |
| SL35 | O seletor já tinha seleção múltipla, resolução de chaves e seleção entre páginas. A grade embutida não expunha filtros avançados e preferências de colunas. | Uma consulta tipada reduz duas linhas locais a uma e chega ao provedor remoto. A chave de persistência é opcional. PanelActions aceita ações definidas pelo aplicativo. |
| SL36 | A janela remota tinha um teste de acesso distante com 100 mil resultados. | A nova prova alterna cem vezes entre o início e o fim em três volumes e registra chamadas, linhas e retenção. |

## Uso e limites

- Use `Value` para chaves explícitas e `ResultSelectionChanged` para a consulta global. `RestoreResultsAsync(null)` limpa o escopo. A restauração é uma edição e exige a versão atual do provedor. O aplicativo pode chamar `ResetDirty()` após hidratar um formulário. `MinSelectedItems` conta chaves distintas ou o total menos exclusões. `MaxSelectedResults` limita a validação global. O limite de inclusão explícita `MaxSelectedItems` continua impedindo a seleção de todos.
- O controle integra a validação interna e as notificações do EditContext. Validadores externos que leem somente a coleção explícita precisam interpretar a seleção global separadamente. O servidor continua responsável pela autorização, ordenação estável, total filtrado, unicidade das chaves e revalidação da operação. Altere `ProviderVersion` quando o conjunto mudar. Sem um sinal da aplicação, o cliente não consegue detectar todas as remoções ou mudanças de permissão.
- Use uma tupla imutável em `CascadeKey` para combinar os ancestrais. Informe `CascadePending` durante a hidratação e desabilite a entrada quando os pais necessários estiverem vazios. O carregador de pontos usa dados simulados e o contrato assíncrono da biblioteca.
- Para árvores sob demanda, forneça raízes em `Data`, chaves únicas em toda a árvore, `HasChildren` e `ChildrenProvider`. O cache de ramos expandidos dura até a troca do provedor, versão, pesquisa ou descarte. Use `LeafOnly` quando os pais não forem selecionáveis. A seleção de ramos não carregados requer chaves completas por `DescendantKeys`. Isso materializa chaves, não os dados de todos os nós.
- A aplicação pesquisa a hierarquia e entrega novos caminhos completos por `SearchPaths`. Volte a null para restaurar a navegação. O exemplo pesquisa cidades localmente. O provedor remoto de uma aplicação deve cancelar consultas antigas e retornar apenas caminhos autorizados.
- No EntityPicker use `FilterSchema`, `AdvancedFilter` e `ShowFilterBuilder` para consultas por campo. A busca textual remota continua sendo interpretada pelo provedor. Configure `GridPersistKey` por tela e usuário somente quando fizer sentido salvar preferências. As operações de criar e editar permanecem sob controle da aplicação.

## Medições em Release

A comparação usou o mesmo binário de testes com duas cópias isoladas das dependências, trocando apenas Omni.Blazor.dll entre SL30 e SL36. A suíte de controle tem seis casos. Em SL30 passaram os três de volume e falharam os três que reproduzem as correções de SL31 e SL32. Em SL36 passaram os seis.

| Indicador | SL30 | SL36 |
| --- | ---: | ---: |
| Notificações do campo ao selecionar todos | 0 | 1 |
| Cancelamento da solicitação distante ao voltar | não | sim |
| Total após o provedor reduzir a população para 3 | 99.990 | 3 |
| Linhas retidas em 10 mil, 100 mil e 1 milhão | 38 | 38 |
| Chamadas por 100 alternâncias com páginas de 20 | 200 | 200 |
| Linhas transferidas por 100 alternâncias | 3.800 | 3.800 |

O teste de volume solicita 80 linhas por vez, alternando entre os dois extremos, com um provedor em memória. Mede o limite da janela, sem criar um milhão de objetos ou simular custo de rede. Em SL33 a SL35 as comparações são funcionais, pois as novas opções não existem em SL30.

O cenário `Search_RepeatedRemoteQueriesSL18_RetainsOnlyTheLatestWindow` exercita a pesquisa sequencial no AutoComplete com uma consulta de aquecimento, 30 pesquisas, páginas de mil registros e 100 mil declarados. A primeira execução antes das alterações registrou 153,17 ms e 29.287.184 bytes. Para a comparação controlada, seis pares de processos executaram o mesmo teste alternando a ordem das versões.

| Indicador | SL30 | SL36 |
| --- | ---: | ---: |
| Opções montadas no início e no fim | 38 | 38 |
| Chamadas incluindo aquecimento | 31 | 31 |
| Mediana dos bytes alocados pelo processo | 29.231.744 | 29.231.744 |
| Mediana em ms | 179,13 | 167,93 |
| Mínimo e máximo em ms | 123,42 a 314,12 | 125,53 a 200,46 |

A variação entre processos impede concluir que houve ganho de velocidade. As leituras de tempo, em ms, foram 143,86 / 311,01 / 214,39 / 123,42 / 139,27 / 314,12 em SL30 e 195,66 / 174,15 / 125,53 / 136,42 / 161,71 / 200,46 em SL36.

## Verificação

- 3.513 testes de unidade e componentes aprovados, sem casos ignorados. Há cobertura para cancelamento, respostas obsoletas, limpeza, edição, seleção parcial, validação e falhas de carregamento.
- 38 cenários em cada uma de cinco combinações de Playwright. Server com Chromium, Firefox e WebKit. WebAssembly com Chromium e Firefox. O fluxo de temas checa nome, visibilidade e largura em 360 e 1.280 px, dois temas e três densidades. Solicita cores forçadas e exercita abertura, expansão e Escape. O suporte a cores forçadas depende do navegador.
- ApiCompat do SDK sem quebra binária. A comparação do catálogo manteve tipo, categoria, obrigatoriedade e padrão dos 3.282 parâmetros de SL30. O novo catálogo contém 3.304 parâmetros.
- Verificações de rotas, tokens, localização, segurança assíncrona e espaços em branco. O dotnet format terminou com código zero e aviso de carregamento da solução.
- A validação usa dados controlados, toque emulado e navegador automatizado. Não houve homologação com aparelho físico, leitor de tela real, rede de produção nem serviço autenticado.
- Após ajustes finais de invalidação e descarte, sete fluxos de seleção foram repetidos em cada combinação de navegador e hospedagem, com 35 aprovações.
- Na publicação local do WebAssembly sem a carga opcional wasm-tools, o axe-core 4.10.3 não registrou violações nem itens para revisão no estado inicial de /showcase/select em desktop e celular emulado. Os estados interativos foram testados separadamente pelo Playwright.
