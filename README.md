<div align="center">

<img src="https://raw.githubusercontent.com/afernandes/Omni.Blazor/main/assets/icon.png" alt="Omni.Blazor" width="96" height="96" />

# Omni.Blazor

### Ship polished business apps in Blazor. Everything you need is MIT-licensed and in one design system.

**223 components** · **one stylesheet, no Bootstrap** · **runtime theming by tokens** · **built for AI coding agents** · **Native AOT compatibility checks**

[![NuGet](https://img.shields.io/nuget/v/AndersonN.Omni.Blazor.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/AndersonN.Omni.Blazor)
[![Downloads](https://img.shields.io/nuget/dt/AndersonN.Omni.Blazor.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/AndersonN.Omni.Blazor)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![CI](https://github.com/afernandes/Omni.Blazor/actions/workflows/ci.yml/badge.svg)](https://github.com/afernandes/Omni.Blazor/actions/workflows/ci.yml)
[![GitHub Pages](https://github.com/afernandes/Omni.Blazor/actions/workflows/pages.yml/badge.svg)](https://afernandes.github.io/Omni.Blazor/)

**[▶ Live showcase](https://afernandes.github.io/Omni.Blazor/)** · **[Quick start](#quick-start)** · **[Compare](#how-it-compares)** · **[For AI agents](#for-ai-agents)** · **[Templates](#page-templates)**

**English** · [Português (Brasil)](https://github.com/afernandes/Omni.Blazor/blob/main/README.pt-BR.md)

</div>

```bash
dotnet add package AndersonN.Omni.Blazor
```

---

## Why Omni.Blazor

Choosing a Blazor library usually means a trade-off. Free libraries often stop at the basics, or keep their agent tooling and templates in a paid tier. Commercial suites have everything, plus a per-developer invoice. **Omni.Blazor gives you the whole application toolkit under MIT**, with a single coherent design language.

### 🧱 The full business-app toolkit, free

DataGrid with inline/CRUD forms, TreeGrid, PivotGrid, Scheduler (day → year views), Gantt, Kanban, workflow and diagram designers, HTML editor, file manager, data import, query builder, dashboards, spreadsheet and report viewer. These are the components that usually decide whether a team buys a suite, and here they are free for commercial use.

### 🎨 A real design system, not a widget bag

Every component shares about **120 `--omni-*` design tokens**. You get light/dark/system modes, **12 accessible accent palettes** and **3 density levels**, and they switch at runtime through a `data-*` attribute on `<html>`. No recompilation, no theme builder, no Bootstrap, no Tailwind, no CSS-in-JS. The whole UI comes from **one stylesheet (~57 KB gzipped)**.

### 🤖 Built for AI coding agents

Omni.Blazor is designed for code written by Claude Code, Cursor, Copilot and Codex. It ships a free **MCP server** (`dotnet tool install -g AndersonN.Omni.Blazor.Mcp`), a portable **Agent Skill**, plus `llms.txt`, `llms-full.txt` and a generated `components.json` manifest. Agents query the real API surface instead of guessing it, and the manifest is regenerated and checked in CI, so it never drifts from the code.

### ✍️ Typed, refactor-safe configuration

The same fluent `Schema<TItem>` API (`DataGridSchema`, `DataFormSchema`, …) configures the DataGrid, DataGridForm, Gantt, Scheduler, Kanban, Chart and Diagram. Lambdas instead of magic strings mean renames are caught by the compiler, and one schema can drive the grid, its edit form and the entity picker.

### ⚡ Production-grade by default

- **Native AOT and trimming**: the library declares `IsAotCompatible`, treats trim warnings as errors, and CI publishes and runs a Linux x64 Native AOT console smoke test covering selected library paths.
- **Tested across real browsers**: 2,400+ component tests, a coverage gate at ≥ 80% lines, and Playwright suites on Chromium for Server and WebAssembly, selected Firefox tests on both hosts, and selected WebKit tests on Server.
- **Accessibility checked in CI**: axe scans, contrast checks and keyboard-first interaction (comboboxes, grids, dialogs) are verified in CI, not just promised.
- **Debuggable**: Source Link, portable PDBs and `.snupkg` let you step into the library.

### 🌍 Global from day one

`AndersonN.Omni.Localization` is a typed, UI-independent i18n core with JSON and PO/Gettext adapters. It covers real CLDR plural rules, global and scoped cultures, RTL and pseudo-locales. Components ship English and pt-BR resources out of the box ([guide](docs/localization.md)).

### 📋 Copy-paste page templates

26 ready-made pages ship alongside the components: app shell, login/2FA, users and roles, dashboards, pricing, error states. Copy them into your app, and CI guarantees they work as-is.

## Signature components

Components you rarely find in a free Blazor library:

| | Component | Why it stands out |
|---|---|---|
| 📊 | **`OmniDataGrid`** | Excel-grade editing: batch edits with validation, reversible drafts, **fill handle**, **rectangular selection**, **TSV paste from Excel**, sticky and grouped rows, horizontal **column virtualization**, and server paging with CSV export |
| 🧾 | **`OmniDataGridForm`** · **`OmniDataForm`** · **`OmniDataFormWizard`** | A complete CRUD screen from one typed schema: grid + generated form + wizard, with reusable calculated fields |
| 🔎 | **`OmniEntityPicker`** | Foreign-key picker with an embedded, searchable grid in a dialog or side panel, fully keyboard operable |
| 🗂️ | **`OmniKanban`** · **`OmniGantt`** · **`OmniScheduler`** | Planning trio with matching edit forms (`…Form`). The Scheduler adds year-planner and year-timeline views, and `OmniRecurrenceEditor` edits recurrence with a localized preview and CRON exchange |
| 🔀 | **`OmniWorkflowDesigner`** · **`OmniDiagramCanvas`** | Infinite canvas with ports, bezier edges, minimap and auto-layout. The workflow designer adds graph validation, undo/redo and a typed property inspector |
| 📁 | **`OmniFileManager`** · **`OmniDataImport`** · **`OmniTransferQueue`** | Provider-backed file explorer, CSV import mapped to a typed schema with validated snapshots, and a transfer queue with progress, cancel and retry |
| 🧮 | **`OmniPivotGrid`** · **`OmniTreeGrid`** · **`OmniSpreadsheet`** · **`OmniReportViewer`** | Analytics and reporting without a suite license |
| 🤖 | **`OmniAiConversation`** + `OmniStreamingText`, `OmniThinkingBlock`, `OmniCitation`, `OmniPromptInput`, `OmniSuggestionChips` | AI chat UI on top of the standard `IChatClient`, plus primitives for your own assistant |
| ⌨️ | **`OmniCommandPalette`** · **`OmniGlobalSearch`** · **`OmniHotkey`** · **`OmniTour`** | Power-user UX: Ctrl+K palette, global search, keyboard shortcuts and guided onboarding tours |
| 🧰 | **`OmniVirtualKeyboard`** · **`OmniSignaturePad`** · **`OmniBarcode`** · **`OmniQRCode`** | Kiosk and POS ready: on-screen keyboard, signatures, barcodes and QR codes |
| 🧩 | **`OmniDiffViewer`** · **`OmniDocumentViewer`** · **`OmniNotificationCenter`** · **`OmniDashboard`** | Side-by-side diffs, sandboxed document preview (text, images, PDF), an in-app inbox, and a dashboard with drag-and-drop and keyboard rearranging |

## By the numbers

| | |
|---|---|
| Components | **221**, across 10 categories ([catalog](#component-catalog)) |
| NuGet packages | **8**: core, AI, Spreadsheet, Reporting, 3 Localization packages, MCP tool |
| Design tokens | **~120** CSS custom properties, 12 accents × light/dark × 3 densities |
| Page templates | **26** copy-paste starters |
| Automated tests | **2,400+** component tests, plus Chromium on both hosts, selected Firefox on both, and selected WebKit on Server |
| Runtime dependencies | No CSS framework, no JS framework; JS modules load lazily per feature |
| License | **MIT**, free for commercial use, no seats, no runtime fees |

## How it compares

### Licensing and tooling

The questions that usually decide the choice: licensing, the heavy components, and agent tooling.

| | **Omni.Blazor** | MudBlazor | Radzen Blazor | Fluent UI Blazor | Telerik / Syncfusion |
|---|:---:|:---:|:---:|:---:|:---:|
| License | **MIT** | MIT | MIT | MIT | Commercial ¹ |
| Free for commercial use | ✅ | ✅ | ✅ | ✅ | 💲 |
| Scheduler, Gantt, PivotGrid, Spreadsheet | ✅ free | ❌ | ✅ free | ❌ | 💲 |
| Official MCP server for coding agents | ✅ free | ❌ ² | 💲 Pro tier | ✅ free | 💲 ³ |

<sub>✅ included · ❌ not in the official package · 💲 requires a paid license or subscription</sub>

<sub>¹ Syncfusion offers a free community license to qualifying small organizations. Blazorise and DevExpress also require a paid license for company use.
² Community-maintained MCP servers exist, but none is official.
³ Telerik's MCP server requires an active subscription; perpetual licenses don't include it.</sub>

<sub>Compiled in December 2026 from each project's public documentation and packages. Libraries evolve fast: if a cell is out of date, please [open an issue](https://github.com/afernandes/Omni.Blazor/issues) and we'll fix it.</sub>

### Component coverage

What ships in each library's **official, free packages**. Third-party add-ons are not counted.

| Capability | **Omni.Blazor** | Radzen Blazor | MudBlazor | Fluent UI Blazor |
|---|:---:|:---:|:---:|:---:|
| DataGrid | ✅ | ✅ | ✅ | ✅ |
| Grid fill handle, rectangular selection, paste from Excel | ✅ | ❌ | ❌ | ❌ |
| Horizontal column virtualization | ✅ | ✅ | ❌ | ❌ |
| CRUD screen generated from a model (grid + form + wizard) | ✅ | ❌ | ❌ | ❌ |
| TreeGrid | ✅ | ◐ hierarchical grid | ❌ | ❌ |
| PivotGrid | ✅ | ✅ | ❌ | ❌ |
| Scheduler | ✅ | ✅ | ❌ | ❌ |
| Recurrence editor | ✅ | ❌ | ❌ | ❌ |
| Gantt | ✅ | ✅ | ❌ | ❌ |
| Kanban | ✅ | ❌ | ❌ | ❌ |
| Workflow / diagram designer | ✅ | ❌ | ❌ | ❌ |
| Spreadsheet | ✅ | ✅ | ❌ | ❌ |
| Report viewer | ✅ | ◐ SSRS only | ❌ | ❌ |
| HTML editor | ✅ | ✅ | ❌ | ❌ |
| File manager | ✅ | ❌ | ❌ | ❌ |
| Data import wizard | ✅ | ❌ | ❌ | ❌ |
| Charts | ✅ | ✅ | ✅ | ❌ |
| Date range picker | ✅ | ✅ | ✅ | ◐ |
| Command palette, guided tour | ✅ | ❌ | ❌ | ❌ |
| On-screen virtual keyboard | ✅ | ✅ | ❌ | ❌ |
| Signature pad, barcode, QR code | ✅ | ✅ | ❌ | ❌ |
| AI chat UI | ✅ | ✅ | ❌ | ❌ |

<sub>✅ included · ◐ partial · ❌ not in the official free package. Commercial suites such as Telerik and Syncfusion cover most of these rows under a paid license.</sub>

### Omni.Blazor and Radzen, side by side

Radzen is the closest free alternative, and it is excellent, so here is a direct comparison.

| | |
|---|---|
| **Omni.Blazor highlights** | Kanban (+ form) · Workflow designer · Diagram canvas · File manager · Data import · Dedicated TreeGrid · DataGridForm / DataForm / wizard / PropertyGrid · Recurrence editor · Command palette · Global search · Hotkeys · Guided tour · Dedicated bottom-sheet component · Mention and tag inputs · Culture picker · Diff viewer · Document viewer · Notification center · Transfer queue · Dashboard layout · AI primitives (streaming text, thinking block, citations, suggestion chips) · Landing-page blocks (hero, bento, masonry, parallax) · Excel-grade grid editing |
| **In both** | DataGrid (including horizontal column virtualization) · Date range picker · Virtual keyboard · PivotGrid · Scheduler · Gantt · Spreadsheet · HTML editor · Charts · AI chat · DataFilter · Tree · Upload / drop zones · Signature pad · Barcode · QR code · Security code · Speech-to-text · Markdown · Splitter · Stepper · Timeline · Carousel |
| **Radzen highlights** | Dedicated gauges (arc, radial, linear) · Financial and specialty charts (candlestick, OHLC, box plot, funnel, pyramid, heatmap, Sankey, treemap, range navigator) · Google Maps · SSRS viewer · Tile layout · Table of contents · TimeSpan picker |
| **Beyond components** | Omni: 12 accents × light/dark × 3 densities from one token set, free MCP server and Agent Skill, 26 free page templates · Radzen: visual Blazor Studio IDE, premium themes and MCP in the paid Pro tier |

<sub>Radzen assessment draws on its MIT repository and public documentation, including [column virtualization](https://blazor.radzen.com/datagrid-column-virtualization), [DateRangePicker](https://blazor.radzen.com/daterangepicker) and [VirtualKeyboard](https://blazor.radzen.com/virtual-keyboard) verified in December 2026. MudBlazor and Fluent UI Blazor are assessed from their public documentation. Shared feature names indicate availability, not identical behavior or performance.</sub>

**Where others still win.** Radzen has a richer charting and gauge set, plus a visual IDE. MudBlazor and Radzen have years of community Q&A and a larger contributor base. Commercial suites offer SLA-backed support. If Material Design or Microsoft Fluent is a hard requirement, MudBlazor or Fluent UI Blazor will fit more naturally. Omni.Blazor targets **.NET 10 only**.

**Who it's for.** Teams building SaaS back-offices, ERPs, internal tools, POS and operational dashboards. If you want suite-level components and a cohesive look without a suite-level bill, Omni.Blazor is for you.

## Packages

| Package | What it adds |
|---|---|
| [`AndersonN.Omni.Blazor`](https://www.nuget.org/packages/AndersonN.Omni.Blazor) | The core components, theme and overlay services (optional packages below) |
| [`AndersonN.Omni.Blazor.Ai`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Ai) | `OmniChatClient` + `OmniAiConversation` over `Microsoft.Extensions.AI.IChatClient` |
| [`AndersonN.Omni.Blazor.Spreadsheet`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Spreadsheet) | `OmniSpreadsheet` (supply your own workbook) |
| [`AndersonN.Omni.Blazor.Reporting`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Reporting) | `OmniReportViewer` (supply an application-owned report source) |
| [`AndersonN.Omni.Localization`](https://www.nuget.org/packages/AndersonN.Omni.Localization) · [`.Json`](https://www.nuget.org/packages/AndersonN.Omni.Localization.Json) · [`.Po`](https://www.nuget.org/packages/AndersonN.Omni.Localization.Po) | Typed i18n core for any .NET app + JSON and PO/Gettext catalogs |
| [`AndersonN.Omni.Blazor.Mcp`](https://www.nuget.org/packages/AndersonN.Omni.Blazor.Mcp) | .NET tool: MCP server that exposes the component catalog to AI agents |

Optional packages reference the core, so match their version to it. `OmniDashboard` ships in the core package.

## Installation

```bash
dotnet add package AndersonN.Omni.Blazor
```

Or via NuGet UI in Visual Studio / Rider. See [Packages](#packages) for the optional add-ons.

### Optional — AI layer

The AI orchestration (`OmniChatClient` + the drop-in `OmniAiConversation`, built on the
standard `Microsoft.Extensions.AI.IChatClient`) ships as a **separate package** so the base
library never forces the AI dependency on consumers who don't use it:

```bash
dotnet add package AndersonN.Omni.Blazor.Ai
```

It references the base package, so installing it pulls in `AndersonN.Omni.Blazor` too. The
streaming-UI primitives (`OmniStreamingText`, `OmniMessage`, `OmniPromptInput`, …) stay in the
base package — only the `IChatClient`-backed orchestration lives in `.Ai`.

> **Security — keep model credentials server-side.** In a Blazor **WebAssembly** app, never
> configure the `IChatClient` with a provider API key on the client (it ships to the browser).
> Point the client at a **server-side proxy / your own backend endpoint** that holds the key.
> In Blazor **Server** the key already lives on the server.

## Quick start

**1) Set up imports and services** in your .NET 10 Blazor app. Add to `_Imports.razor`:

```razor
@using Omni.Blazor
@using Omni.Blazor.Components
@using Omni.Blazor.Models
@using Omni.Blazor.Services
```

Register the component services in `Program.cs`:

```csharp
using Omni.Blazor;

// Before builder.Build():
builder.Services.AddOmniComponents();
```

For interactive WebAssembly with prerendering, register the services on both the server and client hosts.

**2) Reference the stylesheet** (handled automatically by `<OmniTheme>`):

```razor
@* App.razor / _Host.cshtml *@
<head>
    <OmniTheme />
</head>
```

**3) Wrap your shell** with the layout primitives (`MainLayout.razor`):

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
        <OmniPanelMenuSection Label="Main">
            <OmniPanelMenuItem Text="Dashboard" Icon="layout-dashboard" Path="/" />
            <OmniPanelMenuItem Text="Orders"    Icon="package"          Path="/orders" />
        </OmniPanelMenuSection>
    </OmniDrawer>

    <OmniMain>
        @Body
    </OmniMain>
</OmniLayout>

@* Renders dialogs, notifications, tooltips and context menus opened via the services. *@
<OmniOverlayHosts />

@code {
    private OmniDrawer _drawer = null!;
}
```

**4) Use components** anywhere:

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

For reusable, refactor-safe configuration, move the structural API to an immutable schema:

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

The same `DataGridSchema<TItem>` can configure `OmniDataGridForm` and the embedded grid in `OmniEntityPicker`.

### Native AOT and trimming

`Omni.Blazor` declares `IsAotCompatible` and treats trim/AOT diagnostics as build
errors. The CI smoke test exercises selected library paths in a native console executable, not a Native AOT Blazor UI. [.NET 10 Blazor Server does not support Native AOT](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/native-aot?view=aspnetcore-10.0); WebAssembly AOT is a separate compilation mode.

For Native AOT consumers, declare reflection-sensitive workflows with the
typed schemas and disable DataForm auto-generation:

```csharp
DataFormSchema<Contact> schema = DataFormSchema<Contact>.Create(form => form
    .AutoGenerateFields(false)
    .Field(contact => contact.Name)
    .Field(contact => contact.Email));
```

`OmniDataImport` also requires an explicit `.Factory(...)`. Runtime DataForm field
generation remains available to JIT applications, but intentionally fails with an
actionable message when dynamic code isn't supported.

## Component catalog

_223 components — generated from [`docs/components.json`](docs/components.json). Run `dotnet run --project tools/Omni.Blazor.ManifestGen` after changing the public surface._

<details>
<summary><strong>Layout</strong> (34)</summary>

OmniAppBar, OmniAppearanceToggle, OmniAuthLayout, OmniBanner, OmniBento, OmniBentoItem, OmniBrand, OmniBreakpointProvider, OmniCol, OmniContainer, OmniCulturePicker, OmniCultureScope, OmniDrawer, OmniDrawerToggle, OmniFooter, OmniHidden, OmniLayout, OmniMain, OmniMasonry, OmniMediaQuery, OmniPaneHeader, OmniPaneToolbar, OmniParallax, OmniParallaxLayer, OmniRow, OmniSplitAsideLabel, OmniSplitView, OmniSplitter, OmniSplitterPane, OmniStack, OmniSwipeArea, OmniTheme, OmniThemePicker, OmniToolBar
</details>

<details>
<summary><strong>Navigation</strong> (15)</summary>

OmniBreadcrumb, OmniExitPrompt, OmniGlobalSearch, OmniHotkey, OmniMenuBar, OmniMenuBarItem, OmniPagination, OmniPanelMenu, OmniPanelMenuItem, OmniPanelMenuSection, OmniSegmentedControl, OmniStep, OmniStepper, OmniTabItem, OmniTabs
</details>

<details>
<summary><strong>Inputs</strong> (38)</summary>

OmniAutoComplete, OmniCalendar, OmniCheckBox, OmniCheckBoxList, OmniColorPicker, OmniDatePicker, OmniDateRangePicker, OmniEntityPicker, OmniFileUpload, OmniFormField, OmniListBox, OmniLookup, OmniMaskedTextBox, OmniMentionInput, OmniMultiListBox, OmniMultiLookup, OmniMultiSelect, OmniNumeric, OmniPassword, OmniPasswordStrength, OmniPickList, OmniQtyStepper, OmniRadio, OmniRadioGroup, OmniRating, OmniRecurrenceEditor, OmniSecurityCode, OmniSelect, OmniSignaturePad, OmniSlider, OmniSpeechToText, OmniSpeechToTextButton, OmniSwitch, OmniTagInput, OmniTextArea, OmniTextBox, OmniTimePicker, OmniTreeSelect, OmniVirtualKeyboard, OmniVirtualKeyboardScope
</details>

<details>
<summary><strong>Forms</strong> (14)</summary>

OmniCompareValidator, OmniCustomValidator, OmniDataAnnotationValidator, OmniDataForm, OmniDataFormWizard, OmniEmailValidator, OmniForm, OmniLengthValidator, OmniPropertyGrid, OmniRangeValidator, OmniRegexValidator, OmniRequiredValidator, OmniValidationMessage, OmniValidationSummary
</details>

<details>
<summary><strong>Buttons</strong> (8)</summary>

OmniButton, OmniFab, OmniFabMenu, OmniFabMenuItem, OmniScrollToTopButton, OmniSocialButton, OmniSplitButton, OmniToggleButton
</details>

<details>
<summary><strong>Display</strong> (41)</summary>

OmniAccordion, OmniAccordionItem, OmniAlert, OmniAvatar, OmniAvatarGroup, OmniBadge, OmniBarcode, OmniCard, OmniCardBody, OmniCardGroup, OmniCardMedia, OmniCarousel, OmniCarouselItem, OmniChart, OmniChip, OmniDescriptionItem, OmniDescriptionList, OmniDiffViewer, OmniDocumentViewer, OmniEmptyState, OmniIcon, OmniImage, OmniKbd, OmniLabel, OmniLink, OmniMarkdown, OmniNotificationCenter, OmniOptionCard, OmniProgress, OmniProgressCircular, OmniQRCode, OmniResult, OmniSkeleton, OmniSparkline, OmniSpinner, OmniStat, OmniStatGroup, OmniStatusBadge, OmniTimeline, OmniTimelineItem, OmniTransferQueue
</details>

<details>
<summary><strong>Data</strong> (39)</summary>

OmniChat, OmniDataFilter, OmniDataFilterItem, OmniDataGrid, OmniDataGridColumn, OmniDataGridForm, OmniDataImport, OmniDayView, OmniDiagramCanvas, OmniDropZone, OmniDropZoneContainer, OmniDropZoneItem, OmniFileManager, OmniGantt, OmniGanttColumn, OmniGanttForm, OmniHtmlEditor, OmniHtmlEditorButton, OmniKanban, OmniKanbanForm, OmniMonthView, OmniMultiDayView, OmniPivotColumn, OmniPivotGrid, OmniPivotRow, OmniPivotValue, OmniScheduler, OmniSchedulerForm, OmniTree, OmniTreeGrid, OmniTreeGridColumn, OmniTreeItem, OmniTreeLevel, OmniVirtualize, OmniWeekView, OmniWorkflowDesigner, OmniYearPlannerView, OmniYearTimelineView, OmniYearView
</details>

<details>
<summary><strong>Overlays &amp; feedback</strong> (18)</summary>

AlertDialog, ConfirmDialog, OmniBottomSheet, OmniCommandPalette, OmniConfirmPrompt, OmniContextMenuHost, OmniDialogHost, OmniMenu, OmniMenuItem, OmniMenuSeparator, OmniNotificationHost, OmniOverlay, OmniOverlayHosts, OmniPopover, OmniTooltipHost, OmniTour, OmniTourHost, OmniTourStep
</details>

<details>
<summary><strong>Marketing</strong> (4)</summary>

OmniEyebrow, OmniHero, OmniMosaic, OmniMosaicCard
</details>

<details>
<summary><strong>AI &amp; chat</strong> (7)</summary>

OmniAiConversation, OmniCitation, OmniMessage, OmniPromptInput, OmniStreamingText, OmniSuggestionChips, OmniThinkingBlock
</details>

## Page templates

Beyond the components, the repo ships **26 ready-made pages** — login, register, 2FA,
users grid, roles, permissions, dashboard, pricing, error states, and the **app shell**
(top bar + collapsible sidebar + content) that every app needs.

They are **copy-paste starters**, not a package: run the gallery, hit *"Ver código"*, paste
into your project. The copyable markup only uses components plus CSS classes that ship in
`omni.css`, so it works as-is in your app (enforced in CI).

```bash
dotnet run --project src/Omni.Templates/Omni.Templates.Host   # http://localhost:5305
```

→ **[Template index and usage](src/Omni.Templates/README.md)**

## For AI agents

Coding agents (Claude Code, Cursor, Copilot, v0) should read the generated,
machine-readable surface instead of browsing component source:

- **[`building-omni-blazor-apps` Agent Skill](.agents/skills/building-omni-blazor-apps/SKILL.md)** — portable, progressively disclosed guidance for choosing components, composing application screens, matching the catalog version, and validating generated UI. See the [step-by-step manual installation guide](docs/agent-skill.md) for ChatGPT Desktop/Codex, Claude Code, and GitHub Copilot, at project or personal scope.
- **[`llms.txt`](llms.txt)** — curated index of every component (name, category, one-line description, source link).
- **[`llms-full.txt`](llms-full.txt)** — full dump: parameters, events, slots, enum values and theme tokens.
- **[`docs/components.json`](docs/components.json)** — the same data, structured (generated by `tools/Omni.Blazor.ManifestGen`).
- **[`AGENTS.md`](AGENTS.md)** — runbook for using the library and contributing components. Cursor (`.cursor/rules/`) and Copilot (`.github/copilot-instructions.md`) rules point here.
- **MCP server** — live `get_catalog_info`, component discovery, and typed configuration API tools over the manifest. Install with `dotnet tool install -g AndersonN.Omni.Blazor.Mcp` (already installed? `dotnet tool update -g` — the manifest is baked in, so an old tool serves an old catalog), then register it with `claude mcp add omni-blazor --scope user -- omni-blazor-mcp` or the equivalent `mcpServers` entry. Call `get_catalog_info` first and match it to the resolved NuGet package. Setup, scopes and troubleshooting: [AGENTS.md](AGENTS.md#mcp-server-live-tools-for-agents).

The skill follows the open [Agent Skills specification](https://agentskills.io/specification).
ChatGPT Desktop/Codex and Copilot discover manual installations from `.agents/skills/`;
Claude Code uses `.claude/skills/`. The [installation guide](docs/agent-skill.md) includes
copy commands, verification, updates, new-project setup, and the ChatGPT web/mobile
limitation. MCP is recommended for focused live queries, but the skill also works with
version-matched generated files.

All three files are also served from the showcase site, if you would rather fetch them
than install anything — they track `main`, so do not use them for an older package:

- <https://afernandes.github.io/Omni.Blazor/llms.txt>
- <https://afernandes.github.io/Omni.Blazor/llms-full.txt>
- <https://afernandes.github.io/Omni.Blazor/components.json>

If a parameter is not in `docs/components.json`, it does not exist — don't invent it.

## Theming

All visual tokens are CSS custom properties:

```css
:root {
  --omni-bg:           oklch(0.985 0.004 60);
  --omni-fg:           oklch(0.18 0.01 60);
  --omni-accent:       #d97706;  /* amber by default */
  --omni-accent-hover: #f59e0b;
  --omni-radius:       10px;
  /* ...80+ tokens; see Themes/_tokens.scss */
}
```

Swap accents at runtime:

```html
<html data-accent="emerald">  <!-- amber | crimson | emerald | blue | violet | teal | cyan | indigo | fuchsia | lime | orange | rose -->
```

Or set dark mode:

```html
<html data-theme="dark">  <!-- light | dark | system -->
```

The `<OmniAppearanceToggle />` component does both, persists to `localStorage`, and respects `prefers-color-scheme`.

## Supported targets

| Framework      | Status |
|----------------|--------|
| .NET 10 (Blazor Server) | ✅ Primary target |
| .NET 10 (Blazor WebAssembly) | ✅ Supported |
| .NET 10 (Blazor United / hybrid) | ✅ Supported |

## Examples

The repository ships two reference apps:

- **`src/Forneria.Demo`** — the default component showcase, with an animated product landing, searchable catalog and Server/WASM hosts.
- **`src/FoodService`** — an independent vertical sample with its own landing, operational POS and customer-facing digital menu.

To run locally:

```bash
git clone https://github.com/afernandes/Omni.Blazor.git
cd Omni.Blazor
dotnet run --project src/Forneria.Demo/Forneria.Demo
```

Open <http://localhost:5253>.

## Contributing

Bug reports, feature requests and PRs are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). For usage help, see [SUPPORT.md](SUPPORT.md). Vulnerability reports follow [SECURITY.md](SECURITY.md).

## Versioning

Releases follow [Semantic Versioning](https://semver.org). The changelog lives at [CHANGELOG.md](CHANGELOG.md) and is authored in the [Keep a Changelog](https://keepachangelog.com) format.

## License

Released under the [MIT License](LICENSE). The bundled CSS reset is forked from [Bootstrap 5](https://github.com/twbs/bootstrap) (MIT) — credit kept in `Themes/_reset.scss`.
