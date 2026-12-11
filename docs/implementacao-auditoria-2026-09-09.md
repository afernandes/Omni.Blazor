# Execução da auditoria de 09/09/2026

O [relatório original](auditoria-tecnica-2026-09-09.md) permanece como registro da revisão `bccda65b1f540b5d70c2dd602fe2eef016a3ef21`. Este documento registra a implementação posterior, autorizada pelo usuário. Consulte também o [guia de migração](migracao-auditoria-2026-09-09.md): existem mudanças deliberadas de comportamento. As alterações estão no workspace, sem commit, tag ou publicação.

## Correções

- [x] F01: sanitização HTML5 por parser e lista de permissões, no C# e no navegador; bloqueio de esquemas executáveis, atributos/eventos e namespaces não permitidos. Evidência: `HtmlSanitizer.cs`, `omni-html-sanitizer.js`, `MarkdownSanitizerTests.cs` e `ModuleSafetyBrowserTests.cs`.
- [x] F02: preservação dos caracteres Unicode privados que colidiam com os marcadores internos. Evidência: `MarkdownUnicodeTests.cs`.
- [x] F03/F04: rascunho preservado em renders do pai, sincronização de valor externo, modo controlável e ReadOnly efetivo. Edição só é liberada após a inicialização do JS. Evidência: `OmniHtmlEditorStateTests.cs` e `AuditEvolutionBrowserTests.cs`.
- [x] F05: liberação do gate antes de notificar observadores externos, inclusive quando eles lançam exceções. Evidência: `OmniChatClientTests.cs`.
- [x] F06/F13: validação do lote e do limite acumulado antes da seleção, mensagens localizadas e retenção dos inputs necessários aos streams selecionados. Evidência: `OmniFileUploadLimitsTests.cs` e leitura real dos dois arquivos após seleções sucessivas no navegador.
- [x] F07: eventos de teclado de controles internos deixam de ser tratados como navegação da linha. Evidência: testes de módulo e de interação real com input no grid.
- [x] F08: descarte de timers e listeners do editor e gestos do grid, cancelamento e observação de rejeições assíncronas. Evidência: `ModuleSafetyBrowserTests.cs`, incluindo ausência de callback de seleção após destroy.
- [x] F09: snapshots, limites de histórico, escritas coordenadas e invalidação das operações anteriores à limpeza. Evidência: `CommandHistoryConcurrencyTests.cs`.
- [x] F10/F11: regras geradas do Unicode CLDR 48, escala decimal e categoria recalculada na cultura efetiva do fallback. Evidência: `PluralRulesTests.cs` e 5937 amostras oficiais versionadas, com licença.
- [x] F12: política `SpreadsheetSafe` por padrão, opção `PreserveText`, preservação de negativos numéricos e avaliação única do seletor por célula. Evidência: `CsvSafetyTests.cs` e `OmniDataGridCsvTests.cs`.

## Evoluções

- [x] IA: limites de entrada, resposta e retenção, diagnóstico estruturado e aviso acessível de resposta truncada; menções integradas ao PromptInput e à conversa.
- [x] DataGrid: limite remoto sem paginação, diagnóstico e recuperação de falha sem quebrar a propagação explícita usada pelo CRUD.
- [x] Pivot: limites de registros/dimensões/células, acumulação decimal, rejeição de overflow e não finitos, suporte a registros struct e provider de agregados com paginação, cancelamento e drill-down.
- [x] Workflow: documento tipado versionado, schema, validação de referências/geometria/limites, serialização com contexto gerado compatível com AOT e exemplo de salvar, comparar e restaurar. Corrigidas também a ausência de `NodesChanged` na edição do inspector sem `UpdateNode` e a perda de seleção no render do pai, reproduzida em WebAssembly e em teste unitário antes da correção.
- [x] Formulários: recriação do conteúdo vinculado ao `EditContext` no modo sem elemento HTML form. A restauração do inspector revelou a exceção `DataAnnotationsValidator does not support changing the EditContext dynamically`; o teste também cobre descarte da validação anterior e rejeição de callbacks do documento substituído.
- [x] Acessibilidade: tokens de alto contraste, teclado nos fluxos alterados e tabela alternativa de dados do gráfico.
- [x] Organização: lógica de editor, upload e Pivot em arquivos parciais e auxiliares próprios; APIs documentadas, manifesto regenerado e 418 chaves de localização geradas.
- [x] Qualidade: cobertura agregada por arquivo/linha real, regressões dos scripts, análise adicional de literais C#/IA e matriz de browser no CI.

## Sete componentes novos

Todos têm implementação, estilos, testes e página de showcase. O catálogo gerado passa a **217 componentes: 216 no pacote principal e 1 no pacote AI**.

| Componente | Entrega |
|---|---|
| `OmniConnectionStatus` | Estado explícito de rede, API e circuito; verificação cancelável. |
| `OmniNotificationCenter` | Feed paginado, leitura individual/em lote, links seguros e recuperação de erros. |
| `OmniTransferQueue` | Fila limitada, concorrência controlada, progresso fornecido pela operação, cancelamento, retry e descarte assíncrono. |
| `OmniRecurrenceEditor` | Frequências diária/semanal/mensal, término, exceções, fuso e preview limitado; integração no SchedulerForm. |
| `OmniDiffViewer` | Comparação inline ou lado a lado com texto codificado e limites de processamento. |
| `OmniDocumentViewer` | Texto, imagem e PDF por fonte/provider, carregamento, erro, download, zoom e adaptação por template. |
| `OmniMentionInput` | Busca cancelável, seleção por teclado, IDs/spans estruturados e invalidação de menções editadas. |

