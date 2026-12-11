# Migração das evoluções de setembro de 2026

Este documento descreve o código desta revisão, ainda sem uma nova publicação. Consulte a versão resolvida no projeto consumidor antes de usar novas APIs; o catálogo MCP embutido precisa corresponder ao pacote instalado.

## Mudanças de comportamento

| Superfície | Comportamento e ajuste do consumidor |
|---|---|
| Markdown / HtmlEditor | HTML permitido passa por parsing HTML5 e uma lista explícita de tags, atributos, estilos e URLs. Atributos arbitrários, conteúdo executável, SVG/MathML e CSS fora da política são removidos. `AllowHtml=false` continua codificando HTML como texto. Use templates para UI interativa, em vez de inserir scripts ou formulários no HTML. |
| HtmlEditor | `Value` externo só substitui o rascunho quando o parâmetro muda. O editor só libera digitação depois da inicialização do JS. `ReadOnly` é respeitado; `ModeChanged` permite controlar Design/Source. |
| FileUpload | `MaxFileCount` vale para a seleção acumulada. Um lote que ultrapassa o limite é rejeitado com mensagem localizada. Inputs anteriores permanecem vivos enquanto seus `IBrowserFile` estiverem selecionados, permitindo ler streams após novas seleções. O consumidor deve descartar seus streams e respeitar `OpenReadStream(maxAllowedSize)`. |
| CSV | `ExportTextPolicy=SpreadsheetSafe` é o padrão. Textos interpretáveis como fórmulas recebem apóstrofo; valores numéricos tipados preservam sinal e valor. Para integração que exige texto exato, selecione conscientemente `CsvTextPolicy.PreserveText`. Cada seletor é avaliado uma vez por célula. |
| DataGrid remoto | `MaxUnpagedItems=10000` limita pedidos sem paginação. Use paginação/provider para volumes maiores. Falhas mostram recuperação na UI; `DataLoadFailed` entrega diagnóstico. `RefreshAsync` explícito continua propagando a falha para coordenadores de CRUD. |
| Pivot local | Limites padrão: 50000 registros, 8 dimensões, 100000 células. Valores `decimal`/inteiros preservam aritmética decimal; séries com `float`/`double` usam ponto flutuante. Overflow e valores não finitos não geram uma matriz enganosa. Tipos de valor podem ser usados como registros. |
| IA | Limites padrão: 200 turnos, 32000 caracteres de entrada, 128000 de resposta. Resposta limitada sinaliza `IsTruncated`. A UI usa erro genérico; `LastError` preserva a exceção para diagnóstico. Callbacks não mantêm o gate de envio adquirido após falha. |
| Plurais | CLDR 48 substitui regras manuais incompletas. A escala decimal é significativa e a categoria é recalculada na cultura da tradução usada no fallback. Isso corrige diferenças entre pt-BR, pt-PT e francês. |
| Gráficos | `ShowDataTable=true` oferece tabelas com valores e linhas focáveis pelo teclado. Use `false` quando a aplicação já fornecer uma alternativa equivalente. |
| WorkflowDesigner | Sem `UpdateNode`, editar o inspector agora substitui `Data` e publica `NodesChanged`. Use `UpdateNode` para também projetar título, ícone ou outros atributos visuais. A seleção local é preservada quando o pai renderiza novamente; uma mudança no parâmetro `Selection` sincroniza a seleção externa. |
| Formulários sem elemento HTML form | A troca de `EditContext` recria os validadores e campos do contexto, como já ocorria no caminho com `EditForm`. Isso permite trocar/restaurar o modelo do inspector sem reutilizar um `DataAnnotationsValidator` vinculado ao contexto anterior. Callbacks atrasados do inspector anterior são ignorados pelo WorkflowDesigner. |

## Novos componentes e propriedade dos recursos

| Componente | Contrato |
|---|---|
| `OmniConnectionStatus` | Recebe `ConnectionSnapshot` com rede/API/circuito independentes. `Probe` é explícito e cancelável. Não há polling oculto nem inferência de saúde da API por `navigator.onLine`. |
| `OmniNotificationCenter` | Usa `OmniItemsProvider<NotificationItem>` paginado e `MarkRead`. O feed, a autorização e a persistência são do consumidor; erro na marcação mantém o estado anterior. |
| `OmniTransferQueue` | Apresenta `TransferQueueController`, criado e descartado assincronamente pelo dono. `TransferJob.Execute` recebe progresso e cancelamento reais. Retry inicia nova tentativa; retomada parcial depende do backend. A capacidade inclui itens concluídos até sua remoção. |
| `OmniRecurrenceEditor` | Edita `RecurrenceRule` com data civil, horário, fuso, frequência, término e exclusões. O preview tem horizonte limitado. Horários inexistentes por DST são pulados; horários ambíguos escolhem a primeira ocorrência UTC. O showcase de SchedulerForm integra o campo ao draft do DataForm. |
| `OmniDiffViewer` | Compara texto codificado, inline ou lado a lado, com limites de caracteres e matriz de comparação. Não executa merge automático. |
| `OmniDocumentViewer` | Usa `Source` ou `Provider`, com erro, download e zoom. Texto é codificado; imagens e PDF usam URLs seguras. PDF usa suporte nativo do navegador, sujeito às capacidades do host. `ContentTemplate` permite adaptadores específicos. |
| `OmniMentionInput` | Busca sugestões por provider com cancelamento e precedência da consulta mais nova. Emite texto e `MentionSelection` com ID/span. Alterar uma menção invalida sua identidade. Pode ser usado em `OmniPromptInput` e `OmniAiConversation` por `MentionItemsProvider`. |

## Pivot remoto e documentos de workflow

`AggregateProvider` recebe `PivotAggregateRequest` com pai do drill-down, Skip/Take e limites de colunas/células. Retorna uma `PivotAggregatePage` com colunas identificadas e linhas de valores `decimal?`. Totais são calculados pelo provider: a RCL não tenta re-agregar uma página parcial como se representasse todo o conjunto. `RefreshAggregatesAsync` é cancelável e descarta respostas ultrapassadas. O showcase `/showcase/pivot` demonstra a navegação com agregados locais pré-calculados, substituíveis por uma API autorizada.

`WorkflowDocuments.Capture` cria um snapshot visual com payload tipado, usando uma função explícita de clone. `Serialize` e `Deserialize` recebem `JsonTypeInfo<WorkflowDocument<TPayload>>`, permitindo contextos gerados para AOT. O formato v1 exige `SchemaId` compatível, IDs únicos, coordenadas finitas e portas/conexões existentes. Limites: 2000 nós, 10000 conexões, 256 portas por nó e 2 MiB serializados por padrão. `RestoreNodes` devolve os nós para o parâmetro controlado do designer. A validação de regras de negócio continua no `Validator` da aplicação antes de aplicar um documento importado. A RCL não executa workflows.

## Persistência de views e compatibilidade

`DataGridViewState` continua na versão 1. Não foi inventada uma migração de versão sem um formato anterior diferente a converter. Mantenha `PropertyName` estável, remova configurações de colunas que saíram do schema e use chaves de storage que incluam conta/tenant/contexto. O contrato atual rejeita versões desconhecidas; uma futura migração deve ser explícita e coberta por fixtures da versão publicada.

O congelamento de API 1.0 deve abranger parâmetros/eventos, configurações fluentes, JSON persistido, tokens CSS e teclado. Esta revisão é aditiva nas APIs novas, mas inclui as mudanças de comportamento descritas acima; não declara compatibilidade estável 1.0 nem homologa providers externos.
