# Roadmap — Omni.Blazor

## Dezembro de 2026

O [roadmap da auditoria](docs/auditoria/19-roadmap.md) registra a primeira fase, integrada nos PRs #110 e #111. A [segunda fase](docs/auditoria/31-evolucao.md) reúne os lotes 7 a 18, os ensaios reproduzíveis e o trabalho em aberto. A [matriz de acessibilidade](docs/auditoria/32-acessibilidade.md) separa os resultados por rota e identifica as validações manuais necessárias. O catálogo continua com 216 componentes.

## Histórico de setembro

> Estado do código em **2026-09-09** · **216 componentes no catálogo** (215 no pacote principal e 1 no pacote de IA).
> Esta revisão não cria uma release. Versões de pacotes continuam derivadas das tags pelo MinVer.

A execução da auditoria acrescentou os componentes de conexão, notificações, transferências, recorrência, diff, documentos e menções; corrigiu os achados F01–F13 e ampliou os contratos de Pivot e workflows. O registro verificável está em [implementação da auditoria](docs/implementacao-auditoria-2026-09-09.md), com escopo, testes e limites de validação. As mudanças de comportamento estão no [guia de migração](docs/migracao-auditoria-2026-09-09.md).

Os marcos abaixo são históricos. Para o estado atual, use o manifesto gerado, o registro de implementação e as medições datadas em [benchmarks](benchmarks/README.md). Contagem de componentes e quantidade de testes não substituem cobertura, profundidade de cenários ou validação de produção.

A baseline de compatibilidade 1.0 permanece condicionada ao congelamento de API e à escolha de uma versão efetivamente publicada. Migrações futuras de documentos e views devem reconhecer explicitamente versões anteriores; versões desconhecidas continuam sendo rejeitadas. Autorização, persistência de notificações, materialização de séries e retomada de transferências pertencem aos providers das aplicações consumidoras.
## Marco de engenharia — auditoria 2026-07-31

| Área | Resultado |
|---|---|
| Estrutura | Componentes complexos podem usar `.razor` + `.razor.cs`; `.razor.css` fica reservado a estilos privados. O bundle global continua sendo a fonte de tokens e variantes. |
| Formulários | Validação assíncrona cancelável e latest-wins; submissão aguarda validações; stores sync/async não se apagam mutuamente; descarte remove eventos e cancela trabalho. |
| Concorrência | Chat de IA, DataGrid, Carousel, Chat e notificações tiveram corridas, callbacks temporizados e tarefas não observadas endurecidos. Eventos não são disparados dentro de locks. |
| Memória | Cache de reflexão usa chave fraca e não armazena consultas inválidas; serviços temporizados cancelam e liberam seus recursos; listas concorrentes são expostas por snapshots estáveis. |
| Catálogo | O gerador passou a descobrir todo `ComponentBase` público apoiado por fonte; tipos internos usam exclusão explícita. Catálogo, `llms*.txt` e MCP concordam em 198 componentes. |
| Toolchain | SDK 10 estável fixado, dependências atualizadas, Package Validation habilitado e CI com gates de vulnerabilidade e segurança assíncrona. |
| Performance | Evitou-se LINQ em caminhos quentes revisados e reduziram-se recomputações/cópias desnecessárias. `Span<T>`, `Memory<T>` e pooling só serão adotados quando benchmark comprovar benefício e o lifetime for seguro. |

**Referência Radzen.** O checkout usado na comparação possui 254 arquivos `.razor`,
190 code-behinds e nenhum `.razor.css`. A conclusão não é copiar a proporção, mas
adotar a separação onde há lifecycle, JS interop ou orquestração assíncrona. A
estratégia de um bundle temático central do Omni continua coerente; CSS isolado deve
ser exceção para detalhes semânticos privados, não para tokens ou overlays.

---

## 0. Concluído

