# Auditoria técnica e evolução — Omni.Blazor

Data: **09/09/2026**. Revisão local: `bccda65b1f540b5d70c2dd602fe2eef016a3ef21`.

**Conclusão:** o projeto tem uma base arquitetural consistente e um catálogo amplo; o investimento prioritário deve ser corrigir falhas de segurança, edição, limites e concorrência, e ampliar a profundidade dos testes de interação. A quantidade de componentes já é suficiente para muitos produtos. As próximas entregas devem aumentar a confiabilidade das jornadas existentes e fechar lacunas funcionais específicas.

Esta é uma auditoria ampla, orientada por risco, com inventário automatizado, leitura dirigida do código, execução das suítes existentes e reproduções adicionais. **Não é uma alegação de revisão manual de cada uma das 210 mil linhas, nem prova de ausência de outros defeitos.** A cobertura de execução está discriminada abaixo. Os componentes da biblioteca, os serviços compartilhados e os contratos dos pacotes receberam prioridade; os aplicativos demonstrativos e templates foram examinados como consumidores, documentação executável e superfície de testes.

O checkout estava limpo no início. Não foram feitas correções no código da biblioteca, alterações de API, commits ou publicação. O gerador do catálogo foi executado e não produziu diferenças de conteúdo nos três artefatos versionados. Este documento e os arquivos locais de reprodução são as entregas da auditoria.

Prioridade: **P1** = corrigir antes de ampliar a superfície afetada ou anunciar estabilidade; **P2** = próxima rodada de qualidade; **P3** = evolução condicionada a necessidade e métricas. Não foi demonstrado um incidente P0 em produção.

## 1. Escopo e estado observado

| Medida | Resultado |
|---|---:|
| Projetos `.csproj` em src/test/tools/benchmarks | 22 |
| Componentes no manifesto regenerado | 210 |
| APIs de configuração catalogadas | 73 |
| Arquivos de código/estilo/scripts inventariados | 1060 |
| Linhas desses arquivos | 210,995 |

As contagens incluem CSS compilado e código gerado versionado; não devem ser interpretadas como linhas exclusivamente autorais. `bin`, `obj` e os novos artefatos desta auditoria não entram no inventário. Evidência reproduzível: [artifacts/auditoria-2026-09-09/inventario.json](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/inventario.json>) e [artifacts/auditoria-2026-09-09/inventario.py](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/inventario.py>).

| Categoria | Componentes |
|---|---:|
| Ai | 7 |
| Buttons | 8 |
| Data | 39 |
| Display | 37 |
| Forms | 14 |
| Inputs | 34 |
| Layout | 34 |
| Marketing | 4 |
| Navigation | 15 |
| Overlay | 18 |

O inventário inclui biblioteca principal, pacote de IA, localização independente e adaptadores JSON/PO, ManifestGen, MCP, benchmarks, Forneria Server/WASM, FoodService e Omni.Templates. Os testes de browser usam o Forneria; não representam execução funcional completa de FoodService ou Omni.Templates.

### Base arquitetural que merece ser preservada

- `OmniComponent`, `FormComponent<TValue>`, `CssBuilder` e `ParameterState<T>` dão uma base comum para atributos, formulários e atualização de parâmetros.
- Serviços JS por capacidade mantêm o interop fora do código de negócio dos consumidores; o loader possui coordenação de chamadas em andamento e descarte.
- O motor de hierarquia já tem limites, controle de concorrência, cancelamento e cache com LRU. Não faz sentido propor novamente sua criação.
- Schemas tipados e `OmniEntityEditor` permitem composição de CRUD com rascunhos e persistência fornecida pelo consumidor.
- A localização está extraída em pacotes independentes. IA depende de `IChatClient`; os consumidores podem selecionar o provedor.
- O manifesto e o MCP compartilham uma superfície gerada, com checagem de versão no catálogo do tool.

Evidência: [src/Omni.Blazor/Components/Base/OmniComponent.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Base/OmniComponent.cs:115>).

```text
115: 
116:     /// <summary>ValueTask overload of <see cref="ObserveTask(Task,string?)"/>.</summary>
117:     protected void ObserveTask(ValueTask task, string? operation = null)
118:         => TaskObserver.Observe(task, DispatchExceptionAsync, operation);
119: 
120:     /// <inheritdoc />
121:     public override async Task SetParametersAsync(ParameterView parameters)
122:     {
123:         await base.SetParametersAsync(parameters);
124:         // Run detection AFTER base sets the parameters, so getters see the new
125:         // values. Handlers fire only on real changes (or first detect).
126:         await ParameterScope.DetectAllAsync();
127:     }
128: }
129: 
130: /// <summary>
131: /// Component base that accepts a <see cref="ChildContent"/> render fragment.
132: /// </summary>
```

Evidência: [src/Omni.Blazor/Services/OmniJsModule.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Services/OmniJsModule.cs:142>).

```text
142:         CancellationTokenSource lifetimeCancellation)
143:     {
144:         // Run callbacks after the caller's lock is released. A cancellation
145:         // callback can complete an invocation and re-enter ExitCall.
146:         await Task.Yield();
147:         lifetimeCancellation.Cancel();
148: 
149:         if (drainTask is not null)
150:         {
151:             try
152:             {
153:                 await drainTask;
154:             }
155:             catch (OperationCanceledException)
156:             {
157:             }
158:         }
```

Evidência: [src/Omni.Blazor/Components/Data/Internal/HierarchyState.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/Internal/HierarchyState.cs:33>).

```text
33:     private int _maxChildrenPerNode = 1000;
34:     private int _maxCachedNodes = 500;
35:     private int _maxCachedItems = 10_000;
36:     private int _maxVisibleRows = 5000;
37:     private int _maxDepth = 64;
38:     private int _maxConcurrentLoads = 4;
39:     private int _cachedItemCount;
40:     private int _disposeState;
```

Evidência: [src/Omni.Blazor/Services/DataGridFormPolicyEvaluator.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Services/DataGridFormPolicyEvaluator.cs:31>).

```text
31:         CancellationToken cancellationToken = default)
32:     {
33:         ArgumentException.ThrowIfNullOrWhiteSpace(policy);
34:         cancellationToken.ThrowIfCancellationRequested();
35:         IAuthorizationService? authorization = services.GetService<IAuthorizationService>();
36:         AuthenticationStateProvider? authenticationState = services.GetService<AuthenticationStateProvider>();
37:         if (authorization is null || authenticationState is null) return false;
38: 
39:         AuthenticationState state = await authenticationState.GetAuthenticationStateAsync();
40:         cancellationToken.ThrowIfCancellationRequested();
41:         AuthorizationResult result = await authorization.AuthorizeAsync(state.User, resource: null, policy);
42:         cancellationToken.ThrowIfCancellationRequested();
```

O avaliador de políticas retorna `false` quando a infraestrutura de autorização não está disponível. Isso é uma boa escolha para a UI. A autorização efetiva das operações deve continuar no backend do consumidor, incluindo quando a UI roda em WASM. [Referência oficial do Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/?view=aspnetcore-10.0).

## 2. Validação executada

Os números abaixo são da execução desta auditoria, não de releases anteriores. Os testes adicionais são **caracterizações de defeitos**: passam quando reproduzem o comportamento incorreto. Isso não significa que os bugs foram corrigidos.

| Verificação | Resultado | Evidência |
|---|---|---|
| Biblioteca e IA/bUnit | 2449 aprovados; 0 falhas; 0 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/auditoria-core.trx>) |
| Localização independente | 10 aprovados; 0 falhas; 0 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/auditoria-localizacao.trx>) |
| ManifestGen | 60 aprovados; 0 falhas; 0 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/auditoria-manifest.trx>) |
| MCP | 33 aprovados; 0 falhas; 0 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/auditoria-mcp.trx>) |
| Reproduções adicionais | 16 aprovados; 0 falhas; 0 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/reproducoes.trx>) |
| Browser Server/Chromium | 38 aprovados; 0 falhas; 1 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/browser-server.trx>) |
| Browser WASM/Chromium | 38 aprovados; 0 falhas; 1 ignorados | [TRX](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/browser-wasm.trx>) |

Também executados:

- Build Release dos hosts Forneria Server/WASM e do projeto de testes de browser: sem erros e sem warnings nesses builds.
- Três gates Python: segurança assíncrona, CSS dos templates copiáveis e literais de localização: aprovados.
- Testes Python dos scripts: 13 aprovados. A execução emitiu um `ResourceWarning` de limpeza de `HTTPError` em teste de 404; não foi uma falha da aplicação.
- Consulta NuGet com dependências transitivas: nenhum pacote vulnerável reportado pelos feeds consultados. Essa consulta não cobre vulnerabilidades no código próprio.
- Regeneração do manifesto: 210 componentes, 73 APIs de configuração; sem diferenças de conteúdo versionado.
- A primeira compilação dos testes da biblioteca emitiu warnings ASP0006 em helpers de `OmniTourTests`/`OmniPivotGridTests`. São alertas sobre números de sequência em RenderTreeBuilder dos testes, separados de erros na biblioteca.
- O teste ignorado em cada host foi `Agent_catalog_ships_with_the_prepared_site`, que requer o artefato preparado para GitHub Pages. As duas execuções incluíram os testes de sweep de rotas nos hosts locais; isso não equivale ao sweep do artefato publicado e trimmed.

