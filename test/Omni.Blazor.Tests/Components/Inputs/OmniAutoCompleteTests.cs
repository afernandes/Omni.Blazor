using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniAutoComplete{TItem}"/>: input
/// rendering, chevron vs clear button, and the cross-cutting splat. Dropdown
/// search/filter is covered indirectly through user-driven input events.
/// </summary>
public class OmniAutoCompleteTests : TestContextBase
{
    [Fact]
    public void KeyDown_ComposingEnter_DoesNotAcceptHighlightedOption()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p.Add(c => c.Items, new[] { "abc" }));
        var input = cut.Find("input");
        input.Input("a");
        input.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter", IsComposing = true });
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Null(cut.Instance.Value);
        input.KeyDown("Enter");
        Assert.Equal("abc", cut.Instance.Value);
    }

    [Fact]
    public void Render_CollapsedTrigger_OmitsMissingPopupReference()
    {
        var cut = Render<OmniAutoComplete<string>>();
        Assert.Null(cut.Find("input").GetAttribute("aria-controls"));
    }

    [Fact]
    public void Renders_input_with_autocomplete_classes()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? ""));

        var root = cut.Find("div.omni-autocomplete");
        Assert.Contains("omni-input-group", root.ClassName);
        Assert.NotNull(cut.Find("input.omni-autocomplete-input"));
    }

    [Fact]
    public void Shows_chevron_when_no_value()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? ""));

        // The right slot holds a chevron span (not the clear button).
        Assert.Empty(cut.FindAll("button.omni-input-clear"));
    }

    [Fact]
    public void Shows_clear_button_when_Clearable_and_Value_present()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Value, "abc")
            .Add(c => c.Clearable, true));

        Assert.NotEmpty(cut.FindAll("button.omni-input-clear"));
    }

    [Fact]
    public void Disabled_propagates_to_input()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Disabled, true));

        Assert.True(cut.Find("input").HasAttribute("disabled"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Class, "custom-cls"));

        Assert.Contains("custom-cls", cut.Find("div.omni-autocomplete").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Style, "min-width: 240px"));

        Assert.Equal("min-width: 240px", cut.Find("div.omni-autocomplete").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .AddUnmatched("data-testid", "ac"));

        Assert.Equal("ac", cut.Find("div.omni-autocomplete").GetAttribute("data-testid"));
    }

    // ── ParameterState: derived state recomputes only when Value changes ──

    [Fact]
    public void Initial_Value_seeds_recompute_on_first_render()
    {
        // Derived state (RecomputeCount) populates on first detect cycle.
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Value, "alpha"));

        Assert.Equal(1, cut.Instance.RecomputeCount);
    }

    [Fact]
    public void Recompute_does_not_fire_when_unrelated_params_change()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Value, "alpha"));

        var baseline = cut.Instance.RecomputeCount;
        cut.Render(p => p
            .Add(c => c.Class, "new-cls")
            .Add(c => c.Style, "color: red")
            .AddUnmatched("data-foo", "bar"));

        Assert.Equal(baseline, cut.Instance.RecomputeCount);
    }

    [Fact]
    public void Render_ExternalSelection_UpdatesAndClearsSearchWithoutOverwritingTyping()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, text => text.ToUpperInvariant())
            .Add(c => c.Value, "Recife"));
        cut.Find("input").Input("draft");
        cut.Render(p => p.Add(c => c.Value, "Recife"));
        Assert.Equal("draft", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.Value, "Manaus"));
        Assert.Equal("MANAUS", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.Value, (string?)null));
        Assert.Equal("", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Recompute_fires_when_Value_changes()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.TextSelector, s => s ?? "")
            .Add(c => c.Value, "alpha"));

        var baseline = cut.Instance.RecomputeCount;
        cut.Render(p => p.Add(c => c.Value, "beta"));

        Assert.Equal(baseline + 1, cut.Instance.RecomputeCount);
    }

    [Fact]
    public async Task Open_AfterEscape_ActivatesFirstLocalOption()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "First", "Last" })
            .Add(c => c.TextSelector, value => value));
        var input = cut.Find("input");
        await input.FocusAsync(new());
        input.KeyDown("End");
        Assert.Equal("Last", cut.Find(".omni-autocomplete-option.omni-active").TextContent);
        input.KeyDown("Escape");
        input.KeyDown("ArrowDown");
        Assert.Equal("First", cut.Find(".omni-autocomplete-option.omni-active").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Retry_FailedNextPage_DoesNotSelectHiddenResult(bool keyboard)
    {
        string? selection = null;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) => request.Skip == 0
                ? ValueTask.FromResult(new OmniItemsPage<string>(["Ana"], 2))
                : throw new InvalidOperationException("Page unavailable"))
            .Add(c => c.ProviderPageSize, 1)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ValueChanged, value => selection = value)
            .Add(c => c.TextSelector, value => value));

        await cut.Find("input").FocusAsync(new());
        await cut.Find(".omni-autocomplete-load-more").ClickAsync(new());
        Assert.Empty(cut.FindAll("[role=option]"));
        var retry = cut.Find("[role=alert] button");
        if (keyboard)
            await cut.Find("input").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        else
            await retry.ClickAsync(new());
        Assert.Null(selection);
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Equal("Ana", cut.Find("[role=option]").TextContent.Trim());
        await cut.Find("input").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        Assert.Equal("Ana", selection);
    }

    [Fact]
    public async Task ItemsProvider_cancels_superseded_search_and_latest_result_wins()
    {
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken firstToken = default;

        async ValueTask<OmniItemsPage<string>> Provider(
            OmniItemsRequest request,
            CancellationToken cancellationToken)
        {
            if (request.Search == "primeiro")
            {
                firstToken = cancellationToken;
                firstStarted.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return new OmniItemsPage<string>([request.Search ?? "vazio"], 1);
        }

        var cut = Render<OmniAutoComplete<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider)
            .Add(component => component.DebounceMs, 0)
            .Add(component => component.TextSelector, value => value));
        var input = cut.Find("input");

        var first = input.InputAsync("primeiro");
        await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        var second = input.InputAsync("segundo");

        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.WaitForAssertion(() =>
        {
            Assert.True(firstToken.IsCancellationRequested);
            Assert.Equal("segundo", cut.Find(".omni-autocomplete-option").TextContent.Trim());
        });
    }

    [Fact]
    public async Task ItemsProvider_enforces_page_and_retained_item_limits()
    {
        var requests = new List<OmniItemsRequest>();
        ValueTask<OmniItemsPage<string>> Provider(
            OmniItemsRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            requests.Add(request);
            var items = Enumerable.Range(request.Skip, 10).Select(index => $"item-{index}").ToArray();
            return ValueTask.FromResult(new OmniItemsPage<string>(items, 100));
        }

        var cut = Render<OmniAutoComplete<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider)
            .Add(component => component.ProviderPageSize, 2)
            .Add(component => component.MaxProviderItems, 3)
            .Add(component => component.DebounceMs, 0)
            .Add(component => component.TextSelector, value => value));

        await cut.Find("input").FocusAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".omni-autocomplete-option").Count));
        await cut.Find(".omni-autocomplete-load-more").ClickAsync(new());

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(3, cut.FindAll(".omni-autocomplete-option").Count);
            Assert.Empty(cut.FindAll(".omni-autocomplete-load-more"));
            Assert.Collection(requests,
                first => Assert.Equal((0, 2), (first.Skip, first.Take)),
                second => Assert.Equal((2, 1), (second.Skip, second.Take)));
        });
    }

    [Fact]
    public async Task Disposal_cancels_pending_provider_request()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observedToken = default;
        async ValueTask<OmniItemsPage<string>> Provider(
            OmniItemsRequest request,
            CancellationToken cancellationToken)
        {
            observedToken = cancellationToken;
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new OmniItemsPage<string>([], 0);
        }

        var cut = Render<OmniAutoComplete<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider)
            .Add(component => component.DebounceMs, 0)
            .Add(component => component.TextSelector, value => value));
        var pending = cut.Find("input").InputAsync("consulta");
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        await cut.Instance.DisposeAsync();
        await pending.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        Assert.True(observedToken.IsCancellationRequested);
    }

    [Fact]
    public async Task Provider_failure_is_reported_and_retry_can_recover()
    {
        var attempts = 0;
        Exception? reported = null;
        ValueTask<OmniItemsPage<string>> Provider(
            OmniItemsRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++attempts == 1) throw new InvalidOperationException("falha esperada");
            return ValueTask.FromResult(new OmniItemsPage<string>(["recuperado"], 1));
        }

        var cut = Render<OmniAutoComplete<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider)
            .Add(component => component.DebounceMs, 0)
            .Add(component => component.ItemsProviderFailed, exception => reported = exception)
            .Add(component => component.TextSelector, value => value));

        await cut.Find("input").FocusAsync(new());
        cut.WaitForAssertion(() =>
        {
            Assert.IsType<InvalidOperationException>(reported);
            Assert.NotNull(cut.Find("[role='alert']"));
        });
        await cut.Find("[role='alert'] button").ClickAsync(new());

        cut.WaitForAssertion(() =>
            Assert.Equal("recuperado", cut.Find(".omni-autocomplete-option").TextContent.Trim()));
    }

    [Fact]
    public async Task SearchAsync_NewQueryPending_EnterCannotSelectPreviousResult()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? selected = null;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) => request.Search == "new"
                ? new ValueTask<OmniItemsPage<string>>(pending.Task)
                : ValueTask.FromResult(new OmniItemsPage<string>(["old"], 1)))
            .Add(c => c.ValueChanged, value => selected = value)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.TextSelector, item => item));
        var input = cut.Find("input");
        await input.InputAsync("old");
        Assert.Equal("old", cut.Find("[role=option]").TextContent.Trim());

        var search = input.InputAsync("new");
        cut.WaitForAssertion(() => Assert.Equal("true", input.GetAttribute("aria-busy")));
        input.KeyDown("Enter");
        pending.SetResult(new(["new"], 1));
        await search;

        Assert.Null(selected);
        Assert.Equal("new", cut.Find("[role=option]").TextContent.Trim());
        input.KeyDown("Enter");
        Assert.Equal("new", selected);
    }

    [Fact]
    public async Task OnParametersSet_OpenSearchChangesToLocalSource_IgnoresRemoteResult()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                started.SetResult(token);
                return new(pending.Task);
            })
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.TextSelector, item => item));
        var query = cut.Find("input").InputAsync("item");
        var previous = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        cut.Render(p => p.Add(c => c.ItemsProvider, (OmniItemsProvider<string>?)null)
            .Add(c => c.Items, new[] { "local item", "other" }));
        pending.SetResult(new(["remote item"], 1));
        await query;

        Assert.True(previous.IsCancellationRequested);
        Assert.Equal("local item", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim());
    }

    [Theory]
    [InlineData("value")]
    [InlineData("disabled")]
    [InlineData("readonly")]
    public async Task OnParametersSet_PendingSearchInvalidated_CancelsAndCloses(string reason)
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                started.SetResult(token);
                return new(pending.Task);
            })
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.TextSelector, item => item));

        var query = cut.Find("input").InputAsync("old");
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Render(p => p
            .Add(c => c.Disabled, reason == "disabled")
            .Add(c => c.ReadOnly, reason == "readonly")
            .Add(c => c.Value, reason == "value" ? "selected" : null));
        pending.SetResult(new(["old"], 1));
        await query;

        Assert.True(token.IsCancellationRequested);
        Assert.Equal("false", cut.Find("input").GetAttribute("aria-expanded"));
        Assert.Equal("false", cut.Find("input").GetAttribute("aria-busy"));
        if (reason == "value") Assert.Equal("selected", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Search_AccentsAndSpacesSL02_MatchesComposedAndDecomposedLabels()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "São Paulo", "Sa\u0303o José", "Porto" }));
        cut.Find("input").Input(" SAO ");
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
    }

    [Fact]
    public async Task Search_LowerLimitDuringRequestSL03_CancelsAndReplacesPendingPage()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        ValueTask<OmniItemsPage<string>> Load(OmniItemsRequest request, CancellationToken cancellation)
        {
            if (request.Take == 1)
                return ValueTask.FromResult(new OmniItemsPage<string>(["new"], 1));
            token = cancellation;
            return new(pending.Task);
        }

        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, Load)
            .Add(c => c.DebounceMs, 0));
        var search = cut.Find("input").InputAsync("n");
        cut.WaitForAssertion(() => Assert.True(token.CanBeCanceled));
        cut.Render(p => p.Add(c => c.MaxProviderItems, 1));
        pending.SetResult(new(["old", "obsolete"], 2));
        await search;
        Assert.True(token.IsCancellationRequested);
        Assert.Equal("new", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim());
    }

    [Fact]
    public void Input_LargeLocalSourceSL07_BoundsOptionsAndFiltersAllRows()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, Enumerable.Range(1, 1000).Select(n => $"Item {n}").ToArray()));
        var input = cut.Find("input");
        input.Input("Item");
        Assert.InRange(cut.FindAll("[role=option]").Count, 1, 38);
        input.Input("1000");
        Assert.Equal("Item 1000", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim());
    }

    [Fact]
    public void Input_EquivalentSuggestionSL09_PreservesBoundIdentity()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "ANA" })
            .Add(c => c.Value, "Ana")
            .Add(c => c.ValueComparer, StringComparer.OrdinalIgnoreCase));
        cut.Find("input").Input("an");
        cut.Find("[role=option][aria-selected=true]").Click();
        Assert.Equal("Ana", cut.Instance.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_ScrollPagingSL13_RespectsOptInAndRetention(bool enabled)
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) => ValueTask.FromResult(
                new OmniItemsPage<string>([request.Skip.ToString()], 10)))
            .Add(c => c.MaxProviderItems, 2)
            .Add(c => c.ProviderPageSize, 1)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.LoadMoreOnScroll, enabled));
        cut.Find("input").Input("x");
        var more = cut.Find("button[class$='-load-more']");
        Assert.Equal(enabled, more.HasAttribute("data-omni-load-next"));
        more.Click();
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        Assert.Empty(cut.FindAll("button[class$='-load-more']"));
    }

    [Fact]
    public void Search_GroupedSuggestionsSL16_PreservesSourceOrder()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "A1", "B1", "A12" })
            .Add(c => c.GroupSelector, value => value[..1]));
        var input = cut.Find("input");
        input.Input("1");
        Assert.Equal(3, cut.FindAll("[role=group]").Count);
        input.KeyDown("ArrowDown");
        input.KeyDown("Enter");
        Assert.Equal("B1", cut.Instance.Value);
    }

    [Theory]
    [InlineData(OptionMatchMode.Contains, "ao", false, false, 2)]
    [InlineData(OptionMatchMode.StartsWith, "sao", false, false, 1)]
    [InlineData(OptionMatchMode.EndsWith, "sao", false, false, 1)]
    [InlineData(OptionMatchMode.Exact, "sao", false, false, 0)]
    [InlineData(OptionMatchMode.StartsWith, "sao", true, false, 0)]
    [InlineData(OptionMatchMode.StartsWith, "são", true, true, 0)]
    public void Input_LocalOperatorsSL20_HonorsCaseAndAccents(
        OptionMatchMode mode, string query, bool accents, bool casing, int expected)
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "São Paulo", "Vila São" })
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                Mode = mode,
                MatchAccents = accents,
                MatchCase = casing
            }));
        cut.Find("input").Input(query);
        Assert.Equal(expected, cut.FindAll("[role=option]").Count);
    }

    [Fact]
    public void Input_RankedMatchesSL40_HighlightsOriginalTextAndEscapesMarkup()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.Items, new[] { "Vila São", "São <img> São", "Rua São" })
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                HighlightMatches = true,
                Relevance = (item, _) => item.StartsWith("São", StringComparison.Ordinal) ? 1 : 0
            }));
        cut.Find("input").Input("sao");
        var rows = cut.FindAll("[role=option]");
        Assert.Equal(["São <img> São", "Vila São", "Rua São"], rows.Select(row => row.TextContent.Trim()));
        Assert.Equal(4, cut.FindAll("mark").Count);
        Assert.Empty(cut.FindAll("img"));
    }

    [Fact]
    public async Task Open_CustomStatusSL47_ShowsLoadingFailureAndEmptyAfterSingleRetry()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        OmniItemsProviderErrorContext? error = null;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ItemsProvider, (_, _) => ++calls == 1
                ? new ValueTask<OmniItemsPage<string>>(pending.Task)
                : ValueTask.FromResult(new OmniItemsPage<string>([], 0)))
            .Add(c => c.LoadingTemplate, builder => builder.AddContent(0, "waiting-status"))
            .Add(c => c.EmptyTemplate, builder => builder.AddContent(0, "empty-status"))
            .Add(c => c.ErrorTemplate, context => builder =>
            {
                error = context;
                builder.AddContent(0, "failed-status");
            }));
        var opening = cut.Find("input").InputAsync("query");
        cut.WaitForAssertion(() => Assert.Contains("waiting-status", cut.Markup));
        pending.SetException(new InvalidOperationException());
        await opening;
        Assert.Contains("failed-status", cut.Markup);
        var failure = Assert.IsType<OmniItemsProviderErrorContext>(error);
        await cut.InvokeAsync(failure.RetryAsync);
        await cut.InvokeAsync(failure.RetryAsync);
        Assert.Equal(2, calls);
        Assert.Contains("empty-status", cut.Markup);
        Assert.DoesNotContain("failed-status", cut.Markup);
        Assert.DoesNotContain("waiting-status", cut.Markup);
    }
}
