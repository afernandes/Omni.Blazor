using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class PlaygroundBrowserTests(BrowserFixture fixture)
{
    private async Task<ILocator> OpenAsync(IBrowserContext context)
    {
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/playground");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page.GetByTestId("catalog-playground");
    }

    private static async Task SelectAsync(ILocator panel, string name)
    {
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Componente", Exact = true }).SelectOptionAsync("Omni" + name);
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex($"^<Omni{name}(?: |>)"));
    }

    [Theory]
    [InlineData("ListBox")]
    [InlineData("MultiListBox")]
    [InlineData("RadioGroup")]
    public async Task Select_CityControl_UpdatesSnippetAndRestoresSelection(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        var code = panel.GetByRole(AriaRole.Textbox, new() { Name = "Trecho Razor" });
        var initial = await code.InputValueAsync();
        await preview.GetByText("Recife", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Recife");
        if (name == "MultiListBox")
        {
            await preview.GetByText("Manaus", new() { Exact = true }).ClickAsync();
            await Expect(panel.Locator("output")).ToContainTextAsync("Recife,Manaus");
        }
        Assert.NotEqual(initial, await code.InputValueAsync());
        if (name == "RadioGroup")
        {
            await panel.Locator("[data-parameter=ReadOnly] input").CheckAsync();
            var selected = preview.GetByRole(AriaRole.Radio, new() { Name = "Recife" });
            await Expect(selected).ToBeCheckedAsync();
            await Expect(preview.GetByRole(AriaRole.Radio, new() { Name = "Manaus" })).ToBeDisabledAsync();
            await selected.PressAsync("ArrowDown");
            await Expect(selected).ToBeCheckedAsync();
        }
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("");
        await Expect(code).ToHaveValueAsync(initial);
    }

    [Fact]
    public async Task Edit_DataViews_UpdatesTotalsComparisonAndTimeline()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "PivotGrid");
        await Expect(preview).ToContainTextAsync("Recife");
        await Expect(preview).ToContainTextAsync("35");
        await panel.Locator("[data-parameter=ShowColumnTotals] input").UncheckAsync();
        await Expect(preview.GetByText("35", new() { Exact = true })).ToHaveCountAsync(0);
        await SelectAsync(panel, "Timeline");
        await Expect(preview).ToContainTextAsync("Em transporte");
        await panel.Locator("[data-parameter=Orientation] select").SelectOptionAsync("Horizontal");
        await Expect(preview.Locator("[class*='horizontal']").First).ToBeAttachedAsync();
        await SelectAsync(panel, "DiffViewer");
        var after = panel.Locator("[data-parameter=After] input");
        await after.FillAsync("Pedido cancelado");
        await after.PressAsync("Tab");
        await Expect(preview).ToContainTextAsync("cancelado");
    }

    [Fact]
    public async Task Edit_Collections_RejectsInvalidValuesAndRefreshesData()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var code = panel.GetByRole(AriaRole.Textbox, new() { Name = "Trecho Razor" });
        await SelectAsync(panel, "Sparkline");
        var points = panel.Locator("[data-editor=series] input");
        var apply = panel.GetByRole(AriaRole.Button, new() { Name = "Aplicar pontos" });
        await points.FillAsync("3,5; -2; 8");
        await apply.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("3 pontos");
        var valid = await code.InputValueAsync();
        Assert.Contains("3.5, -2, 8", valid);
        foreach (var invalid in new[] { "1", "2;NaN", "3;;5", "0;1000001" })
        {
            await points.FillAsync(invalid);
            await apply.ClickAsync();
            await Expect(panel.GetByRole(AriaRole.Alert)).ToContainTextAsync("últimos dados válidos");
            await Expect(code).ToHaveValueAsync(valid);
        }
        await SelectAsync(panel, "PivotGrid");
        var units = panel.Locator("[data-editor=orders] input").First;
        await units.FillAsync("22");
        await units.PressAsync("Tab");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("45");
        Assert.Contains("22)", await code.InputValueAsync());
        await units.FillAsync("-1");
        await units.PressAsync("Tab");
        await Expect(units).ToHaveValueAsync("22");
        await Expect(panel.GetByRole(AriaRole.Alert)).ToContainTextAsync("9999");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(units).ToHaveValueAsync("12");
    }

    [Fact]
    public async Task Click_EventHistory_KeepsFiveAndClearsOnRequest()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Button");
        var history = panel.Locator("[data-editor=events]");
        await history.Locator("summary").ClickAsync();
        for (var i = 0; i < 6; i++) await panel.Locator(".preview button").ClickAsync();
        await Expect(history.Locator("li")).ToHaveCountAsync(5);
        await Expect(history.Locator("li").First).ToContainTextAsync("OnClick · 2");
        await history.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(history.Locator("li")).ToHaveCountAsync(0);
        await SelectAsync(panel, "ListBox");
        await panel.Locator(".preview").GetByText("Recife").ClickAsync();
        await Expect(history.Locator("li")).ToContainTextAsync(new[] { "ValueChanged · Recife" });
        await SelectAsync(panel, "MultiListBox");
        await Expect(history.Locator("li")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("ListBox", 2)]
    [InlineData("MultiListBox", 4)]
    public async Task Navigate_ZoomedList_ExposesFocusAndSelection(string name, int zoom)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await panel.Page.SetViewportSizeAsync(1280, 960);
        await SelectAsync(panel, name);
        await panel.Page.EvaluateAsync("factor => document.documentElement.style.zoom = factor", zoom);
        var list = panel.Locator(".preview").GetByRole(AriaRole.Listbox, new() { Name = "Cidades" });
        await list.FocusAsync();
        await list.PressAsync("Home");
        var first = list.GetByRole(AriaRole.Option, new() { Name = "Recife" });
        var id = await first.GetAttributeAsync("id");
        Assert.False(string.IsNullOrWhiteSpace(id));
        await Expect(list).ToHaveAttributeAsync("aria-activedescendant", id);
        await list.PressAsync("Enter");
        await Expect(first).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(list).ToBeFocusedAsync();
        Assert.Contains("Recife", await list.AriaSnapshotAsync());
        await panel.Locator("[data-parameter=ReadOnly] input").CheckAsync();
        await Expect(list).ToHaveAttributeAsync("aria-readonly", "true");
        await list.PressAsync("End");
        await list.PressAsync("Enter");
        var last = list.GetByRole(AriaRole.Option, new() { Name = "Fortaleza" });
        await Expect(list).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await Expect(last).ToHaveAttributeAsync("aria-selected", "false");
        await list.PressAsync("Tab");
        await Expect(list).Not.ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("Password", "Value")]
    [InlineData("PasswordStrength", "Password")]
    public async Task Edit_Password_DoesNotEchoInputInCodeOrStatus(string name, string field)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var input = panel.Locator($"[data-parameter={field}] input");
        await Expect(input).ToHaveAttributeAsync("type", "password");
        await input.FillAsync("Ficticia!928");
        await Expect(panel.Locator(".preview input").First).ToHaveValueAsync("Ficticia!928");
        Assert.DoesNotContain("Ficticia", await panel.GetByRole(AriaRole.Textbox, new() { Name = "Trecho Razor" }).InputValueAsync());
        await Expect(panel.Locator("output")).Not.ToContainTextAsync("Ficticia");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(input).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Select_TagsAndPeriod_ReportsEvents()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "TagInput");
        var tags = panel.Locator("#play-tags");
        await tags.FillAsync("Entrega");
        await tags.PressAsync("Enter");
        await Expect(panel.Locator("output")).ToContainTextAsync("Marcadores selecionados = 1");
        await SelectAsync(panel, "SegmentedControl");
        await panel.Locator(".preview").GetByText("Semana").ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Semana");
    }

    [Fact]
    public async Task Edit_LayoutSamples_ShowsNavigationTitleAndColumns()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Breadcrumb");
        await Expect(preview.GetByRole(AriaRole.Link, new() { Name = "Catálogo" })).ToHaveAttributeAsync("href", "showcase");
        await Expect(preview).ToContainTextAsync("Detalhes");
        await SelectAsync(panel, "PaneHeader");
        await panel.Locator("[data-parameter=Title] input").FillAsync("Entradas");
        await Expect(preview).ToContainTextAsync("Entradas");
        await SelectAsync(panel, "Bento");
        await panel.Locator("[data-parameter=Columns] input").FillAsync("1");
        var first = preview.GetByText("Pedidos", new() { Exact = true });
        var last = preview.GetByText("Estoque", new() { Exact = true });
        await Expect(panel.Locator("output")).ToContainTextAsync("Columns · 1");
        Assert.True((await first.BoundingBoxAsync())!.Y < (await last.BoundingBoxAsync())!.Y);
    }

    [Fact]
    public async Task Render_DataComponents_FiltersSchedulesAndVirtualizes()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Kanban");
        await Expect(preview).ToContainTextAsync("Conferir estoque");
        await preview.Locator("input").First.FillAsync("Emitir");
        await Expect(preview).Not.ToContainTextAsync("Conferir estoque");
        await Expect(preview).ToContainTextAsync("Emitir nota");
        await SelectAsync(panel, "Gantt");
        await Expect(preview).ToContainTextAsync("Planejamento");
        await panel.Locator("[data-parameter=ZoomLevel] select").SelectOptionAsync("Week");
        await Expect(preview).ToContainTextAsync("Entrega");
        await SelectAsync(panel, "Virtualize");
        await Expect(preview).ToContainTextAsync("Produto 0001");
        await Expect(preview).Not.ToContainTextAsync("Produto 1000");
        await preview.EvaluateAsync("""
            root => {
                const scroller = [...root.querySelectorAll('*')].find(el => el.scrollHeight > el.clientHeight + 500);
                scroller.scrollTop = scroller.scrollHeight;
            }
            """);
        await Expect(preview).ToContainTextAsync("Produto 1000");
    }

    [Fact]
    public async Task Edit_SuggestionsAndVolume_RetainsValidDataAndResets()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var code = panel.GetByRole(AriaRole.Textbox, new() { Name = "Trecho Razor" });
        await SelectAsync(panel, "TagInput");
        var suggestions = panel.Locator("[data-editor=suggestions]");
        await suggestions.Locator("input").FillAsync("Norte; Sul; norte");
        await suggestions.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Suggestions · 2");
        var valid = await code.InputValueAsync();
        Assert.Contains("Norte", valid);
        await suggestions.Locator("input").FillAsync("Norte;;Sul");
        await suggestions.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(panel.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await Expect(code).ToHaveValueAsync(valid);
        await SelectAsync(panel, "Virtualize");
        await panel.Locator("[data-editor=volume] select").SelectOptionAsync("100");
        await Expect(panel.Locator("output")).ToContainTextAsync("Items · 100");
        Assert.Contains("Products[..100]", await code.InputValueAsync());
        await Expect(panel.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await SelectAsync(panel, "Kanban");
        await panel.Locator(".preview").GetByText("Emitir nota").First.ClickAsync();
        await Expect(panel.Locator("[data-editor=events] li")).ToContainTextAsync("CardClick · Emitir nota");
        await SelectAsync(panel, "SegmentedControl");
        await panel.Locator(".preview").GetByText("Semana").ClickAsync();
        await Expect(panel.Locator("[data-editor=events] li")).ToContainTextAsync("ValueChanged · Semana");
    }

    [Fact]
    public async Task Navigate_Suggestions_AnnouncesActiveOptionAndClearsReferenceOnEscape()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "TagInput");
        var input = panel.Locator("#play-tags");
        await input.FocusAsync();
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
        await input.PressAsync("ArrowDown");
        var option = panel.Locator(".preview").GetByRole(AriaRole.Option, new() { Name = "Curitiba" });
        await Expect(option).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(input).ToHaveAttributeAsync("aria-activedescendant", (await option.GetAttributeAsync("id"))!);
        await input.PressAsync("Escape");
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(input).ToBeFocusedAsync();
        Assert.Null(await input.GetAttributeAsync("aria-activedescendant"));
        await Expect(panel.Locator(".preview [role=listbox]")).ToHaveCountAsync(0);
        await SelectAsync(panel, "Password");
        var toggle = panel.Locator(".preview button");
        await toggle.PressAsync("Space");
        await Expect(toggle).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(panel.Locator("#play-password")).ToHaveAttributeAsync("type", "text");
        await toggle.PressAsync("Space");
        await Expect(panel.Locator("#play-password")).ToHaveAttributeAsync("type", "password");
    }

    [Theory]
    [InlineData("Form")]
    [InlineData("FormField")]
    [InlineData("ValidationSummary")]
    public async Task Submit_EmptyThenCorrectedName_ReportsValidation(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        var submit = preview.GetByRole(AriaRole.Button, new() { Name = "Validar" });
        await submit.ClickAsync();
        await Expect(preview).ToContainTextAsync("Informe o nome.");
        await Expect(panel.Locator("output")).ToContainTextAsync("OnInvalidSubmit");
        await preview.GetByRole(AriaRole.Textbox).FillAsync("Ana");
        await submit.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("OnValidSubmit · Ana");
        await Expect(preview).Not.ToContainTextAsync("Informe o nome.");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(preview.GetByRole(AriaRole.Textbox)).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Activate_OverlayActions_ConfirmsOnlyMatchingInput()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Menu");
        await preview.GetByText("Arquivar").ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Arquivado");
        await SelectAsync(panel, "Popover");
        await preview.GetByText("Ações").ClickAsync();
        var action = panel.Page.GetByText("Arquivar", new() { Exact = true });
        await action.ClickAsync();
        await Expect(action).ToBeHiddenAsync();
        await panel.Locator("[data-parameter=CloseOnContentClick] input").UncheckAsync();
        await preview.GetByText("Ações").ClickAsync();
        await action.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Arquivado");
        await Expect(action).ToBeVisibleAsync();
        await action.PressAsync("Escape");
        await SelectAsync(panel, "ConfirmPrompt");
        var input = preview.GetByRole(AriaRole.Textbox);
        var confirm = preview.GetByRole(AriaRole.Button, new() { Name = "Confirmar" });
        await input.FillAsync("arquivar");
        await Expect(confirm).ToBeDisabledAsync();
        await input.FillAsync("ARQUIVAR");
        await confirm.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Arquivado");
    }

    [Fact]
    public async Task Navigate_PanelsAndTabs_SynchronizesIndexAndExpansion()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Tabs");
        await preview.GetByText("Entrega", new() { Exact = true }).ClickAsync();
        await Expect(preview.GetByText("Saiu para entrega")).ToBeVisibleAsync();
        await Expect(panel.Locator("[data-parameter=ActiveIndex] input")).ToHaveValueAsync("1");
        await SelectAsync(panel, "Accordion");
        await preview.GetByText("Resumo").ClickAsync();
        await Expect(preview.GetByText("Pedido recebido")).ToBeVisibleAsync();
        await preview.GetByText("Entrega", new() { Exact = true }).ClickAsync();
        await Expect(preview.GetByText("Saiu para entrega")).ToBeVisibleAsync();
        await Expect(preview.GetByRole(AriaRole.Button, new() { Name = "Resumo" })).ToHaveAttributeAsync("aria-expanded", "false");
        await SelectAsync(panel, "Splitter");
        await panel.Page.SetViewportSizeAsync(640, 850);
        await Expect(preview.GetByText("Resumo")).ToBeVisibleAsync();
        var panes = preview.Locator(".omni-splitter-pane");
        await panes.First.FocusAsync();
        await panel.Page.Keyboard.PressAsync("Tab");
        await Expect(preview.GetByRole(AriaRole.Separator)).ToBeFocusedAsync();
        await panel.Page.Keyboard.PressAsync("Tab");
        await Expect(panes.Last).ToBeFocusedAsync();
        await Expect(preview.GetByText("Pedido recebido")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Render_Visualizations_ShowsGraphAndMetrics()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "DiagramCanvas");
        await Expect(preview.GetByText("Pedido recebido", new() { Exact = true }).First).ToBeVisibleAsync();
        await Expect(preview.GetByText("Entrega", new() { Exact = true }).First).ToBeVisibleAsync();
        await SelectAsync(panel, "StatGroup");
        await Expect(preview).ToContainTextAsync("46");
        await Expect(preview).ToContainTextAsync("39");
    }

    [Fact]
    public async Task Edit_TypedSeriesAndTemplate_PreservesValidDataAndTracksCallbacks()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Chart");
        await panel.Locator("[data-editor=chart] select").SelectOptionAsync("Line");
        var points = panel.Locator("[data-editor=series] input");
        var apply = panel.GetByRole(AriaRole.Button, new() { Name = "Aplicar pontos" });
        await points.FillAsync("27; 42; 93");
        await apply.ClickAsync();
        await Expect(preview.Locator("table")).ToContainTextAsync("93");
        await points.FillAsync("0; NaN");
        await apply.ClickAsync();
        await Expect(panel.GetByRole(AriaRole.Alert)).ToContainTextAsync("ponto 2");
        await Expect(preview.Locator("table")).ToContainTextAsync("93");
        await SelectAsync(panel, "Virtualize");
        await panel.Locator("[data-editor=template] input").CheckAsync();
        await Expect(preview.Locator("strong").First).ToHaveTextAsync("Produto 0001");
        await SelectAsync(panel, "Tabs");
        await preview.GetByText("Entrega", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("ActiveIndexChanged · 1");
    }

    [Fact]
    public async Task Switch_PendingCopy_DiscardsOldResultAndPreservesViewSettings()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Tabs");
        await preview.GetByText("Entrega", new() { Exact = true }).ClickAsync();
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Prévia", Exact = true }).SelectOptionAsync("dark");
        await Expect(preview).ToHaveAttributeAsync("data-theme", "dark");
        await Expect(preview.GetByText("Saiu para entrega")).ToBeVisibleAsync();
        await panel.Page.EvaluateAsync("""
            () => Object.defineProperty(navigator, "clipboard", {
                configurable: true,
                value: { writeText: () => new Promise(resolve => { window.finishCopy = resolve; }) }
            })
            """);
        await panel.GetByText("Copiar Razor", new() { Exact = true }).ClickAsync();
        await panel.Page.WaitForFunctionAsync("() => typeof window.finishCopy === 'function'");
        await SelectAsync(panel, "Button");
        await panel.Page.EvaluateAsync("() => window.finishCopy()");
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Prévia", Exact = true }).SelectOptionAsync("light");
        await Expect(preview).ToHaveAttributeAsync("data-theme", "light");
        await Expect(panel.Locator("output")).ToHaveTextAsync("");
        await preview.GetByRole(AriaRole.Button).First.ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnClick · 1");
        await SelectAsync(panel, "Tabs");
        await Expect(preview).ToHaveAttributeAsync("data-theme", "light");
        await Expect(preview.GetByText("Pedido recebido")).ToBeVisibleAsync();
        await Expect(panel.Locator("[data-editor=events] li")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edit_FabPreview_ContainsFloatingButtonAndRestoresAction()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Fab");
        var preview = panel.Locator(".preview");
        var action = preview.GetByRole(AriaRole.Button);
        await panel.Locator("[data-parameter=Text] input").FillAsync("Criar");
        await Expect(action).ToHaveAccessibleNameAsync("Criar");
        await panel.Locator(".tools input[type=range]").FillAsync("320");
        foreach (var position in new[] { "TopLeft", "BottomRight", "Static" })
        {
            await panel.Locator("[data-parameter=Position] select").SelectOptionAsync(position);
            await Expect(action).ToBeVisibleAsync();
            Assert.True(await preview.EvaluateAsync<bool>("""
                el => {
                    const box = el.getBoundingClientRect();
                    const button = el.querySelector('button').getBoundingClientRect();
                    return button.left >= box.left && button.right <= box.right &&
                           button.top >= box.top && button.bottom <= box.bottom;
                }
                """));
        }
        await action.PressAsync("Enter");
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnClick · 1");
        await panel.Locator("[data-parameter=Disabled] input").CheckAsync();
        await Expect(action).ToBeDisabledAsync();
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(action).ToHaveAccessibleNameAsync("Novo pedido");
        await Expect(action).ToBeEnabledAsync();
    }

    [Fact]
    public async Task Toggle_FabMenuPreview_SynchronizesOpenAndRespectsCloseOptions()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "FabMenu");
        var trigger = panel.Locator(".preview .omni-fab-trigger");
        var open = panel.Locator("[data-parameter=Open] input");
        await trigger.PressAsync("Enter");
        await Expect(open).ToBeCheckedAsync();
        await panel.Locator("[data-parameter=CloseOnItemClick] input").UncheckAsync();
        await Expect(open).Not.ToBeCheckedAsync();
        await open.CheckAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await panel.Locator(".preview .omni-fab-item-btn").First.ClickAsync();
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("Pedidos selecionados");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await trigger.PressAsync("Escape");
        await Expect(open).Not.ToBeCheckedAsync();
        await Expect(panel.Locator(".preview [role=menu]")).ToHaveCountAsync(0);

        await panel.Locator("[data-parameter=CloseOnEsc] input").UncheckAsync();
        await trigger.ClickAsync();
        await Expect(open).ToBeCheckedAsync();
        await trigger.PressAsync("Escape");
        await panel.Locator(".preview .omni-fab-item-btn").Last.ClickAsync();
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("Lista atualizada");
        await Expect(open).ToBeCheckedAsync();
    }

    [Fact]
    public async Task Click_FabMenuItemPreview_UpdatesLabelAndClosesAfterSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "FabMenuItem");
        var trigger = panel.Locator(".preview .omni-fab-trigger");
        var item = panel.Locator(".preview .omni-fab-item-btn");
        await panel.Locator("[data-parameter=Text] input").FillAsync("Entregas");
        await panel.Locator("[data-parameter=Disabled] input").CheckAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(item).ToBeDisabledAsync();
        await panel.Locator("[data-parameter=Disabled] input").UncheckAsync();
        await Expect(item).ToBeEnabledAsync();
        await Expect(item).ToHaveAccessibleNameAsync("Entregas");
        await item.PressAsync("Enter");
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("OnClick · 1");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Scroll_ButtonPreview_ReturnsOnlyTheSampleListToTop()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "ScrollToTopButton");
        var list = panel.Locator("#playground-orders");
        var top = panel.Locator(".preview button");
        await Expect(panel.Locator("[data-parameter=ScrollContainerSelector] input")).Not.ToBeEditableAsync();
        await panel.Locator("[data-parameter=ShowAfterPx] input").FillAsync("10000");
        await list.PressAsync("End");
        await Expect(list.Locator("p").Last).ToBeInViewportAsync();
        await Expect(top).ToHaveAttributeAsync("aria-hidden", "true");
        await panel.Locator("[data-parameter=ShowAfterPercent] input").FillAsync("0.5");
        await list.PressAsync("Home");
        await Expect(list.Locator("p").First).ToBeInViewportAsync();
        await list.PressAsync("End");
        await Expect(top).ToHaveAttributeAsync("aria-hidden", "false");
        await top.ClickAsync();
        await Expect(list.Locator("p").First).ToBeInViewportAsync();
        await Expect(top).ToHaveAttributeAsync("aria-hidden", "true");
    }

    [Fact]
    public async Task Click_SocialButtonPreview_RecordsProviderWithoutNavigation()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "SocialButton");
        var url = panel.Page.Url;
        await panel.Locator("[data-parameter=Provider] select").SelectOptionAsync("GitHub");
        var button = panel.Locator(".preview button");
        await button.ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnClick · GitHub");
        await panel.Locator("[data-parameter=Compact] input").CheckAsync();
        await panel.Locator("[data-parameter=AriaLabel] input").FillAsync("Acessar com GitHub");
        await Expect(button).ToHaveAccessibleNameAsync("Acessar com GitHub");
        await panel.Locator("[data-parameter=Disabled] input").CheckAsync();
        await Expect(button).ToBeDisabledAsync();
        Assert.Equal(url, panel.Page.Url);
        Assert.Single(context.Pages);
    }

    [Fact]
    public async Task Click_SplitButtonPreview_DistinguishesPrimaryAndMenuActions()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "SplitButton");
        var preview = panel.Locator(".preview");
        var primary = preview.Locator(".omni-split-btn-primary");
        var toggle = preview.Locator(".omni-split-btn-chevron");
        await primary.ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnClick · 1");
        await toggle.PressAsync("Enter");
        await panel.Page.GetByText("Atualizar", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("Lista atualizada");
        await panel.Locator("[data-parameter=Loading] input").CheckAsync();
        await Expect(primary).ToBeDisabledAsync();
        await Expect(toggle).ToBeDisabledAsync();
    }

    [Fact]
    public async Task Click_HeroPreview_TogglesEditedDetailsAndResetsState()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Hero");
        var preview = panel.Locator(".preview");
        await panel.Locator("[data-parameter=Title] input").FillAsync("Entrega expressa");
        await Expect(preview.Locator(".omni-hero-title")).ToHaveTextAsync("Entrega expressa");
        await panel.GetByLabel("Conteúdo", new() { Exact = true }).FillAsync("<b>Hoje</b>");
        await Expect(preview).Not.ToContainTextAsync("Hoje");
        var button = preview.GetByRole(AriaRole.Button);
        await button.ClickAsync();
        await Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(preview).ToContainTextAsync("<b>Hoje</b>");
        await Expect(preview.Locator("b")).ToHaveCountAsync(0);
        Assert.Contains("&lt;b&gt;Hoje", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await button.ClickAsync();
        await Expect(preview).Not.ToContainTextAsync("Hoje");
        await button.ClickAsync();
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(button).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(preview).ToContainTextAsync("Pedidos em um só lugar");
    }

    [Fact]
    public async Task Apply_MosaicPreview_PreservesValidTilesAndHighlightsOnlyTheFirst()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Mosaic");
        var preview = panel.Locator(".preview");
        var tiles = preview.Locator(".omni-mosaic-card");
        var input = panel.Locator("[data-editor=collection] input");
        var apply = panel.GetByRole(AriaRole.Button, new() { Name = "Aplicar lista" });
        await input.FillAsync("Recife; <b>Sul</b>; recife");
        await apply.ClickAsync();
        await Expect(tiles).ToHaveCountAsync(2);
        await panel.Locator("[data-editor=template] input").CheckAsync();
        await Expect(preview.Locator(".omni-mosaic-card-featured")).ToHaveTextAsync("Recife");
        await Expect(preview.Locator("b")).ToHaveCountAsync(0);
        var snippet = panel.Locator("textarea[readonly]").Last;
        var valid = await snippet.InputValueAsync();
        Assert.Contains("&lt;b&gt;Sul", valid);
        Assert.Contains("Featured", valid);
        await input.FillAsync("Natal;;Recife");
        await apply.ClickAsync();
        await Expect(panel).ToContainTextAsync("Informe de 1 a 12 itens");
        await Expect(tiles).ToHaveCountAsync(2);
        await Expect(snippet).ToHaveValueAsync(valid);
    }

    [Fact]
    public async Task Edit_MosaicCardPreview_AppliesVariantsOnlyToEditedCard()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "MosaicCard");
        var tiles = panel.Locator(".preview .omni-mosaic-card");
        await panel.Locator("[data-parameter=Name] input").FillAsync("Retiradas");
        await panel.Locator("[data-parameter=Meta] input").FillAsync("Amanhã");
        await panel.Locator("[data-parameter=Featured] input").CheckAsync();
        await panel.Locator("[data-parameter=Wide] input").CheckAsync();
        await Expect(tiles.First).ToContainTextAsync("Retiradas");
        await Expect(tiles.First).ToContainTextAsync("Amanhã");
        await Expect(panel.Locator(".preview .omni-mosaic-card-featured.omni-mosaic-card-wide")).ToHaveCountAsync(1);
        await Expect(tiles.Last).ToContainTextAsync("Entregas");
        Assert.Contains("Wide=\"true\"", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
    }

    [Fact]
    public async Task Navigate_CarouselItemPreview_KeepsEditedContentUntilReset()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "CarouselItem");
        var preview = panel.Locator(".preview");
        await panel.GetByLabel("Conteúdo", new() { Exact = true }).FillAsync("Pedido aceito");
        await Expect(preview.GetByText("Pedido aceito")).ToBeVisibleAsync();
        await preview.GetByRole(AriaRole.Button, new() { Name = "Próxima etapa" }).PressAsync("Enter");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Etapa 2 de 3");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Etapa anterior" }).PressAsync("Enter");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Etapa 1 de 3");
        await Expect(preview.GetByText("Pedido aceito")).ToBeVisibleAsync();
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(preview.GetByText("Pedido recebido")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Edit_StepPreview_UpdatesHeaderAndPreservesNavigation()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Step");
        var preview = panel.Locator(".preview");
        await panel.Locator("[data-parameter=Title] input").FillAsync("Retirada");
        await panel.GetByLabel("Conteúdo", new() { Exact = true }).FillAsync("Confira a loja");
        await panel.Locator("[data-parameter=Disabled] input").CheckAsync();
        var delivery = preview.Locator(".omni-stepper-compact-dot").Nth(1);
        await Expect(delivery).ToBeDisabledAsync();
        await Expect(preview.Locator(".omni-stepper-head")).ToContainTextAsync("Retirada");
        await panel.Locator("[data-parameter=Disabled] input").UncheckAsync();
        await Expect(delivery).ToBeEnabledAsync();
        await preview.GetByRole(AriaRole.Button, new() { Name = "Avançar" }).PressAsync("Enter");
        await Expect(preview.Locator(".omni-stepper-body")).ToContainTextAsync("Confira a loja");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Etapa 2 de 2");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Voltar" }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("Etapa 1 de 2");
    }

    [Fact]
    public async Task Search_NavigationPreview_CancelsObsoleteQueryAndNavigatesOnlyWhenEnabled()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "GlobalSearch");
        var preview = panel.Locator(".preview");
        var search = preview.GetByRole(AriaRole.Combobox);
        var options = preview.GetByRole(AriaRole.Option);
        var initial = panel.Page.Url;
        await search.FillAsync("atalhos");
        await search.FillAsync("etapas");
        await Expect(options).ToHaveCountAsync(1);
        await Expect(options.First).ToContainTextAsync("Etapas do pedido");
        await Expect(panel.Locator("[data-parameter=Query] input")).ToHaveValueAsync("etapas");
        await search.PressAsync("Enter");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Resultado · Etapas do pedido");
        Assert.Equal(initial, panel.Page.Url);
        await search.PressAsync("Escape");
        await Expect(search).ToHaveValueAsync("");
        await Expect(search).ToBeFocusedAsync();
        await panel.Locator("[data-parameter=NavigateOnSelect] input").CheckAsync();
        await search.FillAsync("atalhos");
        await Expect(options.First).ToContainTextAsync("Atalhos de teclado");
        await search.PressAsync("Enter");
        await Expect(panel.Page).ToHaveURLAsync($"{fixture.BaseUrl}/showcase/hotkeys");
    }

    [Fact]
    public async Task Press_HotkeyPreview_ReplacesDisablesAndReleasesRegistration()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Hotkey");
        var page = panel.Page;
        var toggle = panel.Locator(".preview button");
        await toggle.PressAsync("Shift+F8");
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnPressed · F8");
        await panel.Locator("[data-parameter=Combo] select").SelectOptionAsync("Shift+F7");
        await Expect(panel.Locator(".preview kbd")).ToHaveTextAsync("Shift+F7");
        await toggle.PressAsync("Shift+F7");
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnPressed · F7");
        await ExpectShortcutReleasedAsync("F8");
        await toggle.ClickAsync();
        await Expect(toggle).ToHaveTextAsync("Ativar atalho");
        await ExpectShortcutReleasedAsync("F7");
        await toggle.ClickAsync();
        await Expect(toggle).ToHaveTextAsync("Desativar atalho");
        await toggle.PressAsync("Shift+F7");
        await Expect(panel.Locator("output")).ToHaveTextAsync("OnPressed · F7");
        await SelectAsync(panel, "Button");
        await ExpectShortcutReleasedAsync("F7");

        async Task ExpectShortcutReleasedAsync(string key)
        {
            await page.WaitForFunctionAsync("""
                key => document.dispatchEvent(new KeyboardEvent('keydown', {
                    key, code: key, shiftKey: true, bubbles: true, cancelable: true
                }))
                """, key);
        }
    }

    [Fact]
    public async Task Navigate_ExitPromptPreview_CancelsThenConfirmsInternalNavigation()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "ExitPrompt");
        var page = panel.Page;
        var initial = page.Url;
        await panel.Locator("[data-parameter=Title] input").FillAsync("Descartar edição?");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Simular edição" }).ClickAsync();
        var leave = panel.GetByRole(AriaRole.Button, new() { Name = "Ir para etapas" });
        await leave.PressAsync("Enter");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Descartar edição?" });
        await Expect(dialog).ToBeVisibleAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Continuar editando" }).ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(leave).ToBeFocusedAsync();
        await Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Salvar alterações" })).ToBeVisibleAsync();
        Assert.Equal(initial, page.Url);
        await leave.ClickAsync();
        await Expect(dialog).ToBeVisibleAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Sair da prévia", Exact = true }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{fixture.BaseUrl}/showcase/stepper");
        await Expect(page.Locator("h1").First).ToHaveTextAsync("Stepper");
    }

    [Fact]
    public async Task Cancel_NativeExitPromptPreview_KeepsUnsavedStateUntilReset()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "ExitPrompt");
        var page = panel.Page;
        var initial = page.Url;
        await panel.Locator("[data-parameter=UseNativePrompt] input").CheckAsync();
        await panel.Locator("[data-parameter=Text] input").FillAsync("Descartar pedido?");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Simular edição" }).ClickAsync();
        var leave = panel.GetByRole(AriaRole.Button, new() { Name = "Ir para etapas" });
        var handled = new TaskCompletionSource<(string Message, Task Dismissed)>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Dismiss(object? sender, IDialog dialog) => handled.TrySetResult((dialog.Message, dialog.DismissAsync()));
        page.Dialog += Dismiss;
        try
        {
            await leave.ClickAsync();
            var (message, dismissed) = await handled.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
            await dismissed;
            Assert.Equal("Descartar pedido?", message);
            await Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Salvar alterações" })).ToBeVisibleAsync();
            Assert.Equal(initial, page.Url);
        }
        finally
        {
            page.Dialog -= Dismiss;
        }

        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Simular edição" })).ToBeVisibleAsync();
        await leave.ClickAsync();
        await Expect(page).ToHaveURLAsync($"{fixture.BaseUrl}/showcase/stepper");
        await Expect(page.Locator("h1").First).ToHaveTextAsync("Stepper");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Navigate_ExitPromptPreview_ReleasesGuardAfterSaveOrSwitch(bool save)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "ExitPrompt");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Simular edição" }).ClickAsync();
        if (save)
        {
            await panel.GetByRole(AriaRole.Button, new() { Name = "Salvar alterações" }).ClickAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Ir para etapas" }).ClickAsync();
        }
        else
        {
            await SelectAsync(panel, "Stepper");
            await panel.GetByRole(AriaRole.Link, new() { Name = "Exemplos e acessibilidade" }).ClickAsync();
        }
        await Expect(panel.Page).ToHaveURLAsync($"{fixture.BaseUrl}/showcase/stepper");
        await Expect(panel.Page.Locator("h1").First).ToHaveTextAsync("Stepper");
    }

    [Fact]
    public async Task Navigate_OrderStepsAndCarousel_ReflectsKeyboardActionsInEditors()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Stepper");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Avançar" }).PressAsync("Enter");
        await Expect(panel.Locator("[data-parameter=ActiveStep] input")).ToHaveValueAsync("1");
        await Expect(preview).ToContainTextAsync("Confira o endereço");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Confirmar" }).PressAsync("Space");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Pedido confirmado");
        await SelectAsync(panel, "Carousel");
        await Expect(panel.Locator("[data-parameter=Auto] input")).Not.ToBeCheckedAsync();
        await preview.GetByRole(AriaRole.Button, new() { Name = "Próxima etapa" }).PressAsync("Enter");
        await Expect(panel.Locator("[data-parameter=SelectedIndex] input")).ToHaveValueAsync("1");
    }

    [Fact]
    public async Task Edit_GroupAndOverlay_UpdatesCountAndDismissesLayer()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "AvatarGroup");
        await Expect(preview).ToContainTextAsync("+2");
        var more = panel.Locator("[data-parameter=More] input");
        await more.FillAsync("5");
        await more.PressAsync("Tab");
        await Expect(preview).ToContainTextAsync("+5");
        await SelectAsync(panel, "Overlay");
        var open = preview.GetByRole(AriaRole.Button, new() { Name = "Abrir camada" });
        await open.PressAsync("Enter");
        var close = preview.GetByRole(AriaRole.Button, new() { Name = "Fechar camada" });
        await Expect(close).ToBeVisibleAsync();
        await close.PressAsync("Enter");
        await Expect(close).ToBeHiddenAsync();
        await Expect(panel.Locator("[data-parameter=Open] input")).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task Edit_DisplayPreviews_ReflectsTitlesAndIcons()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "DescriptionList");
        await Expect(preview).ToContainTextAsync("Manaus");
        await SelectAsync(panel, "Result");
        var title = panel.Locator("[data-parameter=Title] input");
        await title.FillAsync("Pedido aceito");
        await title.PressAsync("Tab");
        await Expect(preview).ToContainTextAsync("Pedido aceito");
        await SelectAsync(panel, "Icon");
        await Expect(preview.Locator("svg").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Activate_MenuAndToolbar_DispatchesCommands()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "PanelMenu");
        await preview.GetByText("Pedidos", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("Pedidos selecionados");
        await SelectAsync(panel, "ToolBar");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Atualizar" }).PressAsync("Enter");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Lista atualizada");
        await Expect(preview.GetByRole(AriaRole.Button, new() { Name = "Exportar" })).ToBeDisabledAsync();
    }

    [Fact]
    public async Task Select_ChoicePreviews_UpdatesAndClearsSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "CheckBoxList");
        await preview.GetByText("Manaus", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Manaus");
        await SelectAsync(panel, "Radio");
        await preview.GetByText("Entrega", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Entrega");
        await panel.GetByText("Restaurar", new() { Exact = true }).ClickAsync();
        await Expect(preview.GetByRole(AriaRole.Radio, new() { Name = "Retirada" })).ToBeCheckedAsync();
    }

    [Fact]
    public async Task Render_DataPreviews_ShowsStockBalanceAndTreeChildren()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Spreadsheet");
        await Expect(preview).ToContainTextAsync("Farinha");
        await Expect(preview.GetByText("12", new() { Exact = true }).First).ToBeVisibleAsync();
        await SelectAsync(panel, "TreeItem");
        await Expect(preview).ToContainTextAsync("Recife");
        await panel.Locator("[data-parameter=Expanded] input").UncheckAsync();
        await Expect(preview.GetByText("Recife", new() { Exact = true })).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData("DialogOnDesktop", ".omni-bs-desktop-dialog")]
    [InlineData("DrawerOnDesktop", ".omni-bs-desktop-drawer")]
    public async Task Open_AdaptiveSheet_HonorsEscapeAndRestoresFocus(string adaptive, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var page = panel.Page;
        await page.SetViewportSizeAsync(1440, 960);
        await SelectAsync(panel, "BottomSheet");
        await panel.Locator("[data-parameter=Adaptive] select").SelectOptionAsync(adaptive);
        var escape = panel.Locator("[data-parameter=CloseOnEsc] input");
        var opener = panel.Locator(".preview").GetByRole(AriaRole.Button, new() { Name = "Ver detalhes" });
        var sheet = page.Locator(selector);
        foreach (var enabled in new[] { false, true })
        {
            await escape.SetCheckedAsync(enabled);
            await opener.PressAsync("Enter");
            await Expect(sheet).ToHaveAccessibleNameAsync("Detalhes");
            await Expect(sheet.Locator(":focus")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("Escape");
            if (!enabled)
            {
                await Expect(sheet).ToBeVisibleAsync();
                await sheet.GetByRole(AriaRole.Button, new() { Name = "Fechar detalhes" }).PressAsync("Enter");
            }
            await Expect(page.Locator("[data-omni-sheet]")).ToHaveCountAsync(0);
            await Expect(opener).ToBeFocusedAsync();
        }
    }

    [Theory]
    [InlineData("PropertyGrid", "Validar")]
    [InlineData("DataFormWizard", "Avançar")]
    public async Task Submit_ValidatorPreview_ValidatesContactBeforeContinuing(string name, string action)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        var submit = preview.GetByRole(AriaRole.Button, new() { Name = action, Exact = true });
        await submit.ClickAsync();
        await Expect(preview).ToContainTextAsync("Informe o nome.");
        await preview.GetByLabel("Nome").First.FillAsync("Ana");
        await submit.ClickAsync();
        if (name == "DataFormWizard")
        {
            var complete = preview.GetByRole(AriaRole.Button, new() { Name = "Concluir", Exact = true });
            await complete.ClickAsync();
            await Expect(preview).ToContainTextAsync("Informe o e-mail.");
            await preview.GetByLabel("E-mail").First.FillAsync("ana@example.org");
            await complete.ClickAsync();
        }
        await Expect(panel.Locator("output").Last).ToContainTextAsync("OnValidSubmit · Ana");
    }

    [Fact]
    public async Task Edit_ValidatorPreview_AppliesSelectedPatternAndRangeAndRestoresDefaults()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var submit = preview.GetByRole(AriaRole.Button, new() { Name = "Validar" });
        var snippet = panel.Locator("textarea[readonly]").Last;
        var status = panel.Locator("output").Last;
        await SelectAsync(panel, "RegexValidator");
        await panel.Locator("[data-parameter=Pattern] select").SelectOptionAsync("^[A-Z]{2}[0-9]{3}$");
        await preview.GetByLabel("Contato").FillAsync("AB123");
        await submit.ClickAsync();
        await Expect(status).ToContainTextAsync("OnValidSubmit");
        Assert.Contains("^[A-Z]{2}[0-9]{3}$", await snippet.InputValueAsync());

        await SelectAsync(panel, "RangeValidator");
        await panel.Locator("[data-editor=minimum] input").FillAsync("15");
        await preview.GetByLabel("Quantidade").FillAsync("14");
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("OnInvalidSubmit");
        Assert.Contains("Min=\"@(15)\" Max=\"@(15)\"", await snippet.InputValueAsync());
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(panel.Locator("[data-editor=maximum] input")).ToHaveValueAsync("10");
        await Expect(panel.Locator("[data-editor=minimum] input")).ToHaveValueAsync("1");
    }

    [Theory]
    [InlineData("RequiredValidator", "", "Ana")]
    [InlineData("EmailValidator", "ana", "ana@example.org")]
    [InlineData("LengthValidator", "ab", "abc")]
    [InlineData("CompareValidator", "Bia", "Ana")]
    [InlineData("RangeValidator", "11", "10")]
    [InlineData("RegexValidator", "abc", "12345-678")]
    [InlineData("CustomValidator", "teste", "OM-1")]
    [InlineData("DataAnnotationValidator", "", "Ana")]
    [InlineData("ValidationMessage", "", "Ana")]
    public async Task Submit_ValidatorPreview_RejectsInvalidAndAcceptsValidInput(string name, string invalid, string valid)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var field = panel.GetByLabel(name == "RangeValidator" ? "Quantidade" : "Contato", new() { Exact = true });
        var submit = panel.GetByRole(AriaRole.Button, new() { Name = "Validar", Exact = true });
        var status = panel.Locator("output").Last;
        await field.FillAsync(invalid);
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("OnInvalidSubmit");
        var message = name switch
        {
            "CompareValidator" => "Confira os valores.",
            "CustomValidator" => "Use o prefixo OM-.",
            "RegexValidator" => "Formato inválido.",
            "RangeValidator" => "Valor fora do intervalo.",
            "DataAnnotationValidator" or "ValidationMessage" => "Informe o nome.",
            "RequiredValidator" => "Campo obrigatório",
            "EmailValidator" => "E-mail inválido",
            _ => "Use de 3 a 12 caracteres"
        };
        var preview = panel.Locator(".preview");
        await Expect(preview).ToContainTextAsync(message);
        await field.FillAsync(valid);
        await submit.ClickAsync();
        await Expect(status).ToContainTextAsync("OnValidSubmit");
        await Expect(preview).Not.ToContainTextAsync(message);
    }

    [Theory]
    [InlineData("DataGridColumn", "Title")]
    [InlineData("DescriptionItem", "Term")]
    [InlineData("TimelineItem", "Label")]
    public async Task Edit_DataGridColumnGroup_UpdatesPreviewAndSnippet(string name, string field)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        await panel.Locator($"[data-parameter={field}] input").FillAsync("Teste local");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Teste local");
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex($"{field}=\"Teste local\""));
    }

    [Theory]
    [InlineData("TabItem", "Title")]
    [InlineData("AccordionItem", "Title")]
    [InlineData("MenuBarItem", "Text")]
    public async Task Edit_TabItemGroup_UpdatesPreviewAndSnippet(string name, string field)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        await panel.Locator($"[data-parameter={field}] input").FillAsync("Teste local");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Teste local");
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex($"{field}=\"Teste local\""));
    }

    [Theory]
    [InlineData("AppBar")]
    [InlineData("Footer")]
    public async Task Edit_LayoutContent_UpdatesPreview(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        await panel.GetByLabel("Conteúdo", new() { Exact = true }).FillAsync("Minha loja");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Minha loja");
        await panel.Locator("[data-parameter=Fixed] input").CheckAsync();
        await Expect(panel.Locator(".preview").GetByText("Minha loja")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Activate_CommandPalette_RunsLocalCommand()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "CommandPalette");
        await panel.Locator(".preview").GetByText("Buscar ação").ClickAsync();
        await panel.Page.GetByText("Revisar pedido", new() { Exact = true }).First.ClickAsync();
        await Expect(panel.Locator("output").Last).ToContainTextAsync("Ação executada · Revisar pedido");
    }

    [Theory]
    [InlineData("CommandPalette")]
    [InlineData("DataGridColumn")]
    public async Task ApplyList_EmptyEntry_PreservesLastValidDistinctItems(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var editor = panel.Locator("[data-editor=collection]");
        var input = editor.Locator("input");
        var apply = editor.GetByText("Aplicar lista");
        await input.FillAsync("Natal; natal; Olinda");
        await apply.ClickAsync();
        await Expect(panel.Locator("output").Last).ToContainTextAsync("· 2");
        await input.FillAsync("Natal;;Curitiba");
        await apply.ClickAsync();
        await Expect(panel.GetByRole(AriaRole.Alert)).ToContainTextAsync("últimos dados válidos");
        if (name == "CommandPalette")
        {
            await panel.Locator(".preview").GetByText("Buscar ação").ClickAsync();
            await panel.Page.GetByText("Olinda", new() { Exact = true }).First.ClickAsync();
            await Expect(panel.Locator("output").Last).ToContainTextAsync("Ação executada · Olinda");
        }
        else
        {
            await Expect(panel.Locator("tbody")).ToContainTextAsync("Olinda");
            await Expect(panel.Locator("tbody tr")).ToHaveCountAsync(2);
        }
    }

    [Fact]
    public async Task Select_ChatImportPending_KeepsPlaygroundInteractiveAfterDisposal()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var page = panel.Page;
        var import = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/omni-data*.js*", route => import.TrySetResult(route), new() { Times = 1 });
        await SelectAsync(panel, "Chat");
        var request = await import.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        try
        {
            await SelectAsync(panel, "OptionCard");
        }
        finally
        {
            await request.ContinueAsync();
        }

        await SelectAsync(panel, "CardBody");
        await SelectAsync(panel, "Chat");
        var preview = panel.Locator(".preview");
        var input = preview.GetByPlaceholder("Escreva uma mensagem");
        await Expect(input).ToBeVisibleAsync();
        await input.FillAsync("Mensagem após reabrir");
        await input.PressAsync("Enter");
        await Expect(panel.Locator("output[role=status]")).ToContainTextAsync("MessageSent");
        await SelectAsync(panel, "CardBody");
        await Expect(preview).ToContainTextAsync("Conteúdo");
    }

    [Fact]
    public async Task Edit_InputPreviews_ReflectsLocalSelectionKeysAndDisabledState()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "FileUpload");
        await preview.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
        {
            Name = "local.txt",
            MimeType = "text/plain",
            Buffer = [65]
        });
        await Expect(panel.Locator("output[role=status]")).ToContainTextAsync("OnFilesSelected · 1");
        await SelectAsync(panel, "VirtualKeyboard");
        await preview.GetByText("7", new() { Exact = true }).First.ClickAsync();
        await Expect(panel.Locator("[data-parameter=Value] input")).ToHaveValueAsync("7");
        await SelectAsync(panel, "RecurrenceEditor");
        await panel.Locator("[data-parameter=Disabled] input").CheckAsync();
        await Expect(preview.Locator("input").First).ToBeDisabledAsync();
    }

    [Fact]
    public async Task Edit_DataAndCards_ReflectsMessagesSelectionAndContent()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Chat");
        await preview.GetByPlaceholder("Escreva uma mensagem").FillAsync("Teste local");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Enviar mensagem" }).ClickAsync();
        await Expect(panel.Locator("output[role=status]")).ToContainTextAsync("MessageSent");
        await SelectAsync(panel, "OptionCard");
        await preview.GetByText("Retirada", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("[data-parameter=Selected] input")).ToBeCheckedAsync();
        await SelectAsync(panel, "CardBody");
        await Expect(preview).ToContainTextAsync("Conteúdo");
        await SelectAsync(panel, "CardGroup");
        await Expect(preview.Locator(".omni-card")).ToHaveCountAsync(5);
        await panel.Locator("[data-editor=collection] input").FillAsync("Leste; <b>Sul</b>; leste");
        await panel.GetByText("Aplicar lista", new() { Exact = true }).ClickAsync();
        await panel.Locator("[data-editor=template] input").CheckAsync();
        await Expect(preview.Locator(".omni-card strong")).ToHaveCountAsync(2);
        await Expect(preview.Locator("b")).ToHaveCountAsync(0);
        Assert.Contains("&lt;b&gt;Sul", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
    }

    [Theory]
    [InlineData("MenuBar")]
    [InlineData("PanelMenuSection")]
    [InlineData("PanelMenuItem")]
    [InlineData("MenuSeparator")]
    public async Task Click_MenuPreview_ReportsSelection(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        if (name == "MenuSeparator")
            await Expect(preview.GetByRole(AriaRole.Separator)).ToHaveCountAsync(1);
        await preview.GetByText("Pedidos", new() { Exact = true }).First.ClickAsync();
        await Expect(panel.Locator("output[role=status]")).ToContainTextAsync("Pedidos selecionados");
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("Pedidos selecionados");
    }

    [Fact]
    public async Task Edit_SignaturePad_ReportsSyntheticStrokeWithoutExportingData()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "SignaturePad");
        var canvas = panel.Locator(".preview canvas");
        await Expect(canvas).ToHaveAttributeAsync("aria-label", "Área de assinatura");
        await panel.Locator("[data-parameter=Height] input").FillAsync("180");
        await Expect(canvas).ToHaveCSSAsync("height", "180px");
        await canvas.ScrollIntoViewIfNeededAsync();
        var bounds = await canvas.BoundingBoxAsync();
        Assert.NotNull(bounds);
        var mouse = panel.Page.Mouse;
        await mouse.MoveAsync(bounds.X + 20, bounds.Y + 20);
        await mouse.DownAsync();
        await mouse.MoveAsync(bounds.X + 90, bounds.Y + 70, new() { Steps = 6 });
        await mouse.UpAsync();
        await Expect(panel.Locator("[data-parameter=Value] input")).ToHaveValueAsync("Assinatura preenchida");
        Assert.DoesNotContain("data:image", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await Expect(panel.Locator("[data-editor=events]")).Not.ToContainTextAsync("data:image");
        await panel.Locator(".preview").GetByRole(AriaRole.Button, new() { Name = "Limpar" }).ClickAsync();
        await Expect(panel.Locator("[data-parameter=Value] input")).ToHaveValueAsync("Desenhe na prévia");
    }

    [Theory]
    [InlineData("SpeechToText")]
    [InlineData("SpeechToTextButton")]
    public async Task Click_SimulatedSpeech_TranscribesOnlyInPreviewAndClearsOnReset(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        await context.AddInitScriptAsync("""
            window.SpeechRecognition = window.webkitSpeechRecognition = class {
                start() {
                    this.onstart();
                    this.onaudiostart();
                    const result = [{ transcript: 'Teste de voz ' + this.lang, confidence: 0.9 }];
                    result.isFinal = true;
                    this.onresult({ results: [result] });
                }
                stop() { this.onend(); }
                abort() { this.onend(); }
            };
            """);
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        await panel.Locator("[data-parameter=Language] input").FillAsync("es-ES");
        await Expect(preview.Locator("[data-transcript]")).ToHaveTextAsync("Aguardando ditado");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Iniciar ditado" }).ClickAsync();
        await Expect(preview.Locator("[data-transcript]")).ToHaveTextAsync("Teste de voz es-ES");
        await Expect(panel.Locator("[data-editor=events]")).ToContainTextAsync("OnResult · final");
        await Expect(panel.Locator("[data-editor=events]")).Not.ToContainTextAsync("Teste de voz");
        Assert.DoesNotContain("Teste de voz", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await preview.GetByRole(AriaRole.Button, new() { Name = "Parar ditado" }).ClickAsync();
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar", Exact = true }).ClickAsync();
        await Expect(preview.Locator("[data-transcript]")).ToHaveTextAsync("Aguardando ditado");
    }

    [Fact]
    public async Task Render_SpeechUnavailable_DisablesButtonAndExplainsReason()
    {
        await using var context = await fixture.CreateContextAsync();
        await context.AddInitScriptAsync("window.SpeechRecognition = window.webkitSpeechRecognition = undefined;");
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "SpeechToTextButton");
        var button = panel.Locator(".preview button");
        await Expect(button).ToBeDisabledAsync();
        await Expect(button).ToHaveAttributeAsync("title", "Ditado indisponível neste navegador");
    }

    [Fact]
    public async Task Edit_SecurityCode_ConcealsInputAndExcludesValueFromSnippet()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "SecurityCode");
        var secret = panel.Locator("[data-parameter=Value] input[type=password]");
        await secret.FillAsync("8743");
        await Expect(panel.Locator(".preview input[type=password]")).ToHaveCountAsync(4);
        await Expect(panel.Locator(".preview input[type=password]").First).ToHaveValueAsync("8");
        Assert.DoesNotContain("8743", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await SelectAsync(panel, "MentionInput");
        var input = panel.Locator(".preview textarea");
        await input.FillAsync("Olá @An");
        await Expect(panel.Locator(".preview [role=option]")).ToHaveCountAsync(1);
        await input.PressAsync("Enter");
        await Expect(input).ToHaveValueAsync("Olá @Ana ");
        await SelectAsync(panel, "SecurityCode");
        await Expect(secret).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Edit_PickList_ReflectsListTitleAndItems()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "PickList");
        await panel.Locator("[data-parameter=SourceTitle] input").FillAsync("Origens");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Origens");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Recife");
    }

    [Theory]
    [InlineData("TreeGridColumn", "Title")]
    [InlineData("DataFilter", "AddFilterText")]
    public async Task Edit_DataTools_ReflectsLabelsAndSource(string name, string property)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        await panel.Locator($"[data-parameter={property}] input").FillAsync("Local de entrega");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Local de entrega");
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex("Local de entrega"));
    }

    [Fact]
    public async Task Send_ConversationPreviews_ShowsLocalResponseAndCitation()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "Message");
        await panel.Locator("[data-parameter=Text] input").FillAsync("Pedido confirmado");
        await Expect(preview).ToContainTextAsync("Pedido confirmado");
        await SelectAsync(panel, "Citation");
        await panel.Locator("[data-parameter=Index] input").FillAsync("7");
        await Expect(preview).ToContainTextAsync("7");
        await SelectAsync(panel, "PromptInput");
        await preview.Locator("textarea").FillAsync("Teste");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Enviar pergunta" }).ClickAsync();
        await Expect(panel).ToContainTextAsync("Enviado localmente · 5 caracteres");
    }

    [Theory]
    [InlineData("Col")]
    [InlineData("Masonry")]
    [InlineData("SplitView")]
    [InlineData("SplitAsideLabel")]
    public async Task Edit_ResponsivePreview_UpdatesVisibleContentAtNarrowWidth(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await panel.Page.SetViewportSizeAsync(390, 840);
        await SelectAsync(panel, name);
        var input = name == "SplitAsideLabel"
            ? panel.Locator("[data-parameter=Text] input")
            : panel.GetByLabel("Conteúdo", new() { Exact = true });
        await input.FillAsync("Meus pedidos");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("Meus pedidos");
        Assert.True(await panel.Page.EvaluateAsync<bool>(
            "document.documentElement.scrollWidth <= document.documentElement.clientWidth"));
    }

    [Fact]
    public async Task Apply_MasonryAndFilterEditors_EncodesLabelsAndUpdatesOrderSource()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, "Masonry");
        await panel.Locator("[data-editor=collection] input").FillAsync("Centro; <b>Sul</b>");
        await panel.GetByText("Aplicar lista").ClickAsync();
        await panel.Locator("[data-editor=template] input").CheckAsync();
        await Expect(panel.Locator(".preview strong")).ToHaveCountAsync(2);
        await Expect(panel.Locator(".preview b")).ToHaveCountAsync(0);
        Assert.Contains("&lt;b&gt;", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await SelectAsync(panel, "DataFilter");
        var first = panel.Locator("[data-editor=orders] input").First;
        await first.FillAsync("123");
        await first.PressAsync("Tab");
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex("123"));
        await first.FillAsync("-1");
        await first.PressAsync("Tab");
        await Expect(first).ToHaveValueAsync("123");
    }

    [Fact]
    public async Task Switch_TransientDiagram_KeepsCircuitAndExampleControlsAvailable()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        for (var cycle = 0; cycle < 4; cycle++)
        {
            await SelectAsync(panel, "DiagramCanvas");
            await SelectAsync(panel, "StatGroup");
            await SelectAsync(panel, "Stepper");
        }

        await SelectAsync(panel, "SplitView");
        var files = panel.GetByTestId("example-files");
        await files.Locator("summary").ClickAsync();
        await Expect(files.Locator("textarea").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Activate_SheetAndDialog_DismissesAndConfirms()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "BottomSheet");
        await preview.GetByText("Ver detalhes").ClickAsync();
        var close = panel.Page.GetByRole(AriaRole.Button, new() { Name = "Fechar detalhes", Exact = true });
        await Expect(close).ToBeVisibleAsync();
        await Expect(panel.Page.Locator("[data-omni-sheet] :focus")).ToHaveCountAsync(1);
        await close.PressAsync("Escape");
        await Expect(close).ToBeHiddenAsync();
        await Expect(preview.GetByText("Ver detalhes")).ToBeVisibleAsync();
        await panel.Locator("[data-parameter=Variant] select").SelectOptionAsync("Standard");
        await preview.GetByText("Ver detalhes").ClickAsync();
        await Expect(close).ToBeVisibleAsync();
        var outside = panel.Locator("[data-parameter=Title] input");
        await outside.FocusAsync();
        await Expect(outside).ToBeFocusedAsync();
        await outside.PressAsync("Escape");
        await Expect(close).ToBeVisibleAsync();
        await close.FocusAsync();
        await Expect(close).ToBeFocusedAsync();
        await close.PressAsync("Escape");
        await Expect(close).ToBeHiddenAsync();
        await SelectAsync(panel, "MenuItem");
        var archive = preview.GetByText("Arquivar", new() { Exact = true });
        await archive.ClickAsync();
        var accept = panel.Page.GetByRole(AriaRole.Button, new() { Name = "Arquivar pedido" });
        await accept.PressAsync("Escape");
        await Expect(panel.Locator("output")).ToHaveTextAsync("Operação cancelada");
        await archive.ClickAsync();
        await accept.ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("Pedido arquivado");
    }

    [Fact]
    public async Task Render_AssistantAndDocuments_UsesLocalContent()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "StreamingText");
        await Expect(preview.Locator("strong")).ToHaveTextAsync("confirmado");
        await SelectAsync(panel, "ThinkingBlock");
        await preview.GetByText("Etapas", new() { Exact = true }).ClickAsync();
        await Expect(preview.GetByText("Conferência de disponibilidade")).ToBeVisibleAsync();
        await SelectAsync(panel, "SuggestionChips");
        await preview.GetByText("Recife", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("Recife");
        await SelectAsync(panel, "DocumentViewer");
        await Expect(preview).ToContainTextAsync("número do pedido no balcão");
    }

    [Fact]
    public async Task Edit_DocumentAndTree_KeepsLastValidSourceAndEncodesLabels()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "DocumentViewer");
        var editor = panel.Locator("[data-editor=document]");
        var apply = editor.GetByRole(AriaRole.Button);
        await editor.Locator("textarea").FillAsync("Retire na loja");
        await apply.ClickAsync();
        await Expect(preview).ToContainTextAsync("Retire na loja");
        await editor.Locator("input").FillAsync("");
        await apply.ClickAsync();
        await Expect(panel.GetByRole(AriaRole.Alert)).ToContainTextAsync("Informe o nome");
        await Expect(preview).ToContainTextAsync("Retire na loja");
        await SelectAsync(panel, "TreeItem");
        var items = panel.Locator("[data-editor=suggestions] input");
        await items.FillAsync("Natal; natal; <b>Belém</b>");
        await panel.GetByText("Aplicar sugestões", new() { Exact = true }).ClickAsync();
        await panel.Locator("[data-editor=template] input").CheckAsync();
        await Expect(preview.Locator("strong")).ToHaveCountAsync(2);
        await Expect(preview.Locator("strong").Last).ToHaveTextAsync("<b>Belém</b>");
        await Expect(preview.Locator("b")).ToHaveCountAsync(0);
        await SelectAsync(panel, "SuggestionChips");
        await Expect(preview.GetByText("Recife", new() { Exact = true })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Switch_TransientDataPreviews_PreservesKeyboardAccessToSheet()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        for (var cycle = 0; cycle < 4; cycle++)
        {
            await SelectAsync(panel, "Spreadsheet");
            await SelectAsync(panel, "TreeItem");
            await SelectAsync(panel, "BottomSheet");
        }
        var open = panel.Locator(".preview").GetByRole(AriaRole.Button, new() { Name = "Ver detalhes" });
        await open.PressAsync("Enter");
        var sheet = panel.Page.Locator("[data-omni-sheet]");
        await Expect(sheet.Locator(":focus")).ToHaveCountAsync(1);
        await panel.Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(sheet.Locator(":focus")).ToHaveCountAsync(1);
        await panel.Page.Keyboard.PressAsync("Escape");
        await Expect(sheet).ToHaveCountAsync(0);
        await Expect(open).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("rtl")]
    [InlineData("ltr")]
    public async Task SkipLink_NarrowViewport_StaysWithinPageOnFocus(string direction)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var page = panel.Page;
        await page.SetViewportSizeAsync(320, 900);
        await page.EvaluateAsync("dir => document.documentElement.dir = dir", direction);
        var link = page.Locator(".omni-skip-link").First;
        await Expect(link).Not.ToBeInViewportAsync();
        Assert.True(await page.EvaluateAsync<bool>(
            "document.documentElement.scrollWidth <= document.documentElement.clientWidth"));
        await link.FocusAsync();
        await Expect(link).ToBeInViewportAsync();
        await Expect(link).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Render_DirectPreviews_ShowsLiveComponents()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        string[] names =
        [
            "Button", "Alert", "Badge", "Progress", "Stat", "Card", "Spinner", "Switch", "CheckBox",
            "TextBox", "TextArea", "Slider", "Rating", "QtyStepper", "ToggleButton", "Chip", "Pagination",
            "ProgressCircular", "Avatar", "EmptyState", "StatusBadge", "Kbd", "Skeleton", "Eyebrow",
            "Banner", "Label", "Stack", "Row", "Container", "Brand", "Markdown",
            "DataGrid", "DataForm", "Chart", "Select", "AutoComplete", "MultiSelect",
            "DatePicker", "DateRangePicker", "Numeric", "MaskedTextBox", "EntityPicker", "DataGridForm",
            "Form", "FormField", "ValidationSummary",
            "Menu", "Popover", "ConfirmPrompt",
            "Tabs", "Accordion", "Splitter",
            "DescriptionList", "Result", "Icon",
            "PanelMenu", "ToolBar",
            "CheckBoxList", "Radio",
            "FileUpload", "VirtualKeyboard", "RecurrenceEditor",
            "Chat", "OptionCard", "CardBody", "CardGroup", "Hero", "Mosaic", "MosaicCard", "CarouselItem",
            "Fab", "FabMenu", "FabMenuItem", "ScrollToTopButton", "SocialButton", "SplitButton",
            "Step", "GlobalSearch", "Hotkey", "ExitPrompt",
            "MenuBar", "PanelMenuItem", "PanelMenuSection", "MenuSeparator",
            "SignaturePad", "SpeechToText", "SpeechToTextButton",
            "SecurityCode", "MentionInput", "PickList",
            "DataFilter", "TreeGridColumn",
            "Message", "Citation", "PromptInput",
            "Col", "Masonry", "SplitView", "SplitAsideLabel",
            "RequiredValidator", "EmailValidator", "LengthValidator",
            "CompareValidator", "RangeValidator", "RegexValidator", "CustomValidator", "DataAnnotationValidator", "ValidationMessage", "PropertyGrid", "DataFormWizard",
            "DataGridColumn", "DescriptionItem", "TimelineItem",
            "TabItem", "AccordionItem", "MenuBarItem",
            "AppBar", "Footer", "CommandPalette",
            "Spreadsheet", "TreeItem",
            "BottomSheet", "MenuItem",
            "StreamingText", "ThinkingBlock", "SuggestionChips", "DocumentViewer",
            "DiagramCanvas", "StatGroup", "Stepper", "Carousel", "Overlay", "AvatarGroup",
            "Password", "PasswordStrength", "TagInput", "SegmentedControl",
            "Breadcrumb", "PaneHeader", "Bento",
            "Kanban", "Gantt", "Virtualize",
            "Scheduler", "Tree", "TreeGrid", "Calendar", "TimePicker", "ColorPicker", "Barcode", "QRCode", "Sparkline", "PivotGrid", "Timeline", "DiffViewer", "ListBox", "MultiListBox", "RadioGroup"
        ];
        foreach (var name in names)
        {
            await SelectAsync(panel, name);
            await Expect(panel.Locator(".preview [class*='omni-']").First).ToBeAttachedAsync();
        }
        await SelectAsync(panel, "DataImport");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("demonstração do componente");
        var frame = panel.Locator("iframe");
        await Expect(frame).ToHaveCountAsync(0);
        await panel.GetByRole(AriaRole.Button, new() { Name = "Abrir demonstração aqui" }).ClickAsync();
        await Expect(frame).ToHaveAttributeAsync("title", "Demonstração de OmniDataImport");
        await Expect(panel.FrameLocator("iframe").Locator("h1").First).ToBeVisibleAsync(new() { Timeout = 15000 });
        await SelectAsync(panel, "Button");
        await Expect(frame).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Select_DataSamples_ExposesCompiledSourcesAndModels()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var files = panel.GetByTestId("example-files");
        foreach (var name in new[] { "DataGrid", "DataForm", "Chart", "Select", "MultiSelect", "AutoComplete",
                     "DatePicker", "DateRangePicker", "Numeric", "MaskedTextBox", "EntityPicker", "DataGridForm",
                     "Form", "FormField", "ValidationSummary",
            "Menu", "Popover", "ConfirmPrompt",
            "Tabs", "Accordion", "Splitter",
            "DescriptionList", "Result", "Icon",
            "PanelMenu", "ToolBar",
            "CheckBoxList", "Radio",
            "FileUpload", "VirtualKeyboard", "RecurrenceEditor",
            "Chat", "OptionCard", "CardBody", "CardGroup", "Hero", "Mosaic", "MosaicCard", "CarouselItem",
            "Fab", "FabMenu", "FabMenuItem", "ScrollToTopButton", "SocialButton", "SplitButton",
            "Step", "GlobalSearch", "Hotkey", "ExitPrompt",
            "MenuBar", "PanelMenuItem", "PanelMenuSection", "MenuSeparator",
            "SignaturePad", "SpeechToText", "SpeechToTextButton",
            "SecurityCode", "MentionInput", "PickList",
            "DataFilter", "TreeGridColumn",
            "Message", "Citation", "PromptInput",
            "Col", "Masonry", "SplitView", "SplitAsideLabel",
            "RequiredValidator", "EmailValidator", "LengthValidator",
            "CompareValidator", "RangeValidator", "RegexValidator", "CustomValidator", "DataAnnotationValidator", "ValidationMessage", "PropertyGrid", "DataFormWizard",
            "DataGridColumn", "DescriptionItem", "TimelineItem",
            "TabItem", "AccordionItem", "MenuBarItem",
            "AppBar", "Footer", "CommandPalette",
            "Spreadsheet", "TreeItem",
            "BottomSheet", "MenuItem",
            "StreamingText", "ThinkingBlock", "SuggestionChips", "DocumentViewer",
            "DiagramCanvas", "StatGroup", "Stepper", "Carousel", "Overlay", "AvatarGroup",
            "Password", "PasswordStrength", "TagInput", "SegmentedControl",
            "Breadcrumb", "PaneHeader", "Bento",
            "Kanban", "Gantt", "Virtualize",
            "Scheduler", "Tree", "TreeGrid", "Calendar", "TimePicker", "ColorPicker", "Barcode", "QRCode", "Sparkline", "PivotGrid", "Timeline", "DiffViewer", "ListBox", "MultiListBox", "RadioGroup" })
        {
            await SelectAsync(panel, name);
            await files.Locator("summary").ClickAsync();
            var source = files.Locator("textarea");
            var model = name is "DataFilter" or "RequiredValidator" or "EmailValidator" or "LengthValidator"
                or "CompareValidator" or "RangeValidator" or "RegexValidator" or "CustomValidator" or "DataAnnotationValidator" or "ValidationMessage" or "PropertyGrid" or "DataFormWizard"
                or "Form" or "FormField" or "ValidationSummary" or "PivotGrid" or "DataGridForm" or "DataForm" or "Scheduler";
            await Expect(source).ToHaveCountAsync(model ? 3 : 2);
            Assert.Contains($"<Omni{name}", await source.First.InputValueAsync());
            Assert.Contains($"partial class {name}Example", await source.Nth(1).InputValueAsync());
            if (model)
                Assert.Contains(name is "PivotGrid" or "DataFilter" ? "PlaygroundOrder" : name == "Scheduler" ? "PlaygroundMeeting" : "PlaygroundContact",
                    await source.Last.InputValueAsync());
        }
        await SelectAsync(panel, "Button");
        await Expect(files).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edit_DateTimeAndColor_ReflectsChangesAndReset()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        await SelectAsync(panel, "Calendar");
        await Expect(preview.Locator(".omni-calendar-day-out").First).ToHaveCSSAsync("opacity", "1");
        await preview.GetByRole(AriaRole.Button, new() { Name = "16", Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("OnDateSelected · 16/09/2026");
        await fields.Locator("[data-parameter=DisableWeekends] input").CheckAsync();
        await Expect(preview.GetByRole(AriaRole.Button, new() { Name = "19", Exact = true })).ToBeDisabledAsync();

        await SelectAsync(panel, "TimePicker");
        await fields.Locator("[data-parameter=ShowSeconds] input").CheckAsync();
        await Expect(preview.Locator("input")).ToHaveCountAsync(3);
        await preview.Locator("input").First.FillAsync("11");
        await preview.Locator("input").First.PressAsync("Tab");
        await Expect(panel.Locator("output")).ToContainTextAsync("TimeChanged · 11:30:00");

        await SelectAsync(panel, "ColorPicker");
        await fields.Locator("[data-parameter=Value] input").FillAsync("#123456");
        await Expect(preview).ToContainTextAsync("123456");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(fields.Locator("[data-parameter=Value] input")).ToHaveValueAsync("#2563eb");
    }

    [Theory]
    [InlineData("Barcode")]
    [InlineData("QRCode")]
    [InlineData("Sparkline")]
    public async Task Edit_Graphic_ChangesAccessibleNameAndRendering(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        await fields.Locator("[data-parameter=AriaLabel] input").FillAsync("Série atual");
        await Expect(preview.GetByRole(AriaRole.Img, new() { Name = "Série atual" })).ToBeVisibleAsync();
        var graphic = preview.Locator("svg").First;
        if (name == "Barcode")
            Assert.True(await preview.EvaluateAsync<bool>("el => el.scrollHeight <= el.clientHeight && el.scrollWidth <= el.clientWidth"));
        var before = await graphic.InnerHTMLAsync();
        if (name == "Sparkline")
            await fields.Locator("[data-parameter=ShowAllMarkers] input").CheckAsync();
        else
            await fields.Locator("[data-parameter=Value] input").FillAsync("ABC12345");
        await preview.Page.WaitForFunctionAsync(
            "previous => document.querySelector('.preview svg')?.innerHTML !== previous", before);
        await Expect(graphic).ToBeVisibleAsync();
        Assert.NotEqual(before, await graphic.InnerHTMLAsync());
    }

    [Fact]
    public async Task Edit_AdvancedInputs_PropagatesEventsAndProperties()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        await SelectAsync(panel, "Numeric");
        await fields.Locator("[data-parameter=Step] input").FillAsync("3");
        await preview.Locator(".omni-numeric-spinner button").First.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("ValueChanged · 3");

        await SelectAsync(panel, "MaskedTextBox");
        await fields.Locator("[data-parameter=Value] input").FillAsync("12345678");
        await Expect(preview.Locator("input").First).ToHaveValueAsync("12345-678");

        foreach (var name in new[] { "DatePicker", "DateRangePicker" })
        {
            await SelectAsync(panel, name);
            var trigger = preview.Locator(name == "DatePicker" ? ".omni-datepicker-trigger" : ".omni-daterange-input");
            await trigger.ClickAsync();
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
            await trigger.PressAsync("Escape");
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        }
        await SelectAsync(panel, "EntityPicker");
        await fields.GetByRole(AriaRole.Combobox, new() { Name = "Value", Exact = true }).SelectOptionAsync("Recife");
        await Expect(preview).ToContainTextAsync("Recife");
    }

    [Fact]
    public async Task Edit_GridCalendarAndTrees_ReflectsState()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        await SelectAsync(panel, "DataGridForm");
        await Expect(preview).ToContainTextAsync("Ana");
        await SelectAsync(panel, "Scheduler");
        await Expect(preview).ToContainTextAsync("Planejamento");
        var adjacentDay = preview.Locator(".omni-out .omni-scheduler-mv-daynum").First;
        await Expect(adjacentDay).ToHaveCSSAsync("opacity", "1");
        await preview.Locator(".omni-scheduler-nav-arrow").Last.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("DateChanged · 10/2026");
        await SelectAsync(panel, "Tree");
        await preview.GetByText("Recife", new() { Exact = true }).ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Recife");
        await SelectAsync(panel, "TreeGrid");
        await Expect(preview).ToContainTextAsync("Brasil");
        await preview.Locator("tbody button").First.ClickAsync();
        await Expect(preview).ToContainTextAsync("Manaus");
    }

    [Fact]
    public async Task Edit_DataComponents_UpdatesGridFormAndChart()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        await SelectAsync(panel, "DataGrid");
        await Expect(preview).ToContainTextAsync("Recife");
        await Expect(preview).Not.ToContainTextAsync("Fortaleza");
        await fields.GetByLabel("AllowPaging", new() { Exact = true }).UncheckAsync();
        await Expect(preview).ToContainTextAsync("Fortaleza");

        await SelectAsync(panel, "DataForm");
        var submit = preview.GetByRole(AriaRole.Button, new() { Name = "Validar" });
        await submit.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("OnInvalidSubmit");
        await preview.GetByRole(AriaRole.Textbox).First.FillAsync("Ana");
        await submit.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("OnValidSubmit · Ana");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
        await Expect(preview.GetByRole(AriaRole.Textbox).First).ToHaveValueAsync("");

        await SelectAsync(panel, "Chart");
        await Expect(preview.Locator("table")).ToContainTextAsync("Seg");
        await fields.GetByLabel("ShowDataTable", new() { Exact = true }).UncheckAsync();
        await Expect(preview.Locator("table")).ToHaveCountAsync(0);
        await fields.GetByLabel("AriaLabel", new() { Exact = true }).FillAsync("Volume semanal");
        await Expect(preview.Locator("svg[aria-label]")).ToHaveAttributeAsync("aria-label", "Volume semanal");
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("MultiSelect")]
    [InlineData("AutoComplete")]
    public async Task Edit_CitySelector_SynchronizesSelectionAndSnippet(string name)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        await SelectAsync(panel, name);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        var multiple = name == "MultiSelect";
        var auto = name == "AutoComplete";
        if (auto)
            await preview.GetByLabel("Cidade").FillAsync("Rec");
        else
            await preview.Locator(multiple ? "[role=combobox]" : ".omni-select-trigger").ClickAsync();
        await panel.Page.Locator(".omni-multiselect-popover, .preview").GetByText("Recife", new() { Exact = true }).First.ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("ValueChanged · Recife");
        Assert.Contains("Recife", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
        await panel.Page.Keyboard.PressAsync("Escape");
        if (multiple)
        {
            await Expect(fields.GetByLabel("Recife")).ToBeCheckedAsync();
            await fields.GetByLabel("Manaus").CheckAsync();
            await Expect(preview.Locator(".omni-multiselect-chip")).ToHaveCountAsync(2);
        }
        else
        {
            var value = fields.GetByRole(AriaRole.Combobox, new() { Name = "Value", Exact = true });
            await Expect(value).ToHaveValueAsync("Recife");
            await value.SelectOptionAsync("Manaus");
            if (auto)
                await Expect(preview.GetByLabel("Cidade")).ToHaveValueAsync("Manaus");
            else
                await Expect(preview).ToContainTextAsync("Manaus");
        }
    }

    [Fact]
    public async Task Edit_PreviewAndProperties_SynchronizesCodeAndResetsState()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        var value = fields.GetByLabel("Value", new() { Exact = true });
        foreach (var name in new[] { "Switch", "CheckBox" })
        {
            await SelectAsync(panel, name);
            var input = preview.GetByRole(AriaRole.Checkbox);
            await input.PressAsync("Space");
            await Expect(value).ToBeCheckedAsync();
            await Expect(panel.Locator("output")).ToContainTextAsync("ValueChanged");
            Assert.Contains("Value=\"true\"", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
            await fields.GetByLabel("Disabled", new() { Exact = true }).CheckAsync();
            await Expect(input).ToBeDisabledAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
            await Expect(input).ToBeEnabledAsync();
            await Expect(input).Not.ToBeCheckedAsync();
        }
        foreach (var name in new[] { "TextBox", "TextArea" })
        {
            await SelectAsync(panel, name);
            var input = preview.GetByLabel("Texto de exemplo");
            await input.FillAsync("<pedido>");
            await Expect(value).ToHaveValueAsync("<pedido>");
            Assert.Contains("&lt;pedido&gt;", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
            await value.FillAsync("Cliente");
            await Expect(input).ToHaveValueAsync("Cliente");
        }
        await SelectAsync(panel, "QtyStepper");
        await preview.Locator("button").Last.ClickAsync();
        await Expect(value).ToHaveValueAsync("3");
        await SelectAsync(panel, "ToggleButton");
        await preview.Locator("button").ClickAsync();
        await Expect(fields.GetByLabel("Active", new() { Exact = true })).ToBeCheckedAsync();
    }
}