Não executado/não verificado: matriz Linux/macOS, Firefox/WebKit, MAUI/Photino, leitores de tela, levantamento exaustivo de contraste por tema/acento, perfil de heap, benchmark de throughput/latência, publicação Native AOT, smoke dos `.nupkg` e artefato final do GitHub Pages. A existência de jobs de CI para esses cenários não equivale a uma execução local nesta auditoria. Cobertura percentual não foi remedida; nenhum percentual histórico é apresentado como atual.

Dados da consulta de vulnerabilidades: [artifacts/auditoria-2026-09-09/vulnerabilidades.json](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/vulnerabilidades.json>). Fontes de reprodução: [artifacts/auditoria-2026-09-09/repro/ReproducoesDotNet.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/repro/ReproducoesDotNet.cs>) e [artifacts/auditoria-2026-09-09/repro/ReproducoesBrowser.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/repro/ReproducoesBrowser.cs>).

## 3. Achados confirmados

São 13 grupos de achados, agrupando manifestações da mesma causa. O mecanismo, a exposição e a recomendação são apresentados separadamente. P1 não significa que todo consumidor é afetado: cada item descreve seu gatilho.

| ID | Prioridade | Achado | Tipo de evidência |
|---|---|---|---|
| F01 | P1 | Sanitização HTML permite entidade nomeada em URL executável | Chromium + DOM do Markdown; exposição condicionada ao uso |
| F02 | P1 | Markdown lança ao receber caracteres de marcador interno | bUnit |
| F03 | P1 | Render do pai sobrescreve rascunho HTML | bUnit + registro de interop |
| F04 | P2 | Mode/Value no Source deixam de acompanhar o pai | bUnit, dois cenários |
| F05 | P1 | Callback final impede liberação do gate de envio de IA | Teste assíncrono determinístico |
| F06 | P1 | Contagem acumulada excedida e exceção ao selecionar muitos arquivos | Eventos de InputFile em bUnit |
| F07 | P2 | Grid consome espaço/teclas de controles internos | Chromium com módulo real |
| F08 | P2 | Callback de seleção ocorre após destroy do editor | Chromium com módulo real |
| F09 | P2 | Load atrasado desfaz Clear do histórico | Interop adiado determinístico |
| F10 | P2 | Regras de plural divergem do CLDR | Execução C# + referência oficial |
| F11 | P2 | Fallback plural usa categoria da cultura solicitada | Catálogo inglês com requisição francesa |
| F12 | P2 | CSV não tem política contra fórmulas textuais | Serialização comprovada; risco no consumidor de planilha |
| F13 | P2 | Erro de upload não é localizado e passa no gate | Fonte + gate executado |

### F01 — P1 — Sanitização HTML permite URL executável por entidade nomeada

**Confirmado em Chromium e na renderização de Markdown.** O sanitizador do editor decodifica entidades numéricas, mas deixa passar `javascript&colon;...`. O parser HTML do navegador converte `&colon;` em `:`, produzindo uma URL JavaScript. O teste inseriu um link que apenas atribui `1` a uma variável de auditoria, tornou a superfície não editável e clicou no link; a variável foi alterada. A superfície não editável corresponde também ao uso do editor desabilitado. Em contenteditable ativo, o clique simples normalmente edita/seleciona o link; por isso a primeira tentativa de clique nesse modo não demonstrou execução.

O sanitizador C# de `OmniMarkdown` mantém a mesma classe de URL quando `AllowHtml=true`; isso foi confirmado via DOM renderizado. A documentação de AllowHtml já exige conteúdo confiável (`OmniMarkdown.razor:33–37`), portanto esse teste demonstra a limitação do sanitizador, não uma quebra da segurança do modo padrão. A execução do payload foi demonstrada no módulo do editor, não em uma aplicação de produção. No editor, a mesma rotina também é usada no tratamento de colagem HTML.

Evidência: [src/Omni.Blazor/wwwroot/js/modules/omni-data.js](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/wwwroot/js/modules/omni-data.js:191>).

```text
191:     return p.indexOf('data:image/png') === 0 || p.indexOf('data:image/jpeg') === 0
192:       || p.indexOf('data:image/jpg') === 0 || p.indexOf('data:image/gif') === 0
193:       || p.indexOf('data:image/webp') === 0;
194:   }
195:   function omniSanitizeEditorHtml(html) {
196:     // Decode numeric entities (&#9;/&#x09;) the browser resolves before the scheme check;
197:     // loop (capped) to defeat double-encoding. Regex is best-effort — prefer a real
198:     // sanitizer (DOMPurify / DOMParser) for hostile input.
199:     for (var i = 0; i < 5; i++) { var d = omniDecodeNumericEntities(html); if (d === html) break; html = d; }
200:     html = html.replace(/[\u0000-\u001F\u007F]/g, ' ');
201:     html = html.replace(/<(script|style|iframe|object|embed|form|svg|math)\b[\s\S]*?<\/\1\s*>/gi, '');
202:     html = html.replace(/<\/?(script|style|iframe|object|embed|form|svg|math|link|meta|base)\b[^>]*>/gi, '');
203:     html = html.replace(/[\s/]on\w+\s*=\s*("[^"]*"|'[^']*'|[^\s>]+)/gi, '');
204:     html = html.replace(/(href|src)\s*=\s*("[^"]*"|'[^']*'|[^\s>]+)/gi, function (m, attr, val) {
205:       var quote = (val && (val[0] === '"' || val[0] === "'")) ? val[0] : '';
206:       var inner = quote ? val.slice(1, -1) : val;
207:       var probe = inner.replace(/\s/g, '').toLowerCase();
208:       var bad = probe.indexOf('javascript:') === 0 || probe.indexOf('vbscript:') === 0
209:         || (probe.indexOf('data:') === 0 && !omniSafeDataImage(probe));
210:       return bad ? (attr + '=' + quote + '#' + quote) : m;
211:     });
```