## Validação do código final

| Suíte | Resultado |
|---|---|
| Omni.Blazor.Tests | 2522 aprovados |
| Omni.Localization.Tests | 40 aprovados; inclui 5937 amostras oficiais de plural |
| ManifestGen.Tests | 60 aprovados |
| MCP.Tests | 33 aprovados |
| Scripts Python | 18 aprovados: 13 existentes e 5 novas regressões dos gates |
| Builds Server e WebAssembly Release | Sem erros ou avisos |
| Chromium / Server | 46 aprovados e 1 ignorado na suíte geral; 9 regressões dos fluxos novos aprovadas após os últimos ajustes |
| Chromium / WebAssembly | 46 aprovados e 1 ignorado na suíte geral após os últimos ajustes |
| Firefox / Server | 9 regressões aprovadas em execução isolada |
| WebKit / Server | 9 regressões aprovadas em execução isolada |
| Site preparado / Chromium | 5 testes de catálogo, navegação, abertura direta e recarga aprovados; descoberta de 170 rotas e geração de 169 páginas de rota além da entrada principal |
| Artefato com trimming atualizado | 9 regressões dos novos fluxos aprovadas, incluindo editar/comparar/restaurar workflow |
| Native AOT Windows x64 | Publicação e execução dos smokes da biblioteca e localização aprovadas; inclui sanitização HTML e documento tipado de workflow |
| Pacotes locais | Seis pacotes gerados e consumidos por projetos limpos Server/WASM, localização, AI, JSON, PO e ferramenta MCP |

Total de testes de código/ferramentas .NET: **2655 aprovados**. Os logs de execução estão em `artifacts/auditoria-2026-09-09/`, pasta local ignorada pelo Git. As regressões permanentes estão nas suítes oficiais; o harness histórico da auditoria continua documentando o comportamento anterior.

O teste de catálogo ignorado nos hosts de desenvolvimento exige o site preparado; ele passou nesse artefato. Uma rodada concorrente do Firefox apresentou timeout de navegação aguardando `load`; a rodada isolada passou nos nove casos, sem alteração do código ou aumento de timeout. Os logs de falha foram preservados. As verificações de site comparam navegação e carregamento; as regressões adicionais exercitam as interações no artefato atualizado após os ajustes de formulário.

Cobertura de linhas, combinando resultados por assembly e identidade do arquivo, sem duplicar linhas de métodos:

| Assembly | Cobertura |
|---|---:|
| Omni.Blazor | 80,91% |
| Omni.Blazor.Ai | 94,07% |
| Omni.Localization | 89,59% |
| Omni.Localization.Json | 100,00% |
| Omni.Localization.Po | 85,71% |
| Omni.Blazor.ManifestGen | 97,07% |
| Omni.Blazor.Mcp | 89,16% |

Os sete assemblies superam o gate de 80%. O código CLDR gerado é identificado como tal e segue a exclusão já usada para código gerado; o resolvedor e os operandos escritos à mão continuam medidos. As regras geradas são verificadas pelas amostras oficiais.

## Desempenho e limites da entrega

BenchmarkDotNet, execução curta no Windows 11/i7-12700H/.NET 10.0.12: Markdown curto 4,630 µs/6,93 KB; documento completo 106,921 µs/217,38 KB; fragmento de streaming 51,858 µs/109,48 KB; sanitização HTML 33,713 µs/71,16 KB. A análise HTML5 tem custo superior ao filtro anterior por regex; o aumento é deliberado para corrigir a classe de vulnerabilidade. O orçamento de alocação foi atualizado com a medição. Os tempos de uma execução curta não estabelecem SLA nem comprovam ganho em produção. Detalhes em [benchmarks/README.md](../benchmarks/README.md).

O scan de dependências não identificou vulnerabilidades conhecidas na consulta executada. Isso não substitui revisão de segurança nem cobre futuras publicações de CVEs.

Persistência/autorização de notificações, endpoints de transferência e retomada, materialização de recorrências e regras de edição de ocorrência versus série pertencem à aplicação consumidora. Os componentes entregam contratos e exemplos locais executáveis; não foram conectados a um backend de produção. PDF usa o suporte do navegador, com ponto de extensão para outro renderizador.

A compatibilidade de planilhas Excel/LibreOffice, WebViews/dispositivos físicos, auditoria completa WCAG, execução Linux e CI remoto não foram homologadas nesta execução. O artefato WebAssembly foi publicado com trimming de assemblies; a etapa opcional de otimização nativa do workload `wasm-tools` não estava instalada e não foi executada. Isso é distinto dos smokes Native AOT Windows x64 acima. O congelamento de API 1.0 e migrações de futuros formatos persistidos dependem da versão que será publicada; as mudanças atuais e a versão 1 existente estão documentadas no guia de migração. Não foi criada uma migração fictícia para um formato anterior inexistente.
