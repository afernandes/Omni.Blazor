<div align="center">

<img src="https://raw.githubusercontent.com/afernandes/Omni.Blazor/main/assets/icon.png" alt="Omni.Blazor" width="96" height="96" />

# Omni.Blazor

### Entregue aplicações de negócio caprichadas em Blazor. Tudo o que você precisa, com licença MIT e em um único design system.

**223 componentes** · **um único stylesheet, sem Bootstrap** · **temas em tempo de execução por tokens** · **feita para agentes de IA** · **verificações de compatibilidade com Native AOT**

[![NuGet](https://img.shields.io/nuget/v/AndersonN.Omni.Blazor.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/AndersonN.Omni.Blazor)
[![Downloads](https://img.shields.io/nuget/dt/AndersonN.Omni.Blazor.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/AndersonN.Omni.Blazor)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![CI](https://github.com/afernandes/Omni.Blazor/actions/workflows/ci.yml/badge.svg)](https://github.com/afernandes/Omni.Blazor/actions/workflows/ci.yml)
[![GitHub Pages](https://github.com/afernandes/Omni.Blazor/actions/workflows/pages.yml/badge.svg)](https://afernandes.github.io/Omni.Blazor/)

**[▶ Showcase ao vivo](https://afernandes.github.io/Omni.Blazor/)** · **[Início rápido](#início-rápido)** · **[Comparativo](#como-se-compara)** · **[Para agentes de IA](#para-agentes-de-ia)** · **[Templates](#templates-de-página)**

[English](README.md) · **Português (Brasil)**

</div>

```bash
dotnet add package AndersonN.Omni.Blazor
```

---

## Por que Omni.Blazor

Escolher uma biblioteca Blazor costuma exigir uma troca. As gratuitas muitas vezes param no básico, ou deixam a integração com agentes de IA e os templates em um plano pago. As suítes comerciais têm tudo, mais uma fatura por desenvolvedor. **A Omni.Blazor entrega o kit completo de aplicação sob licença MIT**, com uma única linguagem visual coerente.

### 🧱 O kit completo para aplicações de negócio, de graça

DataGrid com formulários inline e de CRUD, TreeGrid, PivotGrid, Scheduler (visões de dia a ano), Gantt, Kanban, designers de workflow e de diagrama, editor HTML, gerenciador de arquivos, importação de dados, construtor de consultas, dashboards, planilha e visualizador de relatórios. São os componentes que normalmente decidem se uma equipe compra uma suíte, e aqui eles são gratuitos para uso comercial.

### 🎨 Um design system de verdade, não um saco de widgets

Todos os componentes compartilham cerca de **120 design tokens `--omni-*`**. Você tem os modos claro, escuro e do sistema, **12 paletas de destaque acessíveis** e **3 níveis de densidade**, alternados em tempo de execução por um atributo `data-*` no `<html>`. Sem recompilar, sem theme builder, sem Bootstrap, sem Tailwind, sem CSS-in-JS. Toda a interface vem de **um único stylesheet (~57 KB com gzip)**.

### 🤖 Feita para agentes de IA que escrevem código

A Omni.Blazor foi pensada para código escrito por Claude Code, Cursor, Copilot e Codex. Ela traz um **servidor MCP** gratuito (`dotnet tool install -g AndersonN.Omni.Blazor.Mcp`), uma **Agent Skill** portátil, além de `llms.txt`, `llms-full.txt` e um manifesto `components.json` gerado. Os agentes consultam a API real em vez de adivinhar. O manifesto é regenerado e verificado no CI, então nunca se descola do código.

### ✍️ Configuração tipada e segura para refatoração

A mesma API fluente `Schema<TItem>` (`DataGridSchema`, `DataFormSchema`, …) configura DataGrid, DataGridForm, Gantt, Scheduler, Kanban, Chart e Diagram. Lambdas no lugar de strings mágicas fazem o compilador pegar renomeações, e um único schema pode alimentar o grid, o formulário de edição e o seletor de entidades.

### ⚡ Pronta para produção desde o início

- **Native AOT e trimming**: a biblioteca declara `IsAotCompatible`, trata avisos de trimming como erro, e o CI publica e executa um teste de console Native AOT em Linux x64, cobrindo caminhos selecionados da biblioteca.
- **Testada em navegadores reais**: mais de 2.400 testes de componente, gate de cobertura de linhas ≥ 80% e suítes Playwright no Chromium para Server e WebAssembly, testes selecionados no Firefox para ambos os hosts e no WebKit para Server.
- **Acessibilidade verificada no CI**: varreduras do axe, checagem de contraste e interação pelo teclado (comboboxes, grids, diálogos) são testadas no CI, não apenas prometidas.
- **Depurável**: Source Link, PDBs portáteis e `.snupkg` permitem entrar no código da biblioteca durante a depuração.

### 🌍 Global desde o primeiro dia

`AndersonN.Omni.Localization` é um núcleo de i18n tipado e independente de UI, com adaptadores para JSON e PO/Gettext. Ele cobre regras de plural reais do CLDR, culturas globais e por escopo, RTL e pseudo-locales. Os componentes já vêm com recursos em inglês e pt-BR ([guia](docs/localization.md)).

### 📋 Templates de página para copiar e colar

26 páginas prontas acompanham os componentes: shell da aplicação, login/2FA, usuários e perfis, dashboards, preços, telas de erro. Copie para o seu projeto, e o CI garante que elas funcionam sem ajustes.

## Componentes de destaque

Componentes que você raramente encontra em uma biblioteca Blazor gratuita:

| | Componente | O que o torna especial |
|---|---|---|
| 📊 | **`OmniDataGrid`** | Edição no nível do Excel: edição em lote com validação, rascunhos reversíveis, **alça de preenchimento**, **seleção retangular**, **colar TSV vindo do Excel**, linhas fixas e agrupadas, **virtualização horizontal de colunas** e paginação no servidor com exportação CSV |
| 🧾 | **`OmniDataGridForm`** · **`OmniDataForm`** · **`OmniDataFormWizard`** | Uma tela de CRUD completa a partir de um schema tipado: grid + formulário gerado + assistente, com campos calculados reutilizáveis |
| 🔎 | **`OmniEntityPicker`** | Seletor de chave estrangeira com grid pesquisável embutido em diálogo ou painel lateral, operável inteiramente pelo teclado |
| 🗂️ | **`OmniKanban`** · **`OmniGantt`** · **`OmniScheduler`** | Trio de planejamento com formulários de edição correspondentes (`…Form`). O Scheduler adiciona as visões de planejador anual e linha do tempo anual, e o `OmniRecurrenceEditor` edita recorrências com prévia localizada e troca de expressões CRON |
| 🔀 | **`OmniWorkflowDesigner`** · **`OmniDiagramCanvas`** | Canvas infinito com portas, arestas bezier, minimapa e layout automático. O designer de workflow adiciona validação do grafo, desfazer/refazer e um inspetor de propriedades tipado |
| 📁 | **`OmniFileManager`** · **`OmniDataImport`** · **`OmniTransferQueue`** | Explorador de arquivos baseado em provider, importação de CSV mapeada para um schema tipado com snapshots validados, e fila de transferências com progresso, cancelamento e nova tentativa |
| 🧮 | **`OmniPivotGrid`** · **`OmniTreeGrid`** · **`OmniSpreadsheet`** · **`OmniReportViewer`** | Análise de dados e relatórios sem licença de suíte |
| 🤖 | **`OmniAiConversation`** + `OmniStreamingText`, `OmniThinkingBlock`, `OmniCitation`, `OmniPromptInput`, `OmniSuggestionChips` | Interface de chat com IA sobre o `IChatClient` padrão, mais os blocos para montar o seu próprio assistente |
| ⌨️ | **`OmniCommandPalette`** · **`OmniGlobalSearch`** · **`OmniHotkey`** · **`OmniTour`** | UX para usuários avançados: paleta Ctrl+K, busca global, atalhos de teclado e tours guiados de onboarding |
| 🧰 | **`OmniVirtualKeyboard`** · **`OmniSignaturePad`** · **`OmniBarcode`** · **`OmniQRCode`** | Pronta para quiosque e PDV: teclado na tela, assinaturas, códigos de barras e QR codes |
| 🧩 | **`OmniDiffViewer`** · **`OmniDocumentViewer`** · **`OmniNotificationCenter`** · **`OmniDashboard`** | Diff lado a lado, visualização isolada de documentos (texto, imagens, PDF), caixa de notificações no app e dashboard reorganizável por arrastar e soltar ou pelo teclado |

## Em números

| | |
|---|---|
| Componentes | **221**, em 10 categorias ([catálogo](#catálogo-de-componentes)) |
| Pacotes NuGet | **8**: núcleo, IA, Spreadsheet, Reporting, 3 pacotes de localização, ferramenta MCP |
| Design tokens | **~120** CSS custom properties, 12 destaques × claro/escuro × 3 densidades |
| Templates de página | **26** pontos de partida para copiar e colar |
| Testes automatizados | **2.400+** testes de componente, mais Chromium nos dois hosts, Firefox selecionado em ambos e WebKit selecionado no Server |
| Dependências em runtime | Nenhum framework CSS ou JS; os módulos JS carregam sob demanda, por recurso |
| Licença | **MIT**, gratuita para uso comercial, sem cobrança por assento nem taxas de runtime |

## Como se compara

### Licenciamento e ferramentas

As perguntas que costumam decidir a escolha: licença, os componentes pesados e a integração com agentes.

| | **Omni.Blazor** | MudBlazor | Radzen Blazor | Fluent UI Blazor | Telerik / Syncfusion |
|---|:---:|:---:|:---:|:---:|:---:|
| Licença | **MIT** | MIT | MIT | MIT | Comercial ¹ |
| Gratuita para uso comercial | ✅ | ✅ | ✅ | ✅ | 💲 |
| Scheduler, Gantt, PivotGrid, Spreadsheet | ✅ grátis | ❌ | ✅ grátis | ❌ | 💲 |
| Servidor MCP oficial para agentes | ✅ grátis | ❌ ² | 💲 plano Pro | ✅ grátis | 💲 ³ |

<sub>✅ incluído · ❌ fora do pacote oficial · 💲 exige licença ou assinatura paga</sub>

<sub>¹ A Syncfusion oferece licença comunitária gratuita a pequenas organizações que se qualificam. Blazorise e DevExpress também exigem licença paga para uso por empresas.
² Existem servidores MCP mantidos pela comunidade, mas nenhum oficial.
³ O servidor MCP da Telerik exige assinatura ativa; licenças perpétuas não o incluem.</sub>

<sub>Levantamento de dezembro de 2026, com base na documentação pública e nos pacotes de cada projeto. As bibliotecas evoluem rápido: se alguma célula estiver desatualizada, [abra uma issue](https://github.com/afernandes/Omni.Blazor/issues) que corrigimos.</sub>

### Cobertura de componentes

O que vem nos **pacotes oficiais e gratuitos** de cada biblioteca. Extensões de terceiros não entram na conta.

| Recurso | **Omni.Blazor** | Radzen Blazor | MudBlazor | Fluent UI Blazor |
|---|:---:|:---:|:---:|:---:|
| DataGrid | ✅ | ✅ | ✅ | ✅ |
| Alça de preenchimento, seleção retangular e colar do Excel no grid | ✅ | ❌ | ❌ | ❌ |
| Virtualização horizontal de colunas | ✅ | ✅ | ❌ | ❌ |
| Tela de CRUD gerada a partir do modelo (grid + formulário + assistente) | ✅ | ❌ | ❌ | ❌ |
| TreeGrid | ✅ | ◐ grid hierárquico | ❌ | ❌ |
| PivotGrid | ✅ | ✅ | ❌ | ❌ |
| Scheduler | ✅ | ✅ | ❌ | ❌ |
| Editor de recorrência | ✅ | ❌ | ❌ | ❌ |
| Gantt | ✅ | ✅ | ❌ | ❌ |
| Kanban | ✅ | ❌ | ❌ | ❌ |
| Designer de workflow / diagrama | ✅ | ❌ | ❌ | ❌ |
| Planilha | ✅ | ✅ | ❌ | ❌ |
| Visualizador de relatórios | ✅ | ◐ só SSRS | ❌ | ❌ |
| Editor HTML | ✅ | ✅ | ❌ | ❌ |
| Gerenciador de arquivos | ✅ | ❌ | ❌ | ❌ |
| Assistente de importação de dados | ✅ | ❌ | ❌ | ❌ |
| Gráficos | ✅ | ✅ | ✅ | ❌ |
| Seletor de intervalo de datas | ✅ | ✅ | ✅ | ◐ |
| Paleta de comandos, tour guiado | ✅ | ❌ | ❌ | ❌ |
| Teclado virtual na tela | ✅ | ✅ | ❌ | ❌ |
| Assinatura, código de barras, QR code | ✅ | ✅ | ❌ | ❌ |
| Interface de chat com IA | ✅ | ✅ | ❌ | ❌ |

<sub>✅ incluído · ◐ parcial · ❌ fora do pacote oficial gratuito. Suítes comerciais como Telerik e Syncfusion cobrem a maior parte destas linhas mediante licença paga.</sub>

### Omni.Blazor e Radzen, lado a lado

A Radzen é a alternativa gratuita mais próxima, e é excelente. Por isso, aqui vai uma comparação direta.

| | |
|---|---|
| **Destaques da Omni.Blazor** | Kanban (+ formulário) · Designer de workflow · Canvas de diagrama · Gerenciador de arquivos · Importação de dados · TreeGrid dedicado · DataGridForm / DataForm / assistente / PropertyGrid · Editor de recorrência · Paleta de comandos · Busca global · Atalhos de teclado · Tour guiado · Componente dedicado de bottom sheet · Inputs de menção e de tags · Seletor de idioma · Visualizador de diff · Visualizador de documentos · Central de notificações · Fila de transferências · Layout de dashboard · Blocos para IA (texto em streaming, bloco de raciocínio, citações, chips de sugestão) · Blocos de landing page (hero, bento, masonry, parallax) · Edição no grid ao estilo Excel |
| **Nas duas** | DataGrid (incluindo virtualização horizontal de colunas) · Seletor de intervalo de datas · Teclado virtual · PivotGrid · Scheduler · Gantt · Planilha · Editor HTML · Gráficos · Chat com IA · DataFilter · Tree · Upload / drop zones · Assinatura · Código de barras · QR code · Código de segurança · Voz para texto · Markdown · Splitter · Stepper · Timeline · Carrossel |
| **Destaques da Radzen** | Medidores dedicados (arco, radial, linear) · Gráficos financeiros e especiais (candlestick, OHLC, box plot, funil, pirâmide, heatmap, Sankey, treemap, range navigator) · Google Maps · Visualizador SSRS · Tile layout · Sumário (table of contents) · Seletor de TimeSpan |
| **Além dos componentes** | Omni: 12 destaques × claro/escuro × 3 densidades a partir de um único conjunto de tokens, servidor MCP e Agent Skill gratuitos, 26 templates de página gratuitos · Radzen: IDE visual Blazor Studio, temas premium e MCP no plano Pro pago |

<sub>A avaliação da Radzen usa seu repositório MIT e a documentação pública, incluindo [virtualização de colunas](https://blazor.radzen.com/datagrid-column-virtualization), [DateRangePicker](https://blazor.radzen.com/daterangepicker) e [VirtualKeyboard](https://blazor.radzen.com/virtual-keyboard) verificados em dezembro de 2026. MudBlazor e Fluent UI Blazor foram avaliadas a partir da documentação pública. Recursos em comum indicam disponibilidade, não comportamento ou desempenho idêntico.</sub>

**Onde as outras ainda vencem.** A Radzen tem um conjunto mais rico de gráficos e medidores, além de uma IDE visual. MudBlazor e Radzen têm anos de perguntas e respostas da comunidade e uma base maior de contribuidores. As suítes comerciais oferecem suporte com SLA. Se Material Design ou Microsoft Fluent forem requisito obrigatório, MudBlazor ou Fluent UI Blazor se encaixam com mais naturalidade. A Omni.Blazor tem como alvo **apenas o .NET 10**.

**Para quem é.** Equipes que constroem back-offices de SaaS, ERPs, ferramentas internas, PDVs e dashboards operacionais. Se você quer componentes de nível de suíte e um visual coeso sem a conta de uma suíte, a Omni.Blazor é para você.

## Pacotes

| Pacote | O que adiciona |
|---|---|
| [`AndersonN.Omni.Blazor`](https://www.nuget.org/packages/AndersonN.Omni.Blazor) | Os componentes principais, o tema e os serviços de overlay (pacotes opcionais abaixo) |
| [`AndersonN.Omni.Blazor.Ai`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Ai) | `OmniChatClient` + `OmniAiConversation` sobre `Microsoft.Extensions.AI.IChatClient` |
| [`AndersonN.Omni.Blazor.Spreadsheet`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Spreadsheet) | `OmniSpreadsheet` (você fornece a pasta de trabalho) |
| [`AndersonN.Omni.Blazor.Reporting`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Reporting) | `OmniReportViewer` (você fornece a fonte do relatório, controlada pela aplicação) |
| [`AndersonN.Omni.Localization`](https://www.nuget.org/packages/AndersonN.Omni.Localization) · [`.Json`](https://www.nuget.org/packages/AndersonN.Omni.Localization.Json) · [`.Po`](https://www.nuget.org/packages/AndersonN.Omni.Localization.Po) | Núcleo de i18n tipado para qualquer aplicação .NET + catálogos JSON e PO/Gettext |
| [`AndersonN.Omni.Blazor.Mcp`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Mcp) | Ferramenta .NET: servidor MCP que expõe o catálogo de componentes aos agentes de IA |

Os pacotes opcionais referenciam o núcleo, então use a mesma versão dele. O `OmniDashboard` já vem no pacote principal.

## Instalação

```bash
dotnet add package AndersonN.Omni.Blazor
```

Ou pela interface do NuGet no Visual Studio / Rider. Veja [Pacotes](#pacotes) para os complementos opcionais.

### Opcional: camada de IA

A orquestração de IA (`OmniChatClient` + o componente pronto `OmniAiConversation`, construídos
sobre o `Microsoft.Extensions.AI.IChatClient` padrão) vem em um **pacote separado**, para que a
biblioteca base nunca imponha a dependência de IA a quem não a usa:

```bash
dotnet add package AndersonN.Omni.Blazor.Ai
```

Ele referencia o pacote base, então instalá-lo também traz o `AndersonN.Omni.Blazor`. Os
componentes de streaming (`OmniStreamingText`, `OmniMessage`, `OmniPromptInput`, …) ficam no
pacote base; só a orquestração baseada em `IChatClient` fica no `.Ai`.

> **Segurança: mantenha as credenciais do modelo no servidor.** Em uma aplicação Blazor
> **WebAssembly**, nunca configure o `IChatClient` com a chave de API do provedor no cliente
> (ela vai parar no navegador). Aponte o cliente para um **proxy no servidor / endpoint do seu
> próprio backend** que guarde a chave. No Blazor **Server**, a chave já fica no servidor.

## Início rápido

**1) Configure os imports e serviços** na sua aplicação Blazor .NET 10. Adicione ao `_Imports.razor`:

```razor
@using Omni.Blazor
@using Omni.Blazor.Components
@using Omni.Blazor.Models
@using Omni.Blazor.Services
```

Registre os serviços dos componentes no `Program.cs`:

```csharp
using Omni.Blazor;

// Antes de builder.Build():
builder.Services.AddOmniComponents();
```

Para WebAssembly interativo com pré-renderização, registre os serviços nos hosts servidor e cliente.

**2) Referencie o stylesheet** (o `<OmniTheme>` faz a injeção automaticamente):

```razor
@* App.razor / _Host.cshtml *@
<head>
    <OmniTheme />
</head>
```

**3) Monte o shell** com os componentes de layout (`MainLayout.razor`):

```razor
@inherits LayoutComponentBase

<OmniLayout>
    <OmniAppBar>
        <OmniDrawerToggle Target="_drawer" />
        <OmniBrand Name="Acme" />
        <div class="omni-header-spacer"></div>
        <OmniAppearanceToggle />
    </OmniAppBar>

    <OmniDrawer @ref="_drawer" Anchor="DrawerAnchor.Left">
        <OmniPanelMenuSection Label="Principal">
            <OmniPanelMenuItem Text="Dashboard" Icon="layout-dashboard" Path="/" />
            <OmniPanelMenuItem Text="Pedidos"   Icon="package"          Path="/pedidos" />
        </OmniPanelMenuSection>
    </OmniDrawer>

    <OmniMain>
        @Body
    </OmniMain>
</OmniLayout>

@* Renderiza diálogos, notificações, tooltips e menus de contexto abertos pelos serviços. *@
<OmniOverlayHosts />

@code {
    private OmniDrawer _drawer = null!;
}
```

**4) Use os componentes** em qualquer lugar:

```razor
<OmniDataGrid TItem="Order" Data="@orders" AllowPaging PageSize="20" AllowSorting AllowColumnFilter>
    <Columns>
        <OmniDataGridColumn TItem="Order" Title="#" Property="@(o => (object)o.Id)" />
        <OmniDataGridColumn TItem="Order" Title="Total" Property="@(o => (object)o.Total)">
            <Template>
                <span class="omni-mono">@context.Total.ToString("C")</span>
            </Template>
        </OmniDataGridColumn>
        <OmniDataGridColumn TItem="Order" Title="Status" Property="@(o => o.Status)">
            <Template>
                <OmniBadge Text="@context.Status" Variant="BadgeVariant.Accent" />
            </Template>
        </OmniDataGridColumn>
    </Columns>
</OmniDataGrid>
```

Para uma configuração reutilizável e segura para refatoração, leve a estrutura para um schema imutável:

```razor
<OmniDataGrid TItem="Order" Data="@orders" Schema="@OrderGrid" />

@code {
    private static readonly DataGridSchema<Order> OrderGrid =
        DataGridSchema<Order>.Create(grid => grid
            .Key(order => order.Id)
            .Column(order => order.Id, column => column.Title("#").Width("90px"))
            .Column(order => order.Total, column => column.Title("Total").Format("C2"))
            .Column(order => order.Status, column => column.Filterable())
            .Search()
            .ColumnResize()
            .Paging(20));
}
```

O mesmo `DataGridSchema<TItem>` pode configurar o `OmniDataGridForm` e o grid embutido no `OmniEntityPicker`.

### Native AOT e trimming

A `Omni.Blazor` declara `IsAotCompatible` e trata diagnósticos de trimming/AOT como erros de
build. O teste do CI exercita caminhos selecionados da biblioteca em um executável nativo de console, não em uma interface Blazor com Native AOT. [O Blazor Server no .NET 10 não oferece suporte a Native AOT](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/native-aot?view=aspnetcore-10.0); AOT para WebAssembly é um modo de compilação distinto.

Em consumidores Native AOT, declare os fluxos que dependem de reflexão com os schemas
tipados e desligue a geração automática de campos do DataForm:

```csharp
DataFormSchema<Contact> schema = DataFormSchema<Contact>.Create(form => form
    .AutoGenerateFields(false)
    .Field(contact => contact.Name)
    .Field(contact => contact.Email));
```

O `OmniDataImport` também exige um `.Factory(...)` explícito. A geração de campos do DataForm
em tempo de execução continua disponível para aplicações JIT, mas falha de propósito, com uma
mensagem que diz o que fazer, quando não há suporte a código dinâmico.

## Catálogo de componentes

_223 componentes, gerados a partir de [`docs/components.json`](docs/components.json). Rode `dotnet run --project tools/Omni.Blazor.ManifestGen` depois de alterar a superfície pública._

<details>
<summary><strong>Layout</strong> (34)</summary>

OmniAppBar, OmniAppearanceToggle, OmniAuthLayout, OmniBanner, OmniBento, OmniBentoItem, OmniBrand, OmniBreakpointProvider, OmniCol, OmniContainer, OmniCulturePicker, OmniCultureScope, OmniDrawer, OmniDrawerToggle, OmniFooter, OmniHidden, OmniLayout, OmniMain, OmniMasonry, OmniMediaQuery, OmniPaneHeader, OmniPaneToolbar, OmniParallax, OmniParallaxLayer, OmniRow, OmniSplitAsideLabel, OmniSplitView, OmniSplitter, OmniSplitterPane, OmniStack, OmniSwipeArea, OmniTheme, OmniThemePicker, OmniToolBar
</details>

<details>
<summary><strong>Navegação</strong> (15)</summary>

OmniBreadcrumb, OmniExitPrompt, OmniGlobalSearch, OmniHotkey, OmniMenuBar, OmniMenuBarItem, OmniPagination, OmniPanelMenu, OmniPanelMenuItem, OmniPanelMenuSection, OmniSegmentedControl, OmniStep, OmniStepper, OmniTabItem, OmniTabs
</details>

<details>
<summary><strong>Entradas</strong> (38)</summary>

OmniAutoComplete, OmniCalendar, OmniCheckBox, OmniCheckBoxList, OmniColorPicker, OmniDatePicker, OmniDateRangePicker, OmniEntityPicker, OmniFileUpload, OmniFormField, OmniListBox, OmniLookup, OmniMaskedTextBox, OmniMentionInput, OmniMultiListBox, OmniMultiLookup, OmniMultiSelect, OmniNumeric, OmniPassword, OmniPasswordStrength, OmniPickList, OmniQtyStepper, OmniRadio, OmniRadioGroup, OmniRating, OmniRecurrenceEditor, OmniSecurityCode, OmniSelect, OmniSignaturePad, OmniSlider, OmniSpeechToText, OmniSpeechToTextButton, OmniSwitch, OmniTagInput, OmniTextArea, OmniTextBox, OmniTimePicker, OmniTreeSelect, OmniVirtualKeyboard, OmniVirtualKeyboardScope
</details>

<details>
<summary><strong>Formulários</strong> (14)</summary>

OmniCompareValidator, OmniCustomValidator, OmniDataAnnotationValidator, OmniDataForm, OmniDataFormWizard, OmniEmailValidator, OmniForm, OmniLengthValidator, OmniPropertyGrid, OmniRangeValidator, OmniRegexValidator, OmniRequiredValidator, OmniValidationMessage, OmniValidationSummary
</details>

<details>
<summary><strong>Botões</strong> (8)</summary>

OmniButton, OmniFab, OmniFabMenu, OmniFabMenuItem, OmniScrollToTopButton, OmniSocialButton, OmniSplitButton, OmniToggleButton
</details>

<details>
<summary><strong>Exibição</strong> (41)</summary>

OmniAccordion, OmniAccordionItem, OmniAlert, OmniAvatar, OmniAvatarGroup, OmniBadge, OmniBarcode, OmniCard, OmniCardBody, OmniCardGroup, OmniCardMedia, OmniCarousel, OmniCarouselItem, OmniChart, OmniChip, OmniDescriptionItem, OmniDescriptionList, OmniDiffViewer, OmniDocumentViewer, OmniEmptyState, OmniIcon, OmniImage, OmniKbd, OmniLabel, OmniLink, OmniMarkdown, OmniNotificationCenter, OmniOptionCard, OmniProgress, OmniProgressCircular, OmniQRCode, OmniResult, OmniSkeleton, OmniSparkline, OmniSpinner, OmniStat, OmniStatGroup, OmniStatusBadge, OmniTimeline, OmniTimelineItem, OmniTransferQueue
</details>

<details>
<summary><strong>Dados</strong> (39)</summary>

OmniChat, OmniDataFilter, OmniDataFilterItem, OmniDataGrid, OmniDataGridColumn, OmniDataGridForm, OmniDataImport, OmniDayView, OmniDiagramCanvas, OmniDropZone, OmniDropZoneContainer, OmniDropZoneItem, OmniFileManager, OmniGantt, OmniGanttColumn, OmniGanttForm, OmniHtmlEditor, OmniHtmlEditorButton, OmniKanban, OmniKanbanForm, OmniMonthView, OmniMultiDayView, OmniPivotColumn, OmniPivotGrid, OmniPivotRow, OmniPivotValue, OmniScheduler, OmniSchedulerForm, OmniTree, OmniTreeGrid, OmniTreeGridColumn, OmniTreeItem, OmniTreeLevel, OmniVirtualize, OmniWeekView, OmniWorkflowDesigner, OmniYearPlannerView, OmniYearTimelineView, OmniYearView
</details>

<details>
<summary><strong>Overlays e feedback</strong> (18)</summary>

AlertDialog, ConfirmDialog, OmniBottomSheet, OmniCommandPalette, OmniConfirmPrompt, OmniContextMenuHost, OmniDialogHost, OmniMenu, OmniMenuItem, OmniMenuSeparator, OmniNotificationHost, OmniOverlay, OmniOverlayHosts, OmniPopover, OmniTooltipHost, OmniTour, OmniTourHost, OmniTourStep
</details>

<details>
<summary><strong>Marketing</strong> (4)</summary>

OmniEyebrow, OmniHero, OmniMosaic, OmniMosaicCard
</details>

<details>
<summary><strong>IA e chat</strong> (7)</summary>

OmniAiConversation, OmniCitation, OmniMessage, OmniPromptInput, OmniStreamingText, OmniSuggestionChips, OmniThinkingBlock
</details>

## Templates de página

Além dos componentes, o repositório traz **26 páginas prontas**: login, cadastro, 2FA, grid de
usuários, perfis, permissões, dashboard, preços, telas de erro e o **shell da aplicação**
(barra superior + menu lateral recolhível + conteúdo) de que toda aplicação precisa.

Elas são **pontos de partida para copiar e colar**, não um pacote: rode a galeria, clique em
*"Ver código"* e cole no seu projeto. O markup copiável usa apenas componentes e classes CSS
que já vêm no `omni.css`, então funciona como está na sua aplicação (o CI garante isso).

```bash
dotnet run --project src/Omni.Templates/Omni.Templates.Host   # http://localhost:5305
```

→ **[Índice e uso dos templates](src/Omni.Templates/README.md)**

## Para agentes de IA

Agentes de código (Claude Code, Cursor, Copilot, v0) devem ler a superfície gerada, legível por
máquina, em vez de navegar pelo código-fonte dos componentes:

- **[Agent Skill `building-omni-blazor-apps`](.agents/skills/building-omni-blazor-apps/SKILL.md)**: orientação portátil, revelada aos poucos, para escolher componentes, compor telas, alinhar a versão do catálogo e validar a UI gerada. Veja o [guia de instalação manual passo a passo](docs/agent-skill.md) para ChatGPT Desktop/Codex, Claude Code e GitHub Copilot, no escopo do projeto ou pessoal.
- **[`llms.txt`](llms.txt)**: índice curado de todos os componentes (nome, categoria, descrição de uma linha, link para o código).
- **[`llms-full.txt`](llms-full.txt)**: conteúdo completo, com parâmetros, eventos, slots, valores de enums e tokens de tema.
- **[`docs/components.json`](docs/components.json)**: os mesmos dados, estruturados (gerados por `tools/Omni.Blazor.ManifestGen`).
- **[`AGENTS.md`](AGENTS.md)**: roteiro para usar a biblioteca e contribuir com componentes. As regras do Cursor (`.cursor/rules/`) e do Copilot (`.github/copilot-instructions.md`) apontam para ele.
- **Servidor MCP**: ferramentas ao vivo `get_catalog_info`, descoberta de componentes e APIs de configuração tipadas sobre o manifesto. Instale com `dotnet tool install -g AndersonN.Omni.Blazor.Mcp` (já instalou? use `dotnet tool update -g`, pois o manifesto vem embutido e uma ferramenta antiga serve um catálogo antigo). Depois registre com `claude mcp add omni-blazor --scope user -- omni-blazor-mcp` ou com a entrada equivalente em `mcpServers`. Chame `get_catalog_info` primeiro e confira se bate com o pacote NuGet resolvido. Configuração, escopos e solução de problemas: [AGENTS.md](AGENTS.md#mcp-server-live-tools-for-agents).

A skill segue a [especificação aberta de Agent Skills](https://agentskills.io/specification).
ChatGPT Desktop/Codex e Copilot encontram instalações manuais em `.agents/skills/`; o Claude
Code usa `.claude/skills/`. O [guia de instalação](docs/agent-skill.md) traz os comandos de
cópia, verificação, atualização, configuração de projeto novo e a limitação do ChatGPT na web e
no celular. O MCP é o recomendado para consultas pontuais ao vivo, mas a skill também funciona
com os arquivos gerados da mesma versão.

Os três arquivos também são servidos pelo site do showcase, se você preferir buscá-los em vez
de instalar algo. Eles acompanham a `main`, então não os use com um pacote mais antigo:

- <https://afernandes.github.io/Omni.Blazor/llms.txt>
- <https://afernandes.github.io/Omni.Blazor/llms-full.txt>
- <https://afernandes.github.io/Omni.Blazor/components.json>

Se um parâmetro não está em `docs/components.json`, ele não existe. Não invente.

## Temas

Todos os tokens visuais são CSS custom properties:

```css
:root {
  --omni-bg:           oklch(0.985 0.004 60);
  --omni-fg:           oklch(0.18 0.01 60);
  --omni-accent:       #d97706;  /* âmbar por padrão */
  --omni-accent-hover: #f59e0b;
  --omni-radius:       10px;
  /* ...e muitos outros tokens; veja Themes/_tokens.scss */
}
```

Troque a cor de destaque em tempo de execução:

```html
<html data-accent="emerald">  <!-- amber | crimson | emerald | blue | violet | teal | cyan | indigo | fuchsia | lime | orange | rose -->
```

Ou ative o modo escuro:

```html
<html data-theme="dark">  <!-- light | dark | system -->
```

O componente `<OmniAppearanceToggle />` faz as duas coisas, persiste a escolha no `localStorage` e respeita o `prefers-color-scheme`.

## Plataformas suportadas

| Framework      | Status |
|----------------|--------|
| .NET 10 (Blazor Server) | ✅ Alvo principal |
| .NET 10 (Blazor WebAssembly) | ✅ Suportado |
| .NET 10 (Blazor United / híbrido) | ✅ Suportado |

## Exemplos

O repositório traz duas aplicações de referência:

- **`src/Forneria.Demo`**: o showcase de componentes, com landing animada do produto, catálogo pesquisável e hosts Server/WASM.
- **`src/FoodService`**: um exemplo vertical independente, com landing própria, PDV operacional e cardápio digital para o cliente.

Para rodar localmente:

```bash
git clone https://github.com/afernandes/Omni.Blazor.git
cd Omni.Blazor
dotnet run --project src/Forneria.Demo/Forneria.Demo
```

Abra <http://localhost:5253>.

## Como contribuir

Relatos de bugs, pedidos de funcionalidade e PRs são bem-vindos. Veja [CONTRIBUTING.md](CONTRIBUTING.md) e [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Para ajuda de uso, veja [SUPPORT.md](SUPPORT.md). Vulnerabilidades seguem o [SECURITY.md](SECURITY.md).

## Versionamento

As versões seguem o [Versionamento Semântico](https://semver.org/lang/pt-BR/). O histórico de mudanças fica em [CHANGELOG.md](CHANGELOG.md), no formato [Keep a Changelog](https://keepachangelog.com/pt-BR/).

## Licença

Distribuída sob a [Licença MIT](LICENSE). O reset de CSS embutido é derivado do [Bootstrap 5](https://github.com/twbs/bootstrap) (MIT), com o crédito mantido em `Themes/_reset.scss`.