**Correção recomendada e aceite:** Substituir a filtragem de HTML por regex por sanitização com parser e allow-list de tags, atributos e protocolos. Unificar a política entre editor e Markdown, incluindo o caminho server-side. Avaliar uma implementação mantida, por exemplo [DOMPurify para o navegador](https://github.com/cure53/DOMPurify), considerando licenciamento, CSP e distribuição. Bloquear também esquemas com entidades nomeadas, controles e HTML malformado; manter conteúdo permitido. Validar no DOM real e adicionar testes que falhem antes da correção. Não adotar apenas uma substituição especial para `&colon;`, pois isso não resolve a classe de problema.

Evidência: [src/Omni.Blazor/Utilities/MarkdownRenderer.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Utilities/MarkdownRenderer.cs:370>).

```text
370:     internal static string SanitizeHtml(string html)
371:     {
372:         // Resolve numeric character references (&#9; / &#x09;) — browsers decode these
373:         // BEFORE evaluating a URL scheme, so "jav&#9;ascript:" would otherwise slip past the
374:         // checks. Loop (capped) to defeat double-encoding. Named entities (&lt; …) are NOT
375:         // decoded here (the element/handler filters run afterwards). Regex is still
376:         // best-effort: only pass TRUSTED content; use a DOM/parser-based sanitizer for
377:         // hostile input.
378:         for (int i = 0; i < 5; i++)
379:         {
380:             string decoded = DecodeNumericEntities(html);
381:             if (string.Equals(decoded, html, StringComparison.Ordinal)) break;
382:             html = decoded;
383:         }
384:         // Control chars browsers strip from URL schemes -> space (breaks the scheme).
385:         html = ControlCharRegex().Replace(html, " ");
386:         // Dangerous elements (with content) + their standalone/self-closing tags.
387:         html = DangerousElementPairRegex().Replace(html, "");
388:         html = DangerousElementTagRegex().Replace(html, "");
389:         // Inline event handlers — attributes may be whitespace- OR slash-separated.
390:         html = EventHandlerAttrRegex().Replace(html, "");
391:         // href/src with a dangerous scheme -> neutralized to '#', re-emitting a well-formed value.
392:         html = UrlAttrRegex().Replace(html, NeutralizeUrl);
```

### F02 — P1 — Markdown de entrada pode colidir com marcadores internos e interromper o render

**Confirmado por bUnit.** O texto `\uE0000\uE001` — os três caracteres Unicode reais, não sua grafia escapada — é interpretado como referência a um placeholder interno. Sem placeholders registrados, `ph[0]` lança `ArgumentOutOfRangeException`. A entrada pode vir de texto colado, resposta de IA ou conteúdo persistido; o componente não deveria lançar por caracteres textuais válidos. Uma ErrorBoundary pode limitar o efeito, mas não corrige o parser.

Evidência: [src/Omni.Blazor/Utilities/MarkdownRenderer.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Utilities/MarkdownRenderer.cs:331>).

```text
331:     // ─── Helpers ───────────────────────────────────────────────────────────
332:     private static string Store(List<string> ph, string html)
333:     {
334:         ph.Add(html);
335:         return $"{PH_OPEN}{ph.Count - 1}{PH_CLOSE}";
336:     }
337: 
338:     private static string Restore(string text, List<string> ph)
339:         => PlaceholderRegex().Replace(text, m => ph[int.Parse(m.Groups[1].Value)]);
340: 
341:     private static string Esc(string s)
342:         => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
```

**Correção recomendada e aceite:** Separar tokens internos do texto original ou escapar marcadores antes da análise. Não indexar arrays/listas a partir de conteúdo controlável pelo usuário. Testar caracteres de uso privado, índices grandes, overflow numérico, combinações com links/código e fuzzing de Unicode. O resultado esperado para texto não interpretável é texto seguro, não uma exceção.

### F03 — P1 — Render do pai pode sobrescrever edição HTML ainda não confirmada

**Confirmado na fronteira C#/interop.** Após `OnContentChanged("digitado")`, o campo `_html` contém o rascunho, enquanto `Value` ainda é `"original"` até o blur. Quando o pai reaplica o mesmo `Value`, `OnParametersSet` compara esse valor com o rascunho, marca `_pushHtml` e o próximo render solicita `htmlEditorSetHtml(..., "original")`. O teste registrou essa chamada. Não foi necessário alterar o valor externo para disparar a sobrescrita.

Evidência: [src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor:86>).

```text
86:     // Decide whether to push Value into the DOM based on a PARAMETER change
87:     // (external set) — never on the post-event re-render that follows the editor's
88:     // own OnContentChanged (where Value lags the DOM until the next commit, and
89:     // pushing it would revert the user's edit + reset the caret).
90:     protected override void OnParametersSet()
91:     {
92:         base.OnParametersSet();
93:         if (_created && (Value ?? "") != _html) _pushHtml = true;
94:     }
95: 
96:     protected override void OnInitialized()
97:     {
98:         base.OnInitialized();
99:         _mode = Mode;
100:         // Default keyboard shortcuts (also handled by the JS keydown interceptor).
```

**Correção recomendada e aceite:** Rastrear o último valor realmente recebido do pai separadamente do rascunho do DOM; usar ParameterState ou equivalente integrado ao padrão do projeto. Uma atualização sem alteração de Value deve preservar conteúdo e seleção. Reproduzir em Server/WASM com pai atualizando outro parâmetro durante digitação e confirmar que o blur entrega o texto digitado.

Evidência: [src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor:106>).

```text
106:     protected override async Task OnAfterRenderAsync(bool firstRender)
107:     {
108:         if (firstRender)
109:         {
110:             _selfRef = DotNetObjectReference.Create(this);
111:             await JS.InvokeVoidAsync("htmlEditorCreate", _contentRef, _selfRef, _shortcuts.Keys.ToArray());
112:             _created = true;
113:             _html = Value ?? "";
114:             await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
115:         }
116:         else if (_pushHtml && _mode == HtmlEditorMode.Design)
117:         {
118:             // External Value change → push to the contenteditable (never via markup,
119:             // which would fight the browser and reset the caret).
120:             _pushHtml = false;
121:             _html = Value ?? "";
122:             await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
123:         }
124:     }
```

### F04 — P2 — Mode e Value do editor não são plenamente reativos

**Dois cenários confirmados por bUnit.** Alterar `Mode` de Design para Source depois da montagem não troca a superfície porque `_mode` só recebe `Mode` na inicialização. Se o componente já está em Source e o pai troca Value de `"antigo"` para `"novo"`, o textarea continua com `"antigo"`: a sincronização posterior é condicionada ao modo Design. Isso afeta seleção de documento e edição controlada pelo consumidor.

Evidência: [src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/HtmlEditor/OmniHtmlEditor.razor:95>).

```text
95: 
96:     protected override void OnInitialized()
97:     {
98:         base.OnInitialized();
99:         _mode = Mode;
100:         // Default keyboard shortcuts (also handled by the JS keydown interceptor).
101:         RegisterShortcut("Ctrl+B", () => ExecuteCommandAsync("bold"));
102:         RegisterShortcut("Ctrl+I", () => ExecuteCommandAsync("italic"));
103:         RegisterShortcut("Ctrl+U", () => ExecuteCommandAsync("underline"));
104:     }
105: 
106:     protected override async Task OnAfterRenderAsync(bool firstRender)
107:     {
108:         if (firstRender)
109:         {
110:             _selfRef = DotNetObjectReference.Create(this);
111:             await JS.InvokeVoidAsync("htmlEditorCreate", _contentRef, _selfRef, _shortcuts.Keys.ToArray());
112:             _created = true;
113:             _html = Value ?? "";
114:             await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
115:         }
116:         else if (_pushHtml && _mode == HtmlEditorMode.Design)
117:         {
118:             // External Value change → push to the contenteditable (never via markup,
119:             // which would fight the browser and reset the caret).
120:             _pushHtml = false;
121:             _html = Value ?? "";
122:             await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
123:         }
```

**Correção recomendada e aceite:** Definir explicitamente o contrato controlado de Mode, eventualmente ModeChanged, e sincronizar Value também no modo Source. Registrar os parâmetros e testar Design→Source→Design, troca de documento, disabled, blur e reentrância de ValueChanged, preservando a distinção entre valor externo e rascunho de F03.

### F05 — P1 — Exceção no callback final de IA deixa o semáforo adquirido

**Confirmado por teste assíncrono determinístico.** Um assinante de Changed que lança quando `IsStreaming=false` interrompe o finally antes de `_sendGate.Release()`. Depois de remover esse assinante, um segundo SendAsync retorna sem chamar o provedor; somente o primeiro envio chega ao cliente. Além da indisponibilidade de novos envios, o DisposeAsync de uma instância que possui o cliente pode aguardar esse mesmo gate indefinidamente; essa consequência decorre da leitura do código, não foi aguardada indefinidamente no teste.

Evidência: [src/Omni.Blazor.Ai/OmniChatClient.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor.Ai/OmniChatClient.cs:154>).

```text
154:         finally
155:         {
156:             if (assistant is not null) assistant.IsStreaming = false;
157:             Volatile.Write(ref _isStreaming, 0);
158: 
159:             lock (_stateSync)
160:             {
161:                 if (ReferenceEquals(_cts, cts)) _cts = null;
162:             }
163: 
164:             // The send owns its linked source. Dispose unregisters it from a
165:             // potentially long-lived caller token without racing active use.
166:             cts?.Dispose();
167:             if (!IsDisposed) Raise();
168:             _sendGate.Release();
169: 
170:             if (IsDisposed && Volatile.Read(ref _disposeClientPending) != 0)
171:                 DisposeOwnedClientAfterSend();
```

**Correção recomendada e aceite:** Garantir a liberação em um finally que nenhum callback externo possa interromper. Definir como erros de observadores são propagados/logados sem corromper o estado. Testar exceção no início, streaming e final, assinante que remove outro assinante, descarte reentrante e envio seguinte após falha.

### F06 — P1 — Upload excede limite acumulado e lança na seleção acima do limite

**Dois cenários confirmados na chamada de OnChange de InputFile.** Com Multiple=true e MaxFileCount=1, selecionar um arquivo e depois outro produz duas entradas: a checagem ocorre depois de adicionar. Selecionar dois arquivos de uma vez faz GetMultipleFiles(1) lançar InvalidOperationException antes da lógica de erro amigável; a área `.omni-upload-error` permanece vazia. Em hosts sem uma ErrorBoundary apropriada, uma exceção em evento pode interromper a experiência.

Evidência: [src/Omni.Blazor/Components/Inputs/OmniFileUpload.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Inputs/OmniFileUpload.razor:123>).

```text
123:     private async Task OnChangeAsync(InputFileChangeEventArgs e)
124:     {
125:         _error = null;
126:         var incoming = Multiple ? e.GetMultipleFiles(MaxFileCount > 0 ? MaxFileCount : int.MaxValue) : new[] { e.File };
127: 
128:         foreach (var file in incoming)
129:         {
130:             if (MaxFileSize > 0 && file.Size > MaxFileSize)
131:             {
132:                 _error = $"\"{file.Name}\" ({FormatSize(file.Size)}) ultrapassa o limite de {FormatSize(MaxFileSize)}.";
133:                 continue;
134:             }
135:             if (!Multiple) _files.Clear();
136:             _files.Add(new FileEntry(file));
137:             if (MaxFileCount > 0 && _files.Count >= MaxFileCount) break;
138:         }
139: 
140:         if (OnFilesSelected.HasDelegate)
141:             await OnFilesSelected.InvokeAsync(_files.Select(f => f.File).ToList());
142:         NotifyEditContext();
143: 
144:         // Reset the underlying <input type="file"> so the same file can be
145:         // dropped/selected again. Browsers suppress the change event when the
```

**Correção recomendada e aceite:** Validar a contagem do lote e a capacidade restante antes de materializar/adicionar. Escolher e documentar rejeição atômica ou aceitação parcial. Mostrar mensagem localizada, manter estado válido e testar limite exato, zero, negativo, múltiplas seleções, remoção e reenvio. Para retenção de IBrowserFile entre seleções, também validar a vida útil dos handles no browser; essa retenção não foi homologada pelo teste de contagem.

### F07 — P2 — Navegação de linhas bloqueia teclas de inputs dentro do grid

**Confirmado em Chromium usando o módulo real.** O listener intercepta qualquer target descendente de uma linha com `data-omni-grid-row-index`. Um input nessa linha com valor `AB` continua com `AB` após pressionar espaço: o preventDefault impede a inserção. Home/End e setas também são capturados. O handler Razor da linha não tem o target DOM para distinguir edição de navegação. O cenário é relevante para Template/EditTemplate com controles interativos.

Evidência: [src/Omni.Blazor/wwwroot/js/modules/omni-data.js](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/wwwroot/js/modules/omni-data.js:106>).

```text
106: 
107:     grid.__omniGridKeyboard = function (event) {
108:       if (!event.target.closest('[data-omni-grid-row-index]')) return;
109:       if (event.key === 'ArrowDown' || event.key === 'ArrowUp'
110:           || event.key === 'Home' || event.key === 'End' || event.key === ' ') {
111:         event.preventDefault();
112:       }
113:     };
114:     grid.addEventListener('keydown', grid.__omniGridKeyboard);
115:   };
```

**Correção recomendada e aceite:** Introduzir uma distinção entre foco/navegação da linha e interação com controles internos. Ignorar eventos originados em input, textarea, select, contenteditable e outros widgets quando eles possuem o foco, respeitando teclas modificadoras. Confirmar edição, espaços, Home/End, seleção e Tab em Server/WASM. [Padrão de interação de grid do WAI-ARIA APG](https://www.w3.org/WAI/ARIA/apg/patterns/grid/).

Evidência: [src/Omni.Blazor/Components/Data/OmniDataGrid.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/OmniDataGrid.razor:1543>).

```text
1543:     private async Task HandleFlatRowKeyDownAsync(TItem row, int rowIndex, KeyboardEventArgs args)
1544:     {
1545:         if (!FlatKeyboardNavigationEnabled || rowIndex < 0 || args.AltKey || args.CtrlKey || args.MetaKey)
1546:             return;
1547: 
1548:         switch (args.Key)
1549:         {
1550:             case "ArrowDown":
1551:                 await MoveKeyboardFocusAsync(FindSelectableRowIndex(rowIndex + 1, 1));
1552:                 break;
1553:             case "ArrowUp":
1554:                 await MoveKeyboardFocusAsync(FindSelectableRowIndex(rowIndex - 1, -1));
1555:                 break;
1556:             case "Home":
1557:                 await MoveKeyboardFocusAsync(FindSelectableRowIndex(0, 1));
1558:                 break;
1559:             case "End":
1560:                 await MoveKeyboardFocusAsync(FindSelectableRowIndex(_view.Count - 1, -1));
1561:                 break;
1562:             case " ":
1563:                 await SelectSingleRowAsync(row);
1564:                 break;
1565:             case "Enter":
1566:             case "NumpadEnter":
1567:                 await HandleRowClick(row);
1568:                 break;
1569:         }
1570:     }
1571: 
1572:     private async Task MoveKeyboardFocusAsync(int rowIndex)
```

### F08 — P2 — Timer de seleção continua após destruir o editor

**Confirmado em Chromium.** A sequência criar editor → focus/selectionchange → htmlEditorDestroy ainda provoca OnSelectionChanged depois do destroy. `selTimer` está na closure de create e destroy apenas remove listeners. As chamadas invokeMethodAsync retornam Promise, mas vários handlers usam somente try/catch síncrono; uma rejeição assíncrona não é observada por esse catch. O teste confirmou a chamada tardia; não é uma medição de vazamento de heap.

Evidência: [src/Omni.Blazor/wwwroot/js/modules/omni-data.js](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/wwwroot/js/modules/omni-data.js:230>).

```text
230:     ref.__omniSel = function () {
231:       if (document.activeElement !== ref) return;
232:       if (selTimer) clearTimeout(selTimer);
233:       selTimer = setTimeout(function () {
234:         try { dotnetRef.invokeMethodAsync('OnSelectionChanged', omniEditorState(ref)); } catch (e) { }
235:       }, 120);
236:     };
```

**Correção recomendada e aceite:** Manter um controlador descartável por instância, cancelar timeout, invalidar callbacks e observar Promise com tratamento explícito. Tornar create/destroy idempotentes. Aplicar o mesmo critério aos gestos de resize/drag que registram listeners no document. Exigir zero callbacks após destroy e ausência de unhandledrejection em ciclos de montagem/desmontagem.

Evidência: [src/Omni.Blazor/wwwroot/js/modules/omni-data.js](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/wwwroot/js/modules/omni-data.js:309>).

```text
309:   ns.htmlEditorDestroy = function (ref) {
310:     if (!ref) return;
311:     ref.removeEventListener('input', ref.__omniInput);
312:     ref.removeEventListener('keydown', ref.__omniKeydown);
313:     ref.removeEventListener('paste', ref.__omniPaste);
314:     document.removeEventListener('selectionchange', ref.__omniSel);
315:   };
```

### F09 — P2 — Load antigo pode restaurar histórico depois de ClearAsync

**Confirmado com interop adiado.** O teste iniciou LoadAsync, executou ClearAsync e só então concluiu a leitura do storage com o histórico antigo. O Load publicou esse resultado no cache; uma leitura seguinte voltou a conter o comando removido. Não depende de threads em paralelo: basta reentrância através do await. A lista somente-leitura retornada também é uma visão do dicionário mutável, não um snapshot; isso foi caracterizado separadamente.

Evidência: [src/Omni.Blazor/Services/CommandHistoryService.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Services/CommandHistoryService.cs:30>).

```text
30:     public async Task<IReadOnlyDictionary<string, long>> LoadAsync(string ns)
31:     {
32:         if (_cache.TryGetValue(ns, out var cached)) return cached;
33: 
34:         var map = new Dictionary<string, long>();
35:         try
36:         {
37:             var json = await _js.InvokeAsync<string?>("storageGet", StorageKey(ns));
38:             if (!string.IsNullOrEmpty(json))
39:             {
40:                 var parsed = JsonSerializer.Deserialize(
41:                     json,
42:                     OmniJsonSerializerContext.Default.DictionaryStringInt64);
43:                 if (parsed is not null) map = parsed;
44:             }
45:         }
46:         catch { /* prerender / no storage / bad json — start empty */ }
47: 
48:         _cache[ns] = map;
49:         _counter[ns] = map.Count == 0 ? 0 : map.Values.Max();
50:         return map;
```

**Correção recomendada e aceite:** Versionar operações por namespace ou serializá-las, invalidar loads em Clear, e coordenar também Record/Load. Definir limites de namespaces/entradas e contrato de snapshot. Testar leitura atrasada após Clear e writes fora de ordem. Não caracterizar um Dictionary scoped, por si só, como vazamento de memória.

### F10 — P2 — Regras de plural não cobrem corretamente pt-BR e francês

**Confirmado por execução e comparação com CLDR.** GetCategory retorna Other para pt-BR/0, pt-BR/1.5 e fr/1.5, casos One nas regras cardinais consultadas. O código reduz a cultura a TwoLetterISOLanguageName e usa um fallback singular=1, portanto também não representa adequadamente a distinção pt/pt-PT. Os testes demonstram os três primeiros casos; não pretendem certificar todos os idiomas.

Evidência: [src/Omni.Localization/OmniLocalizer.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Localization/OmniLocalizer.cs:291>).

```text
291: public static class OmniPluralRules
292: {
293:     /// <summary>Returns the default plural category for a culture and count.</summary>
294:     public static OmniPluralCategory GetCategory(CultureInfo culture, decimal count)
295:     {
296:         string language = culture.TwoLetterISOLanguageName;
297:         decimal absolute = Math.Abs(count);
298:         bool integer = decimal.Truncate(absolute) == absolute;
299:         long value = integer && absolute <= long.MaxValue ? (long)absolute : -1;
300:         long mod10 = value < 0 ? -1 : value % 10;
301:         long mod100 = value < 0 ? -1 : value % 100;
302: 
303:         return language switch
304:         {
305:             "ar" when value == 0 => OmniPluralCategory.Zero,
306:             "ar" when value == 1 => OmniPluralCategory.One,
307:             "ar" when value == 2 => OmniPluralCategory.Two,
308:             "ar" when mod100 is >= 3 and <= 10 => OmniPluralCategory.Few,
309:             "ar" when mod100 is >= 11 and <= 99 => OmniPluralCategory.Many,
310:             "ru" or "uk" or "be" when mod10 == 1 && mod100 != 11 => OmniPluralCategory.One,
311:             "ru" or "uk" or "be" when mod10 is >= 2 and <= 4 && mod100 is not (>= 12 and <= 14) => OmniPluralCategory.Few,
312:             "ru" or "uk" or "be" when integer => OmniPluralCategory.Many,
313:             "pl" when value == 1 => OmniPluralCategory.One,
314:             "pl" when mod10 is >= 2 and <= 4 && mod100 is not (>= 12 and <= 14) => OmniPluralCategory.Few,
315:             "pl" when integer => OmniPluralCategory.Many,
316:             "cs" or "sk" when value == 1 => OmniPluralCategory.One,
317:             "cs" or "sk" when value is >= 2 and <= 4 => OmniPluralCategory.Few,
318:             "sl" when mod100 == 1 => OmniPluralCategory.One,
319:             "sl" when mod100 == 2 => OmniPluralCategory.Two,
320:             "sl" when mod100 is 3 or 4 => OmniPluralCategory.Few,
321:             "fr" when absolute is 0 or 1 => OmniPluralCategory.One,
322:             _ when absolute == 1 => OmniPluralCategory.One,
323:             _ => OmniPluralCategory.Other
324:         };
325:     }
```

**Correção recomendada e aceite:** Gerar regras a partir de uma versão declarada do CLDR ou adotar uma implementação testada. Tratar cultura regional e operandos decimais, não apenas número absoluto. Criar uma matriz de testes derivada dos exemplos oficiais, incluindo pt-BR, pt-PT, fr, ar e idiomas eslavos. [Regras oficiais do CLDR](https://unicode.org/cldr/charts/49/supplemental/language_plural_rules.html).

### F11 — P2 — Fallback de tradução reaproveita a categoria de plural da cultura errada

**Confirmado com catálogo inglês e requisição francesa.** O plural de zero em francês é selecionado como One e a mesma categoria é enviada ao catálogo inglês de fallback. O resultado é `one item` para zero. A forma textual deve ser escolhida pelas regras da cultura que fornece a mensagem; a cultura de formatação de números pode continuar sendo uma escolha separada.

Evidência: [src/Omni.Localization/OmniLocalizer.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Localization/OmniLocalizer.cs:92>).

```text
92:     public string Plural(string key, decimal count, CultureInfo? culture = null, params object?[] arguments)
93:     {
94:         ArgumentException.ThrowIfNullOrWhiteSpace(key);
95:         CultureInfo requestedCulture = culture ?? CultureInfo.CurrentUICulture;
96:         OmniPluralCategory category = GetPluralCategory(requestedCulture, count);
97: 
98:         bool found = TryResolveRequestedChain(
99:             key, requestedCulture, count, category, out string format, out _);
100:         if (!found)
101:         {
102:             found = TryResolveDefaultChain(
103:                 key, requestedCulture, count, category, out format, out _);
104:             if (found)
105:                 ReportMissing(string.Concat(key, ".", category.ToString()), requestedCulture);
106:         }
107: 
108:         if (!found)
109:             found = TryInheritedResources(key, requestedCulture, count, category, out format, out _);
110: 
```

**Correção recomendada e aceite:** Recalcular a categoria para cada cultura candidata/resolvida, inclusive recursos herdados, preservando Count no request. Testar fallback fr→en para zero, culturas pais e custom IOmniPluralRule. Evitar corrigir somente o provider de catálogo, deixando o resolver e os adaptadores com semânticas diferentes.

Evidência: [src/Omni.Localization/OmniLocalizer.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Localization/OmniLocalizer.cs:176>).

```text
176:         out CultureInfo resolvedCulture)
177:     {
178:         for (CultureInfo? candidate = start;
179:              candidate is not null && candidate != CultureInfo.InvariantCulture;
180:              candidate = candidate.Parent)
181:         {
182:             if (stopBefore is not null && ContainsCulture(stopBefore, candidate))
183:                 break;
184: 
185:             var request = new OmniTranslationRequest(key, candidate, count, category);
186:             foreach (IOmniTranslationProvider<TResource> provider in _providers)
187:             {
188:                 if (provider.TryGetTranslation(in request, out translation) &&
189:                     !string.IsNullOrEmpty(translation))
190:                 {
```

### F12 — P2 — Exportação CSV preserva fórmulas em campos textuais

**Confirmado na serialização; execução em Excel/LibreOffice não verificada.** WriteCsvCell escreve `=1+1` literalmente. O código resolve aspas, vírgulas e quebras de linha, mas não tem política contra interpretação de texto como fórmula. Isso é um risco quando dados não confiáveis são exportados para planilhas. Uma célula CSV sintaticamente válida pode continuar perigosa nesse uso.

Evidência: [src/Omni.Blazor/Components/Data/OmniDataGrid.razor.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/OmniDataGrid.razor.cs:894>).

```text
894:     private static void WriteCsvCell(TextWriter writer, string value)
895:     {
896:         var span = value.AsSpan();
897:         if (span.IndexOfAny(",\"\r\n".AsSpan()) < 0)
898:         {
899:             writer.Write(span);
900:             return;
901:         }
```

**Correção recomendada e aceite:** Adicionar política explícita para exportação destinada a planilhas, com tratamento de campos textuais que iniciam fórmulas/controles. Preservar valores numéricos tipados legítimos e oferecer exportação fiel quando deliberadamente requerida. Testar títulos de colunas e valores; validar comportamento nos aplicativos suportados. [Orientação da OWASP sobre CSV Injection](https://owasp.org/www-community/attacks/CSV_Injection).

### F13 — P2 — Mensagem de upload escapa da localização e o gate não a detecta

**Confirmado por leitura do código; o gate passou nesta execução.** A mensagem de tamanho excedido está em português dentro de @code e não possui chave/override em OmniTexts. O script de literais remove o trecho a partir de @code antes de procurar textos. Assim, a aprovação do gate não comprova localização completa da UI.

Evidência: [src/Omni.Blazor/Components/Inputs/OmniFileUpload.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Inputs/OmniFileUpload.razor:129>).

```text
129:         {
130:             if (MaxFileSize > 0 && file.Size > MaxFileSize)
131:             {
132:                 _error = $"\"{file.Name}\" ({FormatSize(file.Size)}) ultrapassa o limite de {FormatSize(MaxFileSize)}.";
133:                 continue;
134:             }
```

**Correção recomendada e aceite:** Mover o texto para OmniTexts, gerar recursos e testar o erro em en-US e cultura encapsulada por OmniCultureScope. Expandir a análise para strings de UI construídas em C# sem transformar mensagens técnicas internas em traduções obrigatórias. Preferir análise semântica e testes de estados de erro, evitando um regex indiscriminado para toda string.

Evidência: [scripts/check_localization_literals.py](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/scripts/check_localization_literals.py:26>).

```text
26: def main() -> int:
27:     findings: list[str] = []
28:     for path in sorted(COMPONENTS.rglob("*.razor")):
29:         source = path.read_text(encoding="utf-8")
30:         clean = HTML_COMMENT.sub("", RAZOR_COMMENT.sub("", source))
31:         for code_marker in ("@code", "@functions"):
32:             clean = clean.split(code_marker, 1)[0]
33: 
34:         for match in VISIBLE_TEXT.finditer(clean):
```

## 4. Riscos e melhorias estruturais

Os itens desta seção são recomendações de engenharia ou riscos identificados pela estrutura. Não foram demonstrados como incidentes de produção.

### 4.1 Concentrar o hardening nas superfícies complexas

Há diferença entre a robustez de recursos recentes, como hierarquia/providers, e partes mais antigas, como editor e upload. Aplicar o padrão já existente ao restante tende a ter mais retorno do que criar novas abstrações paralelas.

Refatorar por comportamento: motor de filtragem/agrupamento, estado de seleção, serialização, coordenação assíncrona e interação JS. Evitar uma migração horizontal de todos os arquivos em um único PR. Os seguintes tamanhos indicam pontos de manutenção; tamanho sozinho não é um bug ou uma medida de complexidade ciclomática.

| Arquivo | Linhas | Direção recomendada |
|---|---:|---|
| [src/Omni.Blazor/Themes/_components.scss](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Themes/_components.scss>) | 12385 | Partials SCSS por feature, mantendo um bundle público |
| [src/Omni.Blazor/Components/Data/OmniDataGrid.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/OmniDataGrid.razor>) | 2550 | Extrair responsabilidades testáveis e manter contrato público |
| [src/Omni.Blazor/Components/Forms/OmniDataForm.razor.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Forms/OmniDataForm.razor.cs>) | 1668 | Extrair responsabilidades testáveis e manter contrato público |
| [src/Omni.Blazor/Components/Data/OmniDataGridForm.razor.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/OmniDataGridForm.razor.cs>) | 1596 | Extrair responsabilidades testáveis e manter contrato público |
| [src/Omni.Blazor/Components/Data/Gantt/OmniGantt.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/Gantt/OmniGantt.razor>) | 1109 | Extrair responsabilidades testáveis e manter contrato público |
| [src/Omni.Blazor/Components/Display/OmniChart.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Display/OmniChart.razor>) | 1058 | Extrair responsabilidades testáveis e manter contrato público |

Respeitar uma classe por arquivo em mudanças novas e separar gradualmente arquivos como `OmniJsModule.cs`, `SchedulerModels.cs` e schemas que agregam muitos tipos. DTOs de evento e de apresentação não precisam virar entidades de domínio ricas: esta biblioteca é uma camada de UI, e regras transacionais pertencem ao domínio do consumidor. Usar feature-first para aproximar estado, modelos privados, testes e interop de cada feature, mantendo namespace público estável quando possível.

### 4.2 Limites e custo de processamento

| Área | Evidência | Risco / evolução proposta |
|---|---|---|
| Grid remoto sem paginação | `OmniDataGrid.razor:1120` usa `int.MaxValue` quando EffectivePaging=false | O opt-out da paginação pode solicitar volume irrestrito; definir limite explícito, provider virtualizado ou confirmação de contrato. Não afirmar que o modo paginado faz isso. |
| Pivot | `OmniPivotGrid.razor:374` em diante aloca células por R×C×V | Alta cardinalidade pode explodir memória mesmo com poucas medidas. Expor limites de células/dimensões e alternativa de agregação remota; medir antes de escolher estruturas esparsas. |
| IA | `OmniChatClient.cs:134` concatena Content a cada fragmento | O throttle reduz renders, mas não remove cópias sucessivas de strings. Medir streaming de respostas longas; acumular e publicar snapshots por intervalo se o benefício for comprovado. |
| Histórico da IA | `OmniChatOptions.cs:15` e `OmniChatClient.cs:210` | MaxHistory limita o que vai ao modelo, não a retenção de Turns. Definir limites independentes de histórico visível, tamanho de mensagem e resposta. |
| Agregados do grid | `OmniDataGrid.razor:1773` em diante | Refiltragem/materialização por coluna de agregado merece benchmark com múltiplos agregados e grupos. Não introduzir cache sem invalidar por dados, filtros, cultura e schema. |

O projeto já possui BenchmarkDotNet e testes de orçamento de alocação. A evolução deve ampliar os cenários representativos, não criar outra infraestrutura equivalente. Recomendo medir heap retido após desmontagem, custo por atualização de provider, tempo de primeira interação, tamanho comprimido de assets e latência de teclado em Server com atraso de rede. Sem essas medidas, não há base para alegar vazamento, ganho percentual ou gargalo universal.

Evidência: [src/Omni.Blazor/Components/Data/OmniDataGrid.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/OmniDataGrid.razor:1117>).

```text
1117: 
1118:         var skip = EffectivePaging ? _page * PageSize : 0;
1119:         var top  = EffectivePaging ? PageSize        : int.MaxValue;
1120: 
1121:         var state = new GridState<TItem>(
1122:             Skip: skip,
1123:             Top: top,
1124:             Search: string.IsNullOrWhiteSpace(_search) ? null : _search!.Trim(),
```

Evidência: [src/Omni.Blazor/Components/Data/Pivot/OmniPivotGrid.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/Pivot/OmniPivotGrid.razor:366>).

```text
366:         var R = rowLeaves.Count;
367: 
368:         // Map each data item to its column-leaf index (the frontier leaves
369:         // partition the data). Reference identity keys — works for class items.
370:         var itemCol = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
371:         for (int ci = 0; ci < C; ci++)
372:             foreach (var it in _visibleColLeaves[ci].Items)
373:                 if (it is not null) itemCol[it] = ci;
374: 
375:         var cell = new Acc[R][][];
376:         var rowTotal = new Acc[R][];
377:         for (int ri = 0; ri < R; ri++)
378:         {
379:             cell[ri] = new Acc[C][];
380:             for (int ci = 0; ci < C; ci++) { cell[ri][ci] = new Acc[V]; for (int vi = 0; vi < V; vi++) cell[ri][ci][vi] = new Acc(); }
381:             rowTotal[ri] = new Acc[V];
382:             for (int vi = 0; vi < V; vi++) rowTotal[ri][vi] = new Acc();
383:         }
```

Evidência: [test/Omni.Blazor.Tests/Performance/AllocationBudgetTests.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/test/Omni.Blazor.Tests/Performance/AllocationBudgetTests.cs:5>).

```text
5: /// Allocation budgets for the hot paths measured by
6: /// <c>benchmarks/Omni.Blazor.Benchmarks</c>. BenchmarkDotNet produces the evidence
7: /// but takes minutes, so it cannot gate a push; these assertions run with the normal
8: /// suite and fail when a change makes a hot path allocate materially more.
9: ///
10: /// Each budget is the measured figure (recorded in the benchmarks README) rounded up
11: /// with generous headroom — they exist to catch a regression in kind, such as a LINQ
12: /// chain or a closure appearing in a render-loop path, not to police a few bytes.
13: /// Raising one is a legitimate outcome; doing it silently is not. Re-run the
14: /// benchmark, confirm the new cost is understood and intended, and update the
15: /// README's table in the same commit.
```

### 4.3 Estado, callbacks e interop

Padronizar o contrato de operações: cancelamento, resultado obsoleto, indisponibilidade, falha, retry e descarte. `ItemsProviderCoordinator` e `HierarchyState` já são referências locais. A migração deve respeitar particularidades de cada componente; um resolver global de identificadores JS contrariaria a estrutura por capacidade.

No JavaScript, o gate C# não garante observação de Promises, remoção de listeners ou encerramento de gestos. Criar testes próprios dos módulos com falhas assíncronas, `pointercancel`, remoção do nó durante resize, reconexão e repetição de create/destroy. A revisão do editor revelou uma falha concreta; nos outros gestos a recomendação permanece uma extensão de cobertura, não um vazamento comprovado.

Documentar que IReadOnlyList/IReadOnlyDictionary não tornam seus elementos imutáveis. Em serviços públicos, definir se o retorno é snapshot ou visão viva, quais operações o invalidam e quem pode alterá-lo.

### 4.4 Acessibilidade, temas e uso em dispositivos

O SCSS usa propriedades lógicas, possui tratamentos RTL e respeita prefers-reduced-motion em vários componentes. Há testes Axe em grids/forms e na landing. Portanto, seria incorreto dizer que o projeto não tem acessibilidade ou RTL.

As próximas verificações devem cobrir teclado e foco em conteúdo interativo aninhado, componentes complexos em 320px/zoom, nomes acessíveis de editor/upload, leitores de tela, forced-colors, touch e alto contraste. A busca nos temas não encontrou media query de forced-colors/prefers-contrast; isso indica uma lacuna de tratamento explícito, não uma falha visual já medida. A fixture atual usa viewport 1280×900, pt-BR e reduced motion; ampliar a matriz sem multiplicar indiscriminadamente toda a suíte.

Para gráficos, `role=img` e aria-label já existem. Recomendo uma descrição dos dados e uma tabela acessível alternativa, com interação por teclado equivalente a tooltips, antes de aumentar muito o catálogo de tipos de gráfico. Contraste real de cada acento em claro/escuro não foi medido nesta análise.

Evidência: [src/Omni.Blazor/Components/Display/OmniChart.razor](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Display/OmniChart.razor:24>).

```text
24:     @if (LegendPosition is ChartLegendPosition.Top && _series.Count > 0) { @LegendFragment }
25: 
26:     @* @ref no SVG (não no wrapper) — wrapper inclui legenda, então tamanho
27:        do wrapper ≠ tamanho do SVG. ResizeObserver no SVG mede o que importa. *@
28:     <svg @ref="_hostEl" class="omni-chart-svg" viewBox="@ViewBox" preserveAspectRatio="none" role="img" aria-label="@(AriaLabel ?? Title ?? Texts.Chart)">
29:         @if (_isPie && _series.Count > 0)
30:         {
31:             @foreach (var slice in PieSlices())
32:             {
33:                 <path d="@slice.Path" fill="@slice.Color"
34:                       stroke="var(--omni-bg-elev)" stroke-width="1.5">
35:                     <title>@slice.Label</title>
36:                 </path>
```

Evidência: [test/Omni.Blazor.BrowserTests/BrowserFixture.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/test/Omni.Blazor.BrowserTests/BrowserFixture.cs:131>).

```text
131:         context.SetDefaultTimeout(15_000);
132:         await context.AddInitScriptAsync(NavigationFocusRecorder);
133:         return context;
134:     }
135: 
136:     /// <summary>
137:     /// Records that the framework's post-navigation focus has happened.
138:     ///
139:     /// Routes.razor carries the template's &lt;FocusOnNavigate Selector="h1" /&gt;, which
140:     /// moves focus to the page heading — and it runs on the interactive render, which is
141:     /// later than every readiness signal a test can see: the DOM is complete, the data is
142:     /// right and aria-busy has already cleared. Anything focused before that point loses
143:     /// focus to the heading without warning, and a key pressed on it is delivered to the
144:     /// heading instead. Runs as an init script so the listener is installed before any
145:     /// page script, and re-runs on each navigation so the flag tracks the current page.
```

### 4.5 Datas, calendário e internacionalização

O Scheduler representa início/fim por DateTime. Isso pode ser correto para coordenadas de calendário local; não justifica uma troca mecânica de todo DateTime por UTC. Falta uma política explícita de fuso do usuário/recurso e conversão de instantes para a agenda quando o produto requer calendários entre regiões. Para timestamps, como mensagens de chat, preferir DateTimeOffset.UtcNow ou TimeProvider; para dias e horários civis, considerar DateOnly/TimeOnly.

Planejar recorrência, exceções e horários ambíguos/inexistentes como um contrato próprio, com timezone e exemplos de horário de verão. Corrigir primeiro as regras/fallbacks de plural e os textos de erro; expandir idiomas sem essa base apenas aumenta as combinações incorretas.

Evidência: [src/Omni.Blazor/Models/SchedulerModels.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Models/SchedulerModels.cs:10>).

```text
10: public class OmniAppointmentData
11: {
12:     /// <summary>Appointment start (inclusive).</summary>
13:     public DateTime Start { get; set; }
14: 
15:     /// <summary>Appointment end (exclusive).</summary>
16:     public DateTime End { get; set; }
17: 
18:     /// <summary>Display text projected by the consumer schema or selector.</summary>
```

Evidência: [src/Omni.Blazor/Components/Data/Chat/ChatModels.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Components/Data/Chat/ChatModels.cs:7>).

```text
7: public class OmniChatMessage
8: {
9:     public string Id { get; set; } = Guid.NewGuid().ToString();
10:     public string Content { get; set; } = string.Empty;
11:     public string UserId { get; set; } = string.Empty;
12:     public DateTime Timestamp { get; set; } = DateTime.Now;
13: 
14:     /// <summary>When true, shows a streaming "…" affordance instead of rendering markdown.</summary>
```

## 5. Qualidade, CI, distribuição e documentação

### 5.1 A suíte é ampla, mas a profundidade é desigual

Os testes de upload atuais afirmam explicitamente que o comportamento de upload não é coberto; os testes do editor usam JS Loose. Isso explica por que os gates verdes coexistem com as reproduções desta auditoria. A paridade componente↔teste↔showcase é necessária, mas não substitui cenários de erro e interação real.

Recomendo uma matriz por feature com: render básico; mudanças de parâmetros; binding; ações com teclado; cancelamento; falha do provider; erro no callback; descarte em andamento; cultura; contexto de formulário; Server/WASM; e operação dentro de overlay. Exigir os cenários aplicáveis ao componente, não todos para um separador visual.

Evidência: [test/Omni.Blazor.Tests/Components/Inputs/OmniFileUploadTests.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/test/Omni.Blazor.Tests/Components/Inputs/OmniFileUploadTests.cs:6>).

```text
6: /// <summary>
7: /// Behavioural contract for <see cref="OmniFileUpload"/>: dropzone + InputFile
8: /// rendering, label/hint, and the cross-cutting splat. Actual file upload
9: /// behavior goes through Blazor's InputFile + JS, not covered by unit tests.
10: /// </summary>
```

Evidência: [test/Omni.Blazor.Tests/Components/Data/OmniHtmlEditorTests.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/test/Omni.Blazor.Tests/Components/Data/OmniHtmlEditorTests.cs:8>).

```text
8: /// <summary>
9: /// Behavioural contract for <see cref="OmniHtmlEditor"/>: structure (toolbar +
10: /// contenteditable), default vs custom toolbar, disabled state, the command
11: /// state → button highlight, and the content-change → Value/Input commit paths.
12: /// JS interop runs in bUnit Loose mode (no-op), so command execution is checked
13: /// at the C# boundary.
14: /// </summary>
15: public class OmniHtmlEditorTests : TestContextBase
```

### 5.2 Aprimorar os gates existentes

- O gate de cobertura da CI exige 80% de linhas para Blazor, AI, ManifestGen e MCP. Os pacotes de localização não estão na lista de assemblies desse gate, embora possuam testes executados. Acrescentar limites por assembly e revisar branch coverage em algoritmos críticos. Não usar quantidade de testes como substituto de cobertura.
- `check_coverage.py` escolhe um relatório por assembly pelo maior número absoluto de linhas cobertas; não faz união por arquivo/linha. Documentar essa escolha ou agregar corretamente antes de expandir a coleta para suítes complementares.
- O gate de localização não analisa @code/C#. F13 demonstra o falso negativo. O gate assíncrono também precisa de complemento para Promises e lifetime de DOM.
- Manter browser rápido nos dois hosts e rota publicada em job próprio. O YAML já separa o sweep de rotas do job comum; preservar essa separação. Acrescentar Firefox/WebKit de forma seletiva e testes de reconexão de circuito.
- Guardar TRX, traces e screenshots de falhas com retenção explícita e revisão de dados sensíveis. Para fuzzing, usar corpus reproduzível e orçamento limitado de execução.

Evidência: [.github/workflows/ci.yml](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/.github/workflows/ci.yml:82>).

```text
82: 
83:       - name: Coverage gate (>= 80% line)
84:         if: matrix.os == 'ubuntu-latest'
85:         run: python3 scripts/check_coverage.py 80 coverage Omni.Blazor Omni.Blazor.Ai Omni.Blazor.ManifestGen Omni.Blazor.Mcp
86: 
87:       - name: Templates have no copy-paste drift
88:         if: matrix.os == 'ubuntu-latest'
```

Evidência: [scripts/check_coverage.py](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/scripts/check_coverage.py:27>).

```text
27:         print(f"::error::no coverage.cobertura.xml found under '{cov_dir}'")
28:         return 1
29: 
30:     best: dict[str, tuple[int, int]] = {}  # assembly -> (covered, total)
31:     for path in files:
32:         root = ET.parse(path).getroot()
33:         for pkg in root.iter("package"):
34:             name = pkg.get("name")
35:             if name not in targets:
36:                 continue
37:             lines = pkg.findall(".//line")
38:             total = len(lines)
39:             covered = sum(1 for ln in lines if int(ln.get("hits", "0")) > 0)
40:             if name not in best or covered > best[name][0]:
41:                 best[name] = (covered, total)
42: 
```

### 5.3 Preparar a estabilidade de API e de pacote

O projeto usa MinVer, Package Validation, metadados de SourceLink, analyzers AOT e ações pinadas por SHA. A release contém etapas de build/teste/pack e publicação com OIDC. Esses são investimentos existentes, não pendências a recriar.

A biblioteca principal mantém Package Validation sem baseline histórica, deliberadamente antes de v1. Antes de declarar estabilidade, definir a baseline de API e uma política de breaking changes que inclua parâmetros/eventos, schemas, JSON persistido, tokens CSS e comportamento de teclado. Publicar guias de migração e testes de consumidor com a versão anterior. Evitar renomear APIs em massa apenas por estética.

O estado persistido do grid já tem Version=1 e o storage rejeita versões diferentes. A evolução recomendada é adicionar migração e identidade estável do schema/colunas quando necessário, não criar versionamento do zero. Se o consumidor trocar conta/tenant, a chave de persistência deve refletir esse contexto ou ser limpa pelo consumidor.

A consulta de vulnerabilidades desta auditoria retornou vazia. Continuar a manutenção de dependências, mas não recomendar majors só para alinhar números: atualizações precisam de compatibilidade, testes de browser, AOT e smoke de pacote. Uma matriz de versões .NET/Sass/Playwright e a correspondência MCP↔NuGet reduz diagnóstico de incompatibilidades.

Evidência: [src/Omni.Blazor/Omni.Blazor.csproj](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Omni.Blazor.csproj:26>).

```text
26:     <EnablePackageValidation>true</EnablePackageValidation>
27:     <!-- The pre-v1 localization contracts moved to AndersonN.Omni.Localization.
28:          Keep current-package validation enabled, but establish a new compatibility
29:          baseline only after the v1 API is frozen. -->
30:     <!-- Native AOT is a package contract, not a consumer opt-in guess. This
31:          enables trim, single-file and AOT analyzers for every library build. -->
32:     <IsAotCompatible>true</IsAotCompatible>
33:     <TrimmerSingleWarn>false</TrimmerSingleWarn>
34:     <!-- Razor currently emits IL2111 for DynamicComponent parameter assignment
35:          even when every Type value is correctly annotated. Native AOT publish
36:          smoke tests cover the actual closed component graph. -->
37:     <NoWarn>$(NoWarn);IL2111</NoWarn>
```

Evidência: [src/Omni.Blazor/Services/DataGridStateStorageService.cs](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/src/Omni.Blazor/Services/DataGridStateStorageService.cs:23>).

```text
23:         {
24:             string? json = await _js.InvokeAsync<string?>(
25:                 "storageGet",
26:                 cancellationToken,
27:                 Prefix + key);
28:             DataGridViewState? state = string.IsNullOrWhiteSpace(json)
29:                 ? null
30:                 : JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.DataGridViewState);
31:             return state?.Version == DataGridViewState.CurrentVersion ? state : null;
32:         }
```

### 5.4 Roadmap e exemplos precisam refletir o código atual

O cabeçalho do ROADMAP ainda informa 19/08/2026, v0.9.0 e 209 componentes. O manifesto regenerado tem 210; o próprio roadmap tem itens já concluídos na tabela mas descritos como próximos saltos no texto inicial. Não foi consultada a última versão publicada para substituir esse cabeçalho; atualizar números/versionamento a partir da fonte correta em cada revisão.

Recomendo separar estado atual, decisões de arquitetura e backlog futuro; cada item deve possuir evidência, aceite e links para testes/showcase. Remover duplicação de status em prosa antiga e evitar chamar a contagem de componentes de medida de maturidade.

Os templates já incluem Settings, Profile, AuditLog, Pricing e páginas de autenticação. Evoluir Settings existente e compor fluxos SaaS reais: onboarding validado, notificações persistentes, detalhe CRUD com histórico, e estados de erro/retry. Billing operacional com backend continua responsabilidade da aplicação; um template de Pricing não equivale a cobrança integrada.

Evidência: [ROADMAP.md](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/ROADMAP.md:1>).

```text
1: # Roadmap — Omni.Blazor
2: 
3: > Estado em **2026-08-19** · versão publicada **v0.9.0** (`AndersonN.Omni.Blazor`, `.Ai`, `.Mcp`, `.Localization`, `.Localization.Json`, `.Localization.Po`)
4: > 209 componentes catalogados · **2.514 testes passando** (1 ignorado, 0 falhas — suíte completa: lib, AI/MCP/gerador, localização, browser) · pacotes com validação de compatibilidade e warnings como erro
5: >
6: > *(Cobertura por projeto — %, não só contagem — não foi remedida nesta revisão; a última leitura confiável dessa métrica é a da auditoria 2026-07-31 abaixo, tratar como desatualizada.)*
7: 
8: Consolida três fontes: a **auditoria de hardening** (2026-07-01, 7 PRs), a **análise de biblioteca + templates** (2026-07-28) e as **pendências de roadmaps anteriores** (gaps de componentes/telas, AI-Ready).
9: 
10: **Leitura do momento.** As três travas da análise anterior — Quick-start, templates
11: consumíveis e seam de i18n — foram endereçadas. A auditoria de 2026-07-31 elevou
12: também o piso de engenharia: catálogo completo, SDK estável, validação assíncrona
13: latest-wins, descarte cancelável, snapshots seguros e gates de vulnerabilidade e
14: sync-over-async. O P0 de providers e distribuição também foi concluído: fontes remotas
15: canceláveis, export CSV limitado/streaming e smoke tests dos pacotes reais. O próximo
16: salto de maturidade depende de **testes reais de browser e acessibilidade**,
17: **benchmarks com orçamento de alocação** e **migração gradual do JS global para módulos tipados**.
18: 
19: ## Marco de engenharia — auditoria 2026-07-31
```

## 6. Evoluções recomendadas dos componentes existentes

As propostas abaixo são recomendações de produto/engenharia fundamentadas no catálogo e nas implementações lidas, não requisitos aprovados para implementação.

| Prioridade | Evolução | Base existente / motivação | Aceite sugerido |
|---|---|---|---|
| P1 | Editor seguro e estado previsível | HtmlEditor, Markdown; F01–F04/F08 | Corpus de HTML/Unicode, digitação sem perda, modos reativos, descarte sem callbacks |
| P1 | Upload com contrato de seleção e falhas | FileUpload e DataImport; F06/F13 | Limite acumulado, rejeição amigável, cancelamento, handles válidos entre seleções |
| P1 | Callbacks que não corrompem estado | OmniChatClient e serviços; F05/F09 | Novo envio após falha, Clear definitivo, gates liberados |
| P2 | Edição por teclado no grid | DataGrid, EntityPicker, DataGridForm | Input interno funcional; modo linha/célula explícito; foco estável após mutation |
| P2 | Feedback consistente de providers | AutoComplete/Select/TreeGrid/FileManager já têm partes do contrato | Loading/error/retry/cancelled/empty diferenciados, erro amigável e diagnóstico técnico separado |
| P2 | Persistência de views com migração | DataGridViewState já versionado | Compatibilidade, colunas removidas, versões desconhecidas, reset e chaves de contexto |
| P2 | Pivot com limites e agregação remota | Matriz R×C×V local | Recusar alta cardinalidade antes de alocar; provider de agregados e drill-down controlado |
| P2 | Agenda com recorrência e timezone | Scheduler e suas múltiplas views | Ocorrências/exceções, edição de uma ocorrência ou série, DST e range loading cancelável |
| P2 | Acessibilidade de gráficos e dados | OmniChart com SVG/aria-label | Dados alternativos acessíveis e navegação de pontos sem mouse |
| P2 | Transferências com progresso real | FileUpload/FileManager/DataImport | Progresso, cancelamento e retry ligados ao provider, sem percentual fictício |
| P2 | IA com limites e diagnóstico | ChatClient, StreamingText, Citation | Limites de conteúdo/retenção, cancelamento visível, evento de erro seguro e snapshots estáveis |
| P3 | Designer com persistência/versionamento de documento | WorkflowDesigner já tem undo/redo e validação | Carregar/salvar schema versionado, validação externa e diffs; execução de workflows fora da RCL |
| P3 | Maturidade de UI nos templates | Templates existentes de auth/admin/shell | Exemplo copiável e executável, labels, permissões e erros, documentação da integração backend |

Para IA, ferramentas e mensagens multimodais podem ser expostas por contratos tipados e slots, quando houver demanda real. Não exibir ou exigir cadeia de raciocínio privada do provedor; a UI de progresso deve mostrar etapas operacionais e resultados de ferramentas apropriados. A presença de `OmniThinkingBlock` não significa que todos os provedores ofereçam esse conteúdo ou devam oferecê-lo.

## 7. Novos componentes recomendados

Os nomes a seguir **não existem no manifesto atual**; foram confrontados com os 210 registros. Isso não significa ausência total de primitivas para compô-los: a recomendação é justamente reutilizar as bases existentes. São nomes propostos, sujeitos à convenção pública do projeto.

| Ordem | Componente proposto | Problema resolvido | Escopo inicial e dependências | Esforço relativo |
|---|---|---|---|---|
| 1 | OmniConnectionStatus | Usuário precisa distinguir perda de rede, API indisponível e circuito em reconexão | Estado tipado por provider, banner discreto, ações de tentar novamente e indicação de trabalho pendente; usar Alert/StatusBadge. Não inferir disponibilidade do backend somente por navigator.onLine. | M |
| 2 | OmniNotificationCenter | Toast transitório não serve como caixa de notificações | Lista paginada, não lidas, marcar/lote, links seguros e cancelamento; aproveitar NotificationService/Popover/Drawer/List. Persistência e autorização do feed no consumidor. | M |
| 3 | OmniTransferQueue | Selecionar arquivos não gerencia transferências longas | Fila limitada, estado por arquivo, progresso real, cancelamento e retry; provider de transferência e integração com FileUpload/FileManager. Retomada depende de suporte do backend. | M/G |
| 4 | OmniRecurrenceEditor | Configurar agenda repetida e suas exceções com clareza | Diário/semanal/mensal, término, exceções e preview limitado; contrato de calendário/fuso deve preceder o componente. Integrar ao SchedulerForm. | M/G |
| 5 | OmniDiffViewer | Revisar alterações de texto e documentos antes de aplicar | Visão lado a lado/inline, linhas alteradas, conteúdo codificado, limite de tamanho; útil em auditoria, configuração e workflows. Merge automático fica fora da primeira versão. | M |
| 6 | OmniDocumentViewer | Visualizar documentos selecionados sem implementação ad hoc por consumidor | Contrato de provider, loading/erro/download/zoom; adaptadores opcionais para tipos de mídia, URLs seguras. Não embutir um motor PDF pesado na base sem medição. | G |
| 7 | OmniMentionInput | Compor texto com menções e entidades reconhecidas | Sugestões canceláveis, teclado/IME, IDs estáveis e representação estruturada; integrar Chat/PromptInput e provider de busca existente. | M/G |

M/G são estimativas relativas, sem compromisso de prazo. Segurança, API, acessibilidade, internacionalização, testes, showcase e documentação estão incluídos na avaliação; dependências externas ainda precisam ser escolhidas.

Não recomendo acrescentar apenas para aumentar o catálogo: outra implementação genérica de grid, wizard, tree, timeline, date-range picker, skeleton, assinatura, importação ou designer de workflow. Esses recursos já aparecem no manifesto. Um editor de planilhas completo, IDE no navegador, engine de workflow ou plataforma de cobrança só faria sentido como pacote/produto opcional com demanda e manutenção próprias.

Conferência automática dos nomes propostos: [artifacts/auditoria-2026-09-09/inventario.json](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/artifacts/auditoria-2026-09-09/inventario.json>). Catálogo existente: [llms.txt](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/llms.txt>) e [docs/components.json](<C:/Users/ander/source/repos/afernandes/Omni/Omni.Blazor/docs/components.json>).

## 8. Plano de execução recomendado

| Etapa | Entrega | Dependências | Critério de saída |
|---|---|---|---|
| A — Segurança e indisponibilidade | F01/F02/F05; incorporar reproduções como testes de regressão | Decisão de sanitizador e política de observadores | Payloads neutralizados, Unicode arbitrário não derruba render, gate de envio sempre liberado |
| B — Integridade de edição | F03/F04/F06/F07/F08 | A quando compartilhar editor/HTML | Sem perda de texto, limites corretos, controles internos recebem suas teclas, zero callback após destroy |
| C — Consistência de serviços e idiomas | F09/F10/F11/F12/F13 | Política CSV e versão CLDR | Clear resistente a reentrância, plural correto, exportação com política explícita, mensagens localizadas |
| D — Profundidade de qualidade | Casos browser e fuzzing, métricas por assembly, acessibilidade, atualização do roadmap | A–C para fechar os achados | Falhas novas reproduzidas viram gates; documentação corresponde ao catálogo; resultados arquivados |
| E — Escala e estabilidade | Limites de Pivot/grid/IA, baseline API, métricas de performance | Benchmark representativo e contrato 1.0 | Orçamentos verificáveis, migrações documentadas, consumo de pacote e AOT aprovados |
| F — Funcionalidades de maior retorno | ConnectionStatus, NotificationCenter/TransferQueue; depois agenda/diffs | Demanda dos consumidores e contratos dos providers | Feature completa, extensível, acessível, localizada, com testes e showcase |

Não há recomendação de reescrever a biblioteca. As correções podem ser incrementais e preservar o desenho central. Cada PR deve ter uma unidade funcional revisável, registrar o comportamento antes/depois e regenerar o manifesto quando houver alteração pública.

## 9. Como reproduzir e limites do diagnóstico

As reproduções usam um projeto separado sob `artifacts/auditoria-2026-09-09/repro`, com referência ao projeto de testes existente para reutilizar a infraestrutura bUnit. Ele não faz parte da solução nem da CI. A pasta artifacts é local/ignorada pelo Git; para incorporar regressões, mover casos selecionados para as suítes oficiais e inverter as asserções para exigir o comportamento corrigido.

```powershell
dotnet test artifacts/auditoria-2026-09-09/repro/Auditoria.csproj -c Release --logger "trx;LogFileName=reproducoes.trx" --results-directory artifacts/auditoria-2026-09-09
python artifacts/auditoria-2026-09-09/inventario.py
```

O teste de browser adicional usa módulos JS locais servidos por rotas interceptadas do Playwright, sem tráfego para serviços reais e sem dados de usuários. O payload apenas altera uma variável local. Esse isolamento permite demonstrar o mecanismo da sanitização e do teclado; não substitui os testes de integração do mesmo caso em aplicações consumidoras.

O resultado positivo de uma caracterização significa que o bug foi reproduzido. Os testes existentes continuam separados. O erro inicial de compilação do harness (`JSRuntimeInvocationDictionary` sem Clear) e os ajustes de foco/contenteditable foram corrigidos no harness, sem mudança na biblioteca; não foram tratados como bugs do produto.

Hipóteses que permanecem abertas: custo real da concatenação de streaming, pressão de memória do Pivot em datasets reais, lifetime de IBrowserFile entre seleções no browser, compatibilidade de CSS/gestos em WebViews e cancelamento de resize/drag no teardown. Nenhuma delas deve virar alegação de falha em produção ou vazamento sem reprodução e medição próprias.