| # | Item | PR |
|---|---|---|
| 1 | Quick-start e catálogo do README não compilavam (8 componentes fantasma + params errados) | [#28](https://github.com/afernandes/Omni.Blazor/pull/28) |
| 2 | `OmniDataGrid` formatava agregados com `pt-BR` cravado (bug de cultura) | [#28](https://github.com/afernandes/Omni.Blazor/pull/28) |
| 3 | Links mortos nos templates de Auth | [#28](https://github.com/afernandes/Omni.Blazor/pull/28) |
| 4 | Contagem de componentes divergente entre docs | [#28](https://github.com/afernandes/Omni.Blazor/pull/28) |
| 6 | Distribuição + descoberta do `Omni.Templates` (README-índice das 26 páginas + link no README raiz) | [#29](https://github.com/afernandes/Omni.Blazor/pull/29) |
| 7 | Drift do código copiável (16 classes inexistentes em 10 templates) + guarda na CI | [#29](https://github.com/afernandes/Omni.Blazor/pull/29) |
| 8 | App-shell real + `FullScreenPath` finalmente vivo | [#29](https://github.com/afernandes/Omni.Blazor/pull/29) |
| 5a | Seam de localização (`OmniTexts` + `AddOmniComponents(o => o.Texts = …)`) e as 17 strings que **não tinham override** | [#30](https://github.com/afernandes/Omni.Blazor/pull/30) |
| 25 | Catálogo completo de componentes públicos + exclusão explícita de implementações internas | auditoria 2026-07-31 |
| 26 | Hardening de validação assíncrona, submissão de formulário e descarte | auditoria 2026-07-31 |
| 27 | IDs DOM estáveis e respeito ao `id` fornecido pelo consumidor | auditoria 2026-07-31 |
| 28 | Gates de dependências vulneráveis e padrões async perigosos | auditoria 2026-07-31 |
| 29 | Cache de reflexão com eviction por chave fraca e serviços temporizados canceláveis | auditoria 2026-07-31 |
| 17 | `OmniTreeGrid`, `OmniGlobalSearch`, `OmniFileManager` e `OmniSignaturePad`, todos com testes e showcase | implementação 2026-07-31 |
| 36 | Motor hierárquico único para `OmniDataGrid` e `OmniTreeGrid`, com cancelamento, deduplicação, limites, proteção contra ciclos, descarte determinístico e API pública coerente | implementação 2026-07-31 |
| 37 | Providers paginados, canceláveis e latest-wins em `OmniDataGrid`, `OmniAutoComplete`, `OmniSelect` e `OmniMultiSelect` | P0 2026-07-31 |
| 38 | Exportação CSV do DataGrid por streaming, em lotes e com limite rígido; sem `int.MaxValue` nem materialização integral | P0 2026-07-31 |
| 39 | Smoke tests dos pacotes base/AI/MCP em consumidores Server/WASM limpos e release protegida pelos mesmos gates da CI | P0 2026-07-31 |
| 40 | Observer central para tarefas destacadas, gate contra descarte async e serialização versionada dos listeners globais do MenuBar | P0 2026-07-31 |

**Dois bugs de biblioteca descobertos no caminho** (afetavam todo consumidor, não estavam na análise original):

- **Utilitários CSS que não shipavam** — `.omni-mono`, `.omni-muted`, `.omni-soft`, `.omni-flex-1` existiam só no CSS do app de demo, mas **6 componentes da lib** as usam (`OmniCard`, `OmniTextBox`, `OmniQtyStepper`, `OmniStepper`, Alert/ConfirmDialog) → renderizavam sem estilo em qualquer app consumidor. Corrigido em #29.
- **Agregados do grid com cultura fixa** — rodapé em `pt-BR` ao lado de células em `CurrentCulture`. Corrigido em #28.

Artefatos novos que passam a valer como convenção: [`scripts/check_template_code.py`](scripts/check_template_code.py) (guarda de drift, na CI) e o catálogo do README **gerado** de `docs/components.json`.

---

## 1. Lista priorizada (pendente)

### P1 — Fundações

| # | Item | Área | Esforço |
|---|---|---|---|
| 5b | ~~Localização completa de defaults e strings internas~~ | Lib | ✅ |
| 30 | ~~Migrar interop complexo para módulos JS tipados/lazy e contratos descartáveis~~ | Lib | ✅ |
| 32 | ~~BenchmarkDotNet para DataGrid, Markdown, CSS builders e gerador, com budgets de alocação~~ | Performance | ✅ |

### P2 — Cobertura e consistência

| # | Item | Área | Esforço |
|---|---|---|---|
| 9 | Templates para os componentes-flagship (Kanban/Scheduler/Chat/Wizard/Tabs) | Templates | L |
| 10 | ~~Cobertura de showcase (~40 componentes sem página)~~ | Docs | ✅ |
| 11 | ~~Consistência de API pública (`Label`/`Content`→`Text`, `Open`/`IsOpen`/`Visible`, binding do Tabs)~~ | Lib | ✅ |
| 12 | ~~Contrato único de binding multi-valor~~ | Lib | ✅ |
| 13 | Acessibilidade sistêmica dos templates (`label for`, headings) | Templates | M |
| 24 | Limpar as 4 utilitárias duplicadas no `_demo.scss` | Demo | S |
| 33 | Testes Playwright de teclado, foco, overlays, descarte e reconexão | QA | L — **parcial**: infra existe (`test/Omni.Blazor.BrowserTests`, Playwright), mas cobre forms/grid/localização/rotas publicadas; teclado/foco/overlay/descarte/reconexão específicos ainda não |
| 34 | ~~Gate de paridade componente ↔ teste ↔ showcase, com allow-list explícita de subcomponentes~~ | CI/Docs | ✅ |

### P3 — Features que faltam

| # | Item | Área | Esforço |
|---|---|---|---|
| 15 | ~~Tipos de gráfico faltando (Stacked/Radar/Scatter/Gauge)~~ | Lib | ✅ |
| 16 | Telas SaaS faltando (Onboarding, Billing, Settings com abas, Search, Notificações, CRUD detalhe) | Templates | L |

### P4 — Deferidos (reavaliar antes de executar)

| # | Item | Motivo do deferimento |
|---|---|---|
| 18 | Sanitizador de HTML baseado em parser | O regex atual está endurecido; troca só se `AllowHtml` passar a receber conteúdo hostil |
| 19 | ~~`[GeneratedRegex]` no `MarkdownRenderer`~~ | ✅ **Feito** — reaberto e resolvido pelos números do item 32 (ver detalhamento) |
| 20 | Virtualizar as listas de chat | A memoização já removeu o reparse; `Virtualize` + altura variável + auto-scroll é frágil |
| 21 | Unificar os "dois mundos" de chat | Modelos genuinamente diferentes (multiusuário vs IA); alto risco de regressão |
| 22 | Gate `dotnet format` na CI | Exige um pass de formatação nos projetos de demo primeiro |
| 23 | Nice-to-haves de IA (token counter real, `OmniAIForm`, `OmniToolCall`) | Sem demanda concreta |

---

## 2. Detalhamento

### ✅ P1 · 5b. Localização completa e extensível

**Concluído.** Defaults e textos internos renderizados passam por `IOmniLocalizer<OmniBlazorResource>`; os catálogos embutidos cobrem pt-BR e inglês, com fallback centralizado, pluralização real, `OmniCultureScope`, troca global Server/WASM, RTL e formatação culture-aware. O motor foi extraído para os pacotes independentes `AndersonN.Omni.Localization`, `.Json` e `.Po`, com recursos tipados, validação de catálogos/placeholders, diagnósticos limitados por recurso, pseudolocales e integração `IStringLocalizer`. O demo usa `DemoResource`, provando o uso sem compartilhar o espaço de chaves dos componentes. Consulte [`docs/localization.md`](docs/localization.md).

---

### P2 · 9. Templates para os componentes-flagship

**Problema.** Os componentes que **mais diferenciam** a lib e que são os **mais trabalhosos de montar numa tela real** têm **zero** cobertura de template.

**Evidência (verificada).** Nos templates, o uso de `OmniTabs`, `OmniStepper`, `OmniKanban`, `OmniScheduler`, `OmniChat`, `OmniGantt`, `OmniPivotGrid`, `OmniDataFilter` é **0**. (O `OmniDrawer`/`OmniSplitView` passaram a aparecer no app-shell de #29.)

**Como corrigir.** Telas realistas: board Kanban, agenda/Scheduler, Chat/Inbox (split), Onboarding com `OmniStepper`, Settings com `OmniTabs`. Cada uma com a página de showcase correspondente (regra do CONTRIBUTING) e respeitando o guarda de drift.

**Esforço:** L · **Área:** Templates

---

### ✅ P2 · 10 e 34. Cobertura de showcase + gate de paridade

**Concluído.** `ComponentConventionTests.Every_component_has_a_showcase_usage` escaneia
todo `.razor` sob `Pages/Showcase/**` por um uso literal de tag (`<Nome`) de cada
componente público (mesma enumeração por reflexão que já alimenta o teste "tem
arquivo de teste"). Achou **20 componentes sem uso de tag** — não ~40; a lista antiga
já estava desatualizada.

Dos 20: **19 são exceções legítimas**, agora numa allow-list dedicada
(`NotDirectlyShowcased`) com o motivo de cada um — sub-componentes renderizados só
pelo pai (`OmniCalendar`/`OmniTimePicker` via `OmniDatePicker`, `OmniDropZoneItem` via
`OmniDropZone`, `OmniEntityEditorHost` via `OmniGanttForm`/`OmniKanbanForm`/
`OmniSchedulerForm`, mais os já presentes em `TestedViaParent`), hosts montados uma
vez via `<OmniOverlayHosts />` (`OmniDialogHost`/`OmniNotificationHost`/
`OmniTooltipHost`/`OmniContextMenuHost`/`OmniTourHost`), e diálogos abertos por
`typeof()` via `DialogService` em vez de tag (`AlertDialog`/`ConfirmDialog`).

O 20º era um **gap real**: `OmniValidationMessage` tinha tabela de API e menção em
prosa no showcase de Form Validation, mas nunca era renderizado de verdade. Adicionada
uma seção nova (`FormValidationPage.razor`) mostrando o uso pretendido — mensagem de
erro avulsa, sem `OmniFormField` ao redor.

**Esforço:** M · **Área:** Docs/CI

---

### ✅ P1 · 32. BenchmarkDotNet com budgets de alocação

**Concluído.** `benchmarks/Omni.Blazor.Benchmarks` cobre os quatro alvos, e
[`benchmarks/README.md`](benchmarks/README.md) guarda os números medidos — a evidência
que o `docs/engineering-quality.md` exige junto da mudança.

**Duas camadas, de propósito.** BenchmarkDotNet leva minutos, então não pode ser gate de
push; `test/Omni.Blazor.Tests/Performance/AllocationBudgetTests.cs` mede os mesmos
caminhos com `GC.GetAllocatedBytesForCurrentThread()` e roda em segundos com a suíte
normal. As duas concordam — a cadeia típica do `CssBuilder` dá 128 B em qualquer uma.
O gate foi validado apertando um budget de propósito e confirmando que falha com a
mensagem certa; um gate que nunca falha não é gate.

**O achado, com causa raiz medida.** Renderizar uma frase de 75 bytes aloca 84 KB —
~1100× a entrada. Não é custo de parsing: o `MarkdownRenderer` usa **31 padrões
distintos** nos overloads *estáticos* do `Regex`, que consultam um cache de processo de
**15** slots. Com 31 padrões girando em 15 posições, a maioria das chamadas **recompila
o padrão do zero**, a cada render e a cada linha.

Provado, não deduzido — subindo `Regex.CacheSize` para 64 e remedindo: documento
3 412 KB → **213 KB (−94%)**, chunk de streaming 1 782 KB → **107 KB (−94%)**, frase
curta 86 KB → **8 KB (−91%)**.

Pesa mais no streaming: a memoização cobre conteúdo estático, mas cada chunk de uma
resposta de IA traz source nova, então uma resposta de 100 chunks aloca ~170 MB — no
servidor, por usuário conectado, sob Blazor Server.

Isso reabriu — e já resolveu — o **item 19**: `[GeneratedRegex]` transforma cada padrão
numa instância compilada estática, sem lookup de cache e sem recompilação, **sem** tocar
em estado global do processo (subir `Regex.CacheSize` numa biblioteca alteraria
silenciosamente uma configuração que pertence à aplicação hospedeira). Resultado
real: **−92% a −94% de alocação e até 13× mais rápido**; o ganho de tempo foi bônus, já
que a previsão era só sobre alocação. Ver os números pós-correção no README dos
benchmarks.

Os demais alvos passaram sem surpresa: `CssBuilder` não aloca por classe pulada e
escala com o que é de fato anexado; o flatten do `HierarchyState` escala linearmente
com linhas visíveis (colapsar é economia real); e o gerador, a 22 ms por catálogo
completo, não vale otimizar — roda uma vez por push de CI e ninguém espera por ele.

---

### ✅ P1 · 30. Interop em módulos JS tipados/lazy e contratos descartáveis

**Concluído** na release 0.7.0 — o item ficou aberto na tabela por drift de documentação,
não por trabalho pendente. As três partes do título, verificadas no código:

- **Tipados:** 10 interfaces, uma por domínio (`IOmniCoreJsModule`, `Scroll`, `Responsive`,
  `Overlay`, `Inputs`, `Navigation`, `Speech`, `Data`, `Display`, `Diagram`), todas
  registradas como Scoped em `AddOmniComponents`. Nada é publicado em `window` — o
  `omni-module.js` é um dispatcher compartilhado e cada feature mantém sua API privada.
- **Lazy:** `OmniJsModule.ImportCoreAsync` faz `import` dinâmico só na primeira invocação,
  cacheia em `_moduleTask` e reimporta se a importação anterior falhou ou foi cancelada.
- **Descartáveis:** `IOmniFeatureJsModule : IAsyncDisposable`, com dreno das chamadas em voo
  (`_activeCalls`/`_drained`), `CancellationTokenSource` de lifetime, descarte idempotente e
  guarda contra publicar um import depois do snapshot de descarte.

**Nada ficou por migrar:** zero componentes com `@inject IJSRuntime`, zero campos
`IJSRuntime` fora da própria classe base de módulo, e todo serviço de interop
(`BreakpointService`, `ClickOutsideService`, `ClipboardService`, `CommandHistoryService`,
`ContextMenuInteropService`, …) tipa seu campo como interface de módulo.

*Gotcha ao auditar:* um grep por `_js.InvokeVoidAsync` acusa dezenas de chamadas que
parecem interop cru — só o tipo declarado do campo revela que passam pelo módulo tipado.

**Guardas contra regressão:** `ComponentConventionTests` barra `@inject IJSRuntime` em
componente e `IJSRuntime` na API pública; `JsModuleBrowserTests` faz smoke dos módulos.

---

### ✅ P2 · 11. Consistência de API pública

**Concluído.** Sem alias de compatibilidade em nenhum dos três — a lib é pré-1.0, então toda renomeação foi direta (rename + build/testes pegam qualquer referência esquecida como erro, não warning).

- `OmniFabMenuItem.Label` → `Text`; `OmniMessage.Content` → `Text`.
- `OmniFabMenu.IsOpen`/`IsOpenChanged` → `Open`/`OpenChanged`; `OmniOverlay.Visible`/`VisibleChanged` → `Open`/`OpenChanged` — agora todo overlay usa `Open` (`OmniBottomSheet`, `OmniCommandPalette`, `OmniPopover`, `OmniDrawer` já usavam; `OmniOverlay` tinha 4 consumidores internos na própria lib — `OmniEntityEditorHost`, `OmniDataGridForm`, `OmniEntityPicker`, `OmniCommandPalette` — todos migrados junto).
- `OmniTabs.ActiveIndex`/`ActiveIndexChanged` — bindable via `@bind-ActiveIndex`; uso não controlado (sem passar o parâmetro) preserva o comportamento anterior (primeira aba registrada fica ativa).

  *(`OmniBadge.Visible` e `OmniDataGridColumn.Visible` ficaram de fora de propósito — visibilidade genérica, não estado de overlay.)*

**Esforço:** M · **Área:** Lib

---

### ✅ P2 · 12. Contrato único de binding multi-valor

**Concluído.** Todo componente multi-valor herda `FormComponent<IEnumerable<TValue>>` e binda via
`@bind-Value`. Trocar um pelo outro é trocar a tag, e todos integram com `EditContext`,
`Required` e `Validation`. Sem alias `[Obsolete]` — pré-1.0, renomeação direta (o
`TreatWarningsAsErrors` da lib transforma qualquer referência esquecida em erro de build,
não warning).

**Eram 4, não 3.** O levantamento original listava `OmniMultiSelect`, `OmniListBox` e
`OmniCheckBoxList`; o **`OmniTagInput`** tinha exatamente o mesmo problema — a doc dele até
prometia "API simétrica ao MultiSelect (Values/ValuesChanged/ValuesExpression)". Ele e o
`OmniMultiSelect` implementavam `IOmniFormComponent` na mão sobre `OmniComponent`,
replicando FieldIdentifier + FormRegistry mas **sem** `NotifyFieldChanged`, `Required`,
`Validation` nem `ValidationMessages`. Ambos passaram a herdar a base compartilhada.

**`OmniListBox` foi dividido.** Um único componente cujo tipo bindado mudava conforme um
booleano (`Multiple`) não cabe no contrato. Virou o par single/multi que a lib já usa em
`OmniSelect`/`OmniMultiSelect`: `OmniListBox` (single, `FormComponent<TValue>`) e o novo
**`OmniMultiListBox`** (`FormComponent<IEnumerable<TValue>>`). `OmniMultiSelect` e
`OmniPickList`, que usavam `OmniListBox Multiple="true"` internamente, foram migrados junto.

**Bug encontrado no caminho:** `FormComponent.HasValue` tratava qualquer valor não-nulo que
não fosse string como preenchido, então uma coleção **vazia** satisfazia `Required` — o caso
exato que `Required` existe para rejeitar. Afetava o `OmniCheckBoxList` já em produção.
Corrigido na base, com teste.

**Fora de escopo (verificado, não é o mesmo problema):** `OmniTree.CheckedValues` — eixo
paralelo de checkboxes num componente que sequer é `FormComponent` e que já tem seu próprio
`Value` (nó selecionado). Análogo ao `OmniBadge.Visible` no item 11.

**Esforço:** L · **Área:** Lib

---

### P2 · 13. Acessibilidade sistêmica dos templates

**Problema.** Os templates são o material que o consumidor **copia** — os problemas de a11y se propagam para os apps dele. Falta associação `label`↔input (`for`/`id`) e headings semânticos (títulos de auth renderizados como `div` estilizada em vez de `<h1>`).

**Como corrigir.** Passar `for`/`id` nos formulários e usar `<h1>`/`<h2>` reais **no markup e no bloco copiável**.

**Esforço:** M · **Área:** Templates

---

### P2 · 24. Limpar as utilitárias duplicadas no `_demo.scss`

**Contexto.** `.omni-mono`, `.omni-muted`, `.omni-soft` e `.omni-flex-1` passaram a shipar no bundle da lib (#29), mas o `_demo.scss` da Forneria.Demo **ainda as define localmente**. Os valores são idênticos, então é inofensivo — só redundante, e o prefixo `omni-` é da biblioteca por convenção.

**Por que não saiu junto.** Remover exige **rebuild em Debug** do `forneria-demo.css`: um build em Release minifica o artefato commitado (5903 linhas → 1), gerando um diff enorme e enganoso.

**Como corrigir.** Remover as 4 regras do `_demo.scss` e rebuildar `Forneria.Demo.Pages` **em Debug** no mesmo commit.

**Esforço:** S · **Área:** Demo

---

### ✅ P3 · 15. Tipos de gráfico faltando

**Concluído** (release 0.7.0). `ChartSeriesType` (`src/Omni.Blazor/Models/Enums.cs`) agora tem 13 valores — os 7 originais mais `StackedColumn`, `StackedBar`, `Scatter`, `Bubble`, `Radar` e `Gauge`, com suporte a `ChartSchema` tipado. Ver CHANGELOG `[0.7.0]`.

**Esforço:** L · **Área:** Lib

---

### P3 · 16. Telas SaaS faltando

**Problema.** Faltam categorias inteiras de tela que todo SaaS precisa. Além disso, as páginas ditas "agnósticas de produto" carregam dados de demo do domínio Forneria (`forno`, `R$`, `pedido`, nomes) — o consumidor precisa limpar página por página.

**Prioridade sugerida** (herda do roadmap de gaps anterior):
1. **Onboarding/Wizard** (o `OmniStepper` já existe)
2. **Billing/Checkout** (o Pricing existe, mas o fluxo que ele implica não)
3. **Settings com abas** (hoje é uma pilha de cards)
4. **Detalhe/edição de usuário (CRUD)** — par natural do grid de Users
5. **Search/Results** e **Central de notificações**
6. Convites de usuários, chaves de API, Tenants/impersonation, dashboards de domínio, Landing/Docs

**Como corrigir.** Junto com cada tela, neutralizar os dados de demo (ou isolá-los num `MockData` claramente marcado).

**Esforço:** L · **Área:** Templates

---

### Concluído · 17. Novos componentes estruturais

O levantamento de gaps foi atendido com:

- **`OmniTreeGrid`**, com colunas declarativas, expansão lazy cancelável,
  seleção, limites de profundidade/linhas e cache LRU limitado;
- **`OmniGlobalSearch` full-page**, com resultados locais/remotos, teclado e
  provider assíncrono latest-wins;
- **`OmniFileManager`/galeria**, separando o backend de armazenamento da UI;
- **`OmniSignaturePad`**, com saída vetorial/raster, undo e acessibilidade por
  rótulos e estados anunciáveis.

Foram priorizados por serem mais valiosos que ampliar a biblioteca com wrappers muito específicos.
Mapas, PDF viewer e editores colaborativos devem permanecer integrações externas até
haver demanda e um contrato de provider sustentável.

---

### P4 · Deferidos — contexto para reavaliação

| Item | Quando reconsiderar |
|---|---|
| **18.** Sanitizador por parser (`Ganss.Xss`/AngleSharp; DOMPurify no JS) | O regex foi endurecido (entidades numéricas, control chars, atributo sem aspas, `data:` MIME). Trocar **se** `AllowHtml` passar a receber conteúdo não confiável — regex nunca é garantia. |
| **19.** ~~`[GeneratedRegex]` no `MarkdownRenderer`~~ | ✅ **Feito.** Adiado por "ROI baixo pós-memoização" — os benchmarks do item 32 mostraram que a premissa só valia onde o cache do `OmniMarkdown` se aplica. Causa raiz: ~29 padrões nos overloads *estáticos* do `Regex` contra um cache de processo de 15 slots, recompilando a cada chamada. Convertido para `[GeneratedRegex]`: **−92% a −94% de alocação e até 13× mais rápido** (documento 3 428 KB/2,34 ms → 217 KB/176 µs; chunk de streaming 1 715 KB/987 µs → 109 KB/87 µs). Saída idêntica byte a byte, garantida por teste de caracterização de 54 casos. |
| **20.** Virtualizar listas de chat | Se surgirem chats com centenas de mensagens. Hoje o custo dominante já foi eliminado. |
| **21.** Unificar os "dois mundos" de chat | Se `OmniChat` e a stack de IA passarem a compartilhar requisitos de verdade. Hoje `UserId` (multiusuário) vs `Role` (IA) é separação legítima. |
| **22.** Gate `dotnet format` na CI | Depois de um pass de formatação dedicado nos projetos de demo (a lib já está limpa). |
| **23.** `OmniAIForm`, `OmniToolCall`, token counter real | Quando houver caso de uso concreto. |

---

## 3. Sequência recomendada

1. ~~**Sprint "confiança"** — P0 (itens 1–4).~~ ✅ #28
2. ~~**Sprint "templates consumíveis"** — itens 6 + 7 + 8.~~ ✅ #29
3. ~~**Sprint "i18n"** — seam do item 5.~~ ✅ #30
4. ~~**Fechar 5b, gate de paridade de showcase (34) e cobertura de showcase (10).**~~ ✅
5. ~~**Módulos JS tipados (30) e benchmarks com orçamento (32).**~~ ✅
6. ~~**`[GeneratedRegex]` no `MarkdownRenderer` (19)**~~ ✅ — reaberto pelos números do
   item 32 e resolvido na sequência.
7. **Agora:** browser/a11y (**33** — parcial, ver detalhamento).
8. **Cobertura funcional restante:** templates para os componentes-flagship (**9**).
9. **Conforme demanda:** itens **13**, **16**.

> Itens antigos **14**, **31** e **35** citados em revisões anteriores desta seção não correspondem
> a nenhum item numerado atual — provavelmente foram absorvidos pelos itens 36–40 da tabela
> "0. Concluído" (auditoria 2026-07-31) sem que esta seção fosse atualizada junto. Removidos daqui
> em vez de adivinhar o mapeamento.

> Convenções obrigatórias para qualquer item: testes junto (cobertura ≥ 80%), lib packable sem warnings (`TreatWarningsAsErrors`), showcase por componente novo, o guarda de drift dos templates verde, e regenerar o manifesto (`dotnet run --project tools/Omni.Blazor.ManifestGen`) quando a API pública mudar.
