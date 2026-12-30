using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniMultiSelect{TValue}"/>: root +
/// trigger rendering, chips visibility, and the cross-cutting splat. The
/// dropdown popup itself lives in <c>OmniPopover</c> and is exercised by
/// integration tests; here we only assert basic structure.
/// </summary>
public class OmniMultiSelectTests : TestContextBase
{
    [Theory]
    [InlineData("Enter")]
    [InlineData("ArrowDown")]
    [InlineData(" ")]
    public async Task OnKeyDown_SemRegistroJavaScript_AbreUmaVez(string key)
    {
        var calls = 0;
        var view = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, (_, _) =>
        {
            calls++;
            return ValueTask.FromResult(new OmniItemsPage<string>(["Centro"], 1));
        }));
        var trigger = view.Find(".omni-multiselect-trigger");
        await trigger.KeyDownAsync(new KeyboardEventArgs { Key = key });
        await trigger.KeyDownAsync(new KeyboardEventArgs { Key = key, Repeat = true });
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("aria-label", "Categorias")]
    [InlineData("aria-labelledby", "category-label")]
    public void Render_AccessibleName_LabelsCombobox(string attribute, string value)
    {
        var cut = Render<OmniMultiSelect<string>>(p => p.AddUnmatched(attribute, value));
        Assert.Equal(value, cut.Find("[role=combobox]").GetAttribute(attribute));
        Assert.False(cut.Find(".omni-multiselect").HasAttribute(attribute));
    }

    [Fact]
    public void Renders_root_with_base_class()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" }));

        Assert.NotNull(cut.Find("div.omni-multiselect"));
    }

    [Fact]
    public void Renders_placeholder_when_empty()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Placeholder, "Pick..."));

        Assert.Contains("Pick...", cut.Find("span.omni-multiselect-placeholder").TextContent);
    }

    [Fact]
    public void Renders_one_chip_per_selected_value()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b", "c" })
            .Add(c => c.Value, new[] { "a", "c" }));

        Assert.Equal(2, cut.FindAll("span.omni-multiselect-chip").Count);
    }

    [Fact]
    public void Disabled_applies_modifier_class()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Disabled, true));

        Assert.Contains("omni-multiselect-disabled", cut.Find("div.omni-multiselect").ClassName);
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Class, "custom-cls"));

        Assert.Contains("custom-cls", cut.Find("div.omni-multiselect").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Style, "min-width: 320px"));

        Assert.Equal("min-width: 320px", cut.Find("div.omni-multiselect").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .AddUnmatched("data-testid", "ms"));

        Assert.Equal("ms", cut.Find("div.omni-multiselect").GetAttribute("data-testid"));
    }

    // ── Shared multi-value contract: FormComponent<IEnumerable<TValue>> ──

    private sealed class Model
    {
        public IEnumerable<string>? Cats { get; set; }
    }

    [Fact]
    public void ValueExpression_builds_the_FieldIdentifier()
    {
        var model = new Model();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" })
            .Add(c => c.ValueExpression, () => model.Cats));

        Assert.True(cut.Instance.HasFieldIdentifier);
        Assert.Equal(nameof(Model.Cats), cut.Instance.FieldId.FieldName);
    }

    [Fact]
    public void Removing_a_chip_raises_ValueChanged_without_the_removed_value()
    {
        IEnumerable<string>? captured = null;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b", "c" })
            .Add(c => c.Value, new[] { "a", "c" })
            .Add(c => c.ValueChanged, (IEnumerable<string>? v) => captured = v));

        cut.FindAll("button.omni-multiselect-chip-x")[0].Click();

        Assert.NotNull(captured);
        Assert.Equal(["c"], captured);
    }

    [Fact]
    public void Required_rejects_an_empty_selection()
    {
        var model = new Model { Cats = Array.Empty<string>() };
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Value, model.Cats)
            .Add(c => c.ValueExpression, () => model.Cats)
            .Add(c => c.Required, true)
            .Add(c => c.OnlyValidateIfDirty, false));

        Assert.False(((IOmniFormComponent)cut.Instance).HasValue);
    }

    [Fact]
    public async Task Closing_popover_cancels_pending_provider_request()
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

        var cut = Render<OmniMultiSelect<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider));

        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        var closing = cut.Find(".omni-multiselect-trigger").ClickAsync(new());

        await Task.WhenAll(opening, closing).WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.True(observedToken.IsCancellationRequested);
    }

    [Fact]
    public async Task SearchAsync_NewQueryPending_HidesPreviousOptionsAndKeepsSelectedChips()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask<OmniItemsPage<string>> Load(OmniItemsRequest request, CancellationToken token)
        {
            if (request.Search is null) return ValueTask.FromResult(new OmniItemsPage<string>(["old"], 1));
            started.SetResult();
            return new(pending.Task);
        }
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, Load)
            .Add(c => c.Searchable, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.Value, new[] { "chosen" }));
        await cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        Assert.Contains("old", cut.Find("[role=option]").TextContent);

        var search = cut.Find(".omni-multiselect-search input").InputAsync("new");
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        var previousCount = cut.FindAll("[role=option]").Count;
        pending.SetResult(new(["new"], 1));
        await search;

        Assert.Equal(0, previousCount);
        Assert.Contains("chosen", cut.Find(".omni-multiselect-trigger").TextContent);
        Assert.Contains("new", cut.Find("[role=option]").TextContent);
    }

    [Fact]
    public async Task OnParametersSet_ProviderReplacedWhileOpen_CancelsOldOptions()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, (_, token) =>
        {
            started.SetResult(token);
            return new(pending.Task);
        }));
        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        var previous = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        cut.Render(p => p.Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["new"], 1))));
        pending.SetResult(new(["old"], 1));
        await opening;

        Assert.True(previous.IsCancellationRequested);
        Assert.Contains("new", cut.Find("[role=option]").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenAsync_InteractionBlocked_DoesNotQueryOrOfferRemoval(bool disabled)
    {
        var calls = 0;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["new"], 1));
            })
            .Add(c => c.Value, new[] { "chosen" })
            .Add(c => c.Disabled, disabled)
            .Add(c => c.ReadOnly, !disabled));
        await cut.InvokeAsync(() => cut.FindComponent<OmniPopover>().Instance.OpenChanged.InvokeAsync(true));

        Assert.Equal(0, calls);
        Assert.Empty(cut.FindAll(".omni-multiselect-chip-x"));
        Assert.Empty(cut.FindAll("[role=option]"));
        Assert.Equal("false", cut.Find(".omni-multiselect-trigger").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task OnParametersSet_BlockedDuringLoad_CancelsAndKeepsMenuClosed()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, (_, token) =>
        {
            started.SetResult(token);
            return new(pending.Task);
        }));
        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        cut.Render(p => p.Add(c => c.ReadOnly, true));
        pending.SetResult(new(["obsolete"], 1));
        await opening;

        Assert.True(token.IsCancellationRequested);
        Assert.Empty(cut.FindAll(".omni-multiselect-popover"));
        Assert.Equal("false", cut.Find(".omni-multiselect-trigger").GetAttribute("aria-busy"));
    }

    [Fact]
    public void Search_AccentSL02_MatchesLabelWithoutChangingChip()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "Sé", "Centro" })
            .Add(c => c.Searchable, true)
            .Add(c => c.Value, new[] { "Centro" }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-search input").Input("se");
        Assert.Contains("Sé", Assert.Single(cut.FindAll("[role=option]")).TextContent);
        Assert.Contains("Centro", cut.Find(".omni-multiselect-chip").TextContent);
    }

    [Fact]
    public void Render_LowerLimitWhileOpenSL03_ReloadsBoundedPage()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["a", "b"], 2))));
        cut.Find(".omni-multiselect-trigger").Click();
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        cut.Render(p => p.Add(c => c.MaxProviderItems, 1));
        Assert.Single(cut.FindAll("[role=option]"));
        Assert.Empty(cut.FindAll(".omni-select-load-more"));
    }

    [Fact]
    public void Clear_DuplicateValuesSL05_ShowsDistinctChipsAndClearsOnce()
    {
        var changes = 0;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" })
            .Add(c => c.Value, new[] { "a", "a", "b" })
            .Add(c => c.ShowClearAll, true)
            .Add(c => c.ValueChanged, _ => changes++));
        Assert.Equal(2, cut.FindAll(".omni-multiselect-chip").Count);
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-clear").Click();
        Assert.Empty(cut.FindAll(".omni-multiselect-chip"));
        Assert.False(((IOmniFormComponent)cut.Instance).HasValue);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Open_LargeMultipleSourceSL08_BoundsOptionsAndSelectsLastRow()
    {
        var cut = Render<OmniMultiSelect<int>>(p => p
            .Add(c => c.Items, Enumerable.Range(1, 1000).ToArray()));
        cut.Find(".omni-multiselect-trigger").Click();
        Assert.InRange(cut.FindAll("[role=option]").Count, 1, 38);
        var list = cut.Find("[role=listbox]");
        list.KeyDown("End");
        list.KeyDown("Enter");
        Assert.Equal([1000], cut.Instance.Value);
    }

    [Fact]
    public void Toggle_EquivalentValuesSL09_MatchesChipsAndOptions()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "ana", "bia" })
            .Add(c => c.Value, new[] { "Ana", "ANA" })
            .Add(c => c.ValueComparer, StringComparer.OrdinalIgnoreCase));
        Assert.Single(cut.FindAll(".omni-multiselect-chip"));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("[role=option][aria-selected=true]").Click();
        Assert.Empty(cut.Instance.Value!);
    }

    [Fact]
    public void Search_RemotePageReplacedSL10_PreservesSelectedLabel()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Searchable, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.ItemsProvider, (request, _) => ValueTask.FromResult(
                new OmniItemsPage<string>([request.Search is null ? "1:Ana" : "2:Bia"], 1))));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("[role=option]").Click();
        cut.Find(".omni-multiselect-search input").Input("Bia");
        Assert.Contains("1:Ana", cut.Find(".omni-multiselect-chip").TextContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_ScrollPagingSL13_RespectsOptInAndRetention(bool enabled)
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) => ValueTask.FromResult(
                new OmniItemsPage<string>([request.Skip.ToString()], 10)))
            .Add(c => c.MaxProviderItems, 2)
            .Add(c => c.ProviderPageSize, 1)
            .Add(c => c.LoadMoreOnScroll, enabled));
        cut.Find(".omni-multiselect-trigger").Click();
        var more = cut.Find("button[class$='-load-more']");
        Assert.Equal(enabled, more.HasAttribute("data-omni-load-next"));
        more.Click();
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        Assert.Empty(cut.FindAll("button[class$='-load-more']"));
    }

    [Fact]
    public void Render_ExternalKeysSL14_BatchesOnlyMissingValuesInSelectionOrder()
    {
        var requests = new List<string>();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "1:Ana" })
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.Value, new[] { "1", "3", "2", "3" })
            .Add(c => c.ResolveItems, (keys, _) =>
            {
                requests.Add(string.Join(",", keys));
                return ValueTask.FromResult<IReadOnlyList<string>>(["4:Unknown", "2:Bia", "3:Caio"]);
            }));
        cut.Render(p => p.Add(c => c.Placeholder, "new"));
        Assert.Equal(["3,2"], requests);
        Assert.Equal(["1:Ana", "3:Caio", "2:Bia"],
            cut.FindAll(".omni-multiselect-chip > span").Select(el => el.TextContent));
    }

    [Fact]
    public void Dispose_PendingResolutionSL14_CancelsToken()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken cancellation = default;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Value, new[] { "1" })
            .Add(c => c.ResolveItems, (_, token) =>
            {
                cancellation = token;
                return new ValueTask<IReadOnlyList<string>>(pending.Task);
            }));
        cut.Instance.Dispose();
        Assert.True(cancellation.IsCancellationRequested);
        pending.SetResult(["1"]);
    }

    [Fact]
    public void Input_FilteredGroupsSL16_RemovesEmptyHeadings()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A1", "B2" })
            .Add(c => c.Searchable, true)
            .Add(c => c.GroupSelector, value => value[..1]));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-search input").Input("2");
        Assert.Equal("B", Assert.Single(cut.FindAll("[role=group]")).GetAttribute("aria-label"));
        cut.Find("[role=option]").Click();
        Assert.Equal(["B2"], cut.Instance.Value);
    }

    [Fact]
    public void Render_CompactChipsSL17_OnlyLimitsUserAdditions()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b", "c", "d" })
            .Add(c => c.Value, new[] { "a", "b", "c" })
            .Add(c => c.MaxSelectedItems, 2)
            .Add(c => c.MaxVisibleChips, 1)
            .Add(c => c.CompactChips, true));
        Assert.Single(cut.FindAll(".omni-multiselect-compact .omni-multiselect-chip"));
        Assert.Equal("+2", cut.Find(".omni-multiselect-overflow").TextContent.Trim());
        cut.Find(".omni-multiselect-trigger").Click();
        var last = cut.FindAll("[role=option]").Last();
        Assert.Equal("true", last.GetAttribute("aria-disabled"));
        last.Click();
        Assert.Equal(["a", "b", "c"], cut.Instance.Value);
        cut.Find(".omni-multiselect-chip-x").Click();
        Assert.Equal("+1", cut.Find(".omni-multiselect-overflow").TextContent.Trim());
        cut.Find(".omni-multiselect-clear").Click();
        Assert.Empty(cut.Instance.Value!);
        Assert.Empty(cut.FindAll(".omni-multiselect-overflow"));
    }

    [Fact]
    public void SelectAll_RemoteQuerySL28_ExcludesKeysWithoutEnumeratingProvider()
    {
        var calls = 0;
        OptionResultSelection<string>? snapshot = null;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["A", "B"], 100000));
            })
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.Searchable, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ResultSelectionChanged, (OptionResultSelection<string>? result) => snapshot = result));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-search input").Input(" ab ");
        cut.Find(".omni-multiselect-clear").Click();
        var original = Assert.IsType<OptionResultSelection<string>>(snapshot);
        Assert.Equal("ab", original.Search);
        cut.Find("[role=option]").Click();
        Assert.Equal(99999, snapshot!.SelectedCount);
        Assert.Equal(["A"], snapshot.ExcludedKeys);
        Assert.Empty(original.ExcludedKeys);
        Assert.Empty(cut.Instance.Value ?? []);
        cut.Find("[role=option]").Click();
        Assert.Equal(100000, snapshot!.SelectedCount);
        Assert.Equal(2, calls);
        cut.Find(".omni-multiselect-search input").Input("cd");
        Assert.Null(snapshot);
        cut.Find(".omni-multiselect-clear").Click();
        cut.Render(p => p.Add(c => c.ProviderVersion, 2L));
        Assert.Null(snapshot);
        cut.Render(p => p.Add(c => c.MaxSelectedItems, 1));
        Assert.Empty(cut.FindAll(".omni-multiselect-clear"));
    }

    [Fact]
    public async Task RestoreResults_QuerySL31_ValidatesWithoutLoadingKeys()
    {
        var model = new Model { Cats = [] };
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(model);
        var edits = 0;
        context.OnFieldChanged += (_, _) => edits++;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.Value, model.Cats)
            .Add(c => c.ValueExpression, () => model.Cats)
            .Add(c => c.Required, true)
            .Add(c => c.MinSelectedItems, 2)
            .Add(c => c.MaxSelectedResults, 99999)
            .Add(c => c.ItemsProvider, (_, _) => throw new InvalidOperationException())
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.ResultSelectionChanged, (OptionResultSelection<string>? _) => { }));
        await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(new("q", 0, 100000, ["x"])));
        Assert.True(((IOmniFormComponent)cut.Instance).HasValue);
        Assert.True(context.IsModified());
        Assert.True(cut.Instance.IsDirty);
        Assert.Empty(model.Cats!);
        Assert.Empty(context.GetValidationMessages());
        await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(new("q", 0, 100000, [])));
        Assert.Single(context.GetValidationMessages());
        await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(new("q", 0, 1, [])));
        Assert.Single(context.GetValidationMessages());
        await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(null));
        Assert.False(((IOmniFormComponent)cut.Instance).HasValue);
        Assert.Single(context.GetValidationMessages());
        Assert.Equal(4, edits);
    }

    [Fact]
    public void Click_GlobalResultsSL31_NotifiesFieldAndValidatesLastExclusion()
    {
        var model = new Model { Cats = [] };
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(model);
        var changes = 0;
        context.OnFieldChanged += (_, _) => changes++;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.Value, model.Cats)
            .Add(c => c.ValueExpression, () => model.Cats)
            .Add(c => c.Required, true)
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["A"], 1)))
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.ResultSelectionChanged, (OptionResultSelection<string>? _) => { }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-clear").Click();
        Assert.Equal(1, changes);
        Assert.True(((IOmniFormComponent)cut.Instance).HasValue);
        Assert.Empty(context.GetValidationMessages());
        cut.Find("[role=option]").Click();
        Assert.Equal(2, changes);
        Assert.False(((IOmniFormComponent)cut.Instance).HasValue);
        Assert.Single(context.GetValidationMessages());
        cut.Find("[role=option]").Click();
        Assert.Equal(3, changes);
        Assert.Empty(context.GetValidationMessages());
    }

    [Fact]
    public async Task RestoreResults_OverlappingCallbacksSL36_OnlyValidatesLatestScope()
    {
        var model = new Model { Cats = [] };
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(model);
        var changes = 0;
        context.OnFieldChanged += (_, _) => changes++;
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMultiSelect<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => model.Cats)
            .Add(c => c.Required, true)
            .Add(c => c.ItemsProvider, (_, _) => throw new InvalidOperationException())
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.ResultSelectionChanged, async (OptionResultSelection<string>? selection) =>
            {
                if (selection is null) return;
                started.TrySetResult();
                await pending.Task;
            }));
        var restoring = cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(new("old", 0, 100000, [])));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(null));
        pending.SetResult();
        await restoring;
        Assert.Null(cut.Instance.ResultSelection);
        Assert.Equal(1, changes);
        Assert.Single(context.GetValidationMessages());
    }

    [Fact]
    public void Paste_MixedCodesSL37_CommitsOnceOrRejectsWholeBatch()
    {
        var changes = 0;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A", "B", "C", "D" })
            .Add(c => c.AllowPaste, true)
            .Add(c => c.DisabledSelector, x => x == "D")
            .Add(c => c.MaxSelectedItems, 2)
            .Add(c => c.ValueChanged, (IEnumerable<string>? _) => changes++));
        cut.Find(".omni-multiselect-trigger").Click();
        foreach (var bad in new[] { "A;X", "A,D", "A B", "A,B,C" })
        {
            cut.Find("textarea").Input(bad);
            cut.Find(".omni-choice-apply").Click();
            Assert.Single(cut.FindAll("[role=alert]"));
            Assert.Equal(0, changes);
        }
        cut.Find("textarea").Input("b\r\n A;B");
        cut.Find(".omni-choice-apply").Click();
        Assert.Equal(["B", "A"], cut.Instance.Value);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task Paste_RemoteBatchSL37_CancelsOnVersionChange()
    {
        var pending = new TaskCompletionSource<IReadOnlyDictionary<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>([], 0)))
            .Add(c => c.AllowPaste, true)
            .Add(c => c.ResolvePastedItems, (codes, token) =>
            {
                calls++;
                Assert.Equal(["a", "b"], codes);
                ready.TrySetResult(token);
                return new(pending.Task);
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("textarea").Input("a;b;a");
        var applying = cut.Find(".omni-choice-apply").ClickAsync(new());
        var ct = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Render(p => p.Add(c => c.ProviderVersion, 2L));
        pending.SetResult(new Dictionary<string, string> { ["a"] = "A", ["b"] = "B" });
        await applying;
        Assert.True(ct.IsCancellationRequested);
        Assert.Equal(1, calls);
        Assert.Empty(cut.Instance.Value ?? []);
    }

    [Fact]
    public void Create_UnmatchedSearchSL38_RequiresExplicitActionAndHonorsLimit()
    {
        var items = new List<string> { "A" };
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, items)
            .Add(c => c.Searchable, true)
            .Add(c => c.MaxSelectedItems, 1)
            .Add(c => c.CreateItem, (text, _) =>
            {
                items.Add(text);
                return ValueTask.FromResult(text);
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("input").Input("A");
        Assert.Empty(cut.FindAll(".omni-choice-create"));
        cut.Find("input").Input(" B ");
        Assert.Single(items);
        cut.Find(".omni-choice-create").Click();
        Assert.Equal(["B"], cut.Instance.Value);
        Assert.Equal(["A", "B"], items);
        cut.Find("input").Input("C");
        Assert.Empty(cut.FindAll(".omni-choice-create"));
    }

    [Fact]
    public async Task Create_ChangedSearchSL38_DiscardsLateReturn()
    {
        var pending = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Searchable, true)
            .Add(c => c.CreateItem, (_, token) =>
            {
                started.TrySetResult(token);
                return new(pending.Task);
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("input").Input("old");
        var creating = cut.Find(".omni-choice-create").ClickAsync(new());
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Find("input").Input("new");
        pending.SetResult("old");
        await creating;
        Assert.True(token.IsCancellationRequested);
        Assert.Empty(cut.Instance.Value ?? []);
    }

    [Fact]
    public void Click_ShortcutsSL39_RespectsAvailabilityOrderAndHistoryLimit()
    {
        IReadOnlyList<string> recent = ["B", "A", "D", "X", "Y", "Z", "1", "2", "3", "4", "5"];
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A", "B", "D" })
            .Add(c => c.DisabledSelector, item => item == "D")
            .Add(c => c.FavoriteValues, new[] { "A", "D", "missing" })
            .Add(c => c.RecentValues, recent)
            .Add(c => c.RecentValuesChanged, values => recent = values));
        cut.Find(".omni-multiselect-trigger").Click();
        var buttons = cut.FindAll(".omni-choice-shortcuts button");
        Assert.Equal(["A", "B"], buttons.Select(button => button.TextContent.Trim()));
        buttons[0].Click();
        Assert.Equal(["A"], cut.Instance.Value);
        Assert.Equal(10, recent.Count);
        Assert.Equal(["A", "B"], recent.Take(2));
        Assert.Single(cut.FindAll(".omni-choice-shortcuts button"));
    }

    [Fact]
    public void Input_AccentInsensitiveSuffixSL40_MarksOnlyFinalMatch()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "cafe Café" })
            .Add(c => c.Searchable, true)
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                Mode = OptionMatchMode.EndsWith,
                HighlightMatches = true
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("input").Input("cafe");
        Assert.Equal("Café", Assert.Single(cut.FindAll("mark")).TextContent);
        cut.Find("[role=option]").Click();
        Assert.Equal(["cafe Café"], cut.Instance.Value);
    }

    [Fact]
    public void Paste_RemoteBoundarySL42_RejectsOverflowAndRetriesOneAtomicRequest()
    {
        var calls = 0;
        var changes = 0;
        Exception? failure = null;
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>([], 0)))
            .Add(c => c.AllowPaste, true)
            .Add(c => c.ActionFailed, (Exception error) => failure = error)
            .Add(c => c.ValueChanged, (IEnumerable<string>? _) => changes++)
            .Add(c => c.ResolvePastedItems, (codes, token) =>
            {
                if (++calls == 1) throw new InvalidOperationException();
                return ValueTask.FromResult<IReadOnlyDictionary<string, string>>(codes.ToDictionary(x => x));
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        var codes = Enumerable.Range(1, 500).Select(n => $"P{n}").ToArray();
        cut.Find("textarea").Input(string.Join(',', codes.Append("extra")));
        cut.Find(".omni-choice-apply").Click();
        Assert.Equal(0, calls);
        cut.Find("textarea").Input(string.Join(',', codes.Append("P1")));
        cut.Find(".omni-choice-apply").Click();
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal(0, changes);
        cut.Find(".omni-choice-apply").Click();
        Assert.Equal(2, calls);
        Assert.Equal(1, changes);
        Assert.Equal(codes, cut.Instance.Value);
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Theory]
    [InlineData("source")]
    [InlineData("value")]
    [InlineData("edit")]
    public async Task Paste_ConflictingEditSL44_CancelsAndRejectsStaleKeys(string change)
    {
        var pending = new TaskCompletionSource<IReadOnlyDictionary<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A", "B" })
            .Add(c => c.AllowPaste, true)
            .Add(c => c.ResolvePastedItems, (_, token) =>
            {
                started.TrySetResult(token);
                return new(pending.Task);
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("textarea").Input("B");
        var applying = cut.Find(".omni-choice-apply").ClickAsync(new());
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        switch (change)
        {
            case "source":
                cut.Render(p => p.Add(c => c.Items, new[] { "C" }));
                break;
            case "value":
                cut.Render(p => p.Add(c => c.Value, new[] { "A" }));
                break;
            default:
                cut.FindAll("[role=option]")[0].Click();
                break;
        }
        pending.SetResult(new Dictionary<string, string> { ["B"] = "B" });
        await applying;
        Assert.True(token.IsCancellationRequested);
        if (change == "source") Assert.Empty(cut.Instance.Value ?? []);
        else Assert.Equal(["A"], cut.Instance.Value);
    }

    [Fact]
    public async Task Click_OverlappingEditsSL44_OnlyLatestEditPublishesRecents()
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var history = new List<string>();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A", "B" })
            .Add(c => c.ValueChanged, async (IEnumerable<string>? keys) =>
            {
                if (keys?.Count() == 1)
                {
                    started.TrySetResult();
                    await pending.Task;
                }
            })
            .Add(c => c.RecentValuesChanged, keys => history.AddRange(keys)));
        cut.Find(".omni-multiselect-trigger").Click();
        var first = cut.FindAll("[role=option]")[0].ClickAsync(new());
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.FindAll("[role=option]")[1].ClickAsync(new());
        pending.SetResult();
        await first;
        Assert.Equal(["A", "B"], cut.Instance.Value);
        Assert.Equal(["B"], history);
    }

    [Theory]
    [InlineData("aria-label", "Categories")]
    [InlineData("aria-labelledby", "external-label")]
    public void Open_ChoiceDialogSL45_InheritsFieldName(string attribute, string label)
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .AddUnmatched(attribute, label)
            .Add(c => c.AdaptivePanel, true));
        cut.Find(".omni-multiselect-trigger").Click();
        var dialog = cut.Find("[role=dialog]");
        Assert.Equal(label, dialog.GetAttribute(attribute));
        Assert.False(dialog.HasAttribute(attribute == "aria-label" ? "aria-labelledby" : "aria-label"));
    }

    [Theory]
    [InlineData("restore")]
    [InlineData("toggle")]
    [InlineData("clear")]
    public async Task SelectResults_PendingValidationSL51_NewerModelOrClearWins(string mode)
    {
        var model = new Model { Cats = ["initial"] };
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(model);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = 0;
        Func<IEnumerable<string>?, CancellationToken, Task<string?>> validate = (_, token) =>
        {
            started.TrySetResult(token);
            return pending.Task;
        };
        var cut = Render<OmniMultiSelect<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.Value, model.Cats)
            .Add(c => c.ValueExpression, () => model.Cats)
            .Add(c => c.ValueChanged, (IEnumerable<string>? keys) => model.Cats = keys)
            .Add(c => c.Validation, validate)
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["A"], 100)))
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.ResultSelectionChanged, (OptionResultSelection<string>? _) => events++));
        Task action;
        if (mode == "toggle")
        {
            cut.Find(".omni-multiselect-trigger").Click();
            action = cut.FindAll(".omni-multiselect-clear")[0].ClickAsync(new());
        }
        else
        {
            action = cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(new("old", 0, 100, [])));
        }

        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        if (mode == "clear")
            await cut.InvokeAsync(() => cut.Instance.RestoreResultsAsync(null));
        else
        {
            model.Cats = ["external"];
            cut.Render(p => p.Add(c => c.Value, model.Cats));
        }
        pending.SetResult(mode == "clear" ? null : "obsolete");
        await action;
        Assert.Null(cut.Instance.ResultSelection);
        Assert.Equal(0, events);
        Assert.Empty(context.GetValidationMessages());
        if (mode != "clear")
        {
            Assert.True(token.IsCancellationRequested);
            Assert.Equal(["external"], cut.Instance.Value);
        }
    }

    [Fact]
    public async Task Search_ProviderReplacedWhileResettingResultsSL56_PreservesNewPages()
    {
        var reset = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new List<int>();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["old"], 1)))
            .Add(c => c.ProviderPageSize, 1)
            .Add(c => c.AllowSelectAllResults, true)
            .Add(c => c.Searchable, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ResultSelectionChanged, async (OptionResultSelection<string>? selection) =>
            {
                if (selection is not null) return;
                started.TrySetResult();
                await reset.Task;
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-clear").Click();
        var search = cut.Find(".omni-multiselect-search input").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "next" });
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            cut.Render(p => p.Add(c => c.ItemsProvider, (request, _) =>
            {
                requests.Add(request.Skip);
                return ValueTask.FromResult(new OmniItemsPage<string>([$"{request.Search}-{request.Skip}"], 2));
            }));
            cut.Find("button[class$='-load-more']").Click();
        }
        finally
        {
            reset.TrySetResult();
        }
        await search;
        Assert.Equal([0, 1], requests);
        Assert.Equal(["next-0", "next-1"], cut.FindAll("[role=option]").Select(x => x.TextContent.Trim()));
    }
}
