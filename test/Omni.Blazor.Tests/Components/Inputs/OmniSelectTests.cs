using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniSelect{TValue}"/> — now a custom
/// dropdown (matching OmniAutoComplete): trigger + panel, placeholder, opening,
/// option rendering, selection (identity / ValueSelector / enum), size, disabled,
/// and the cross-cutting splat.
/// </summary>
public class OmniSelectTests : TestContextBase
{
    [Fact]
    public void Render_CollapsedTrigger_OmitsMissingPopupReference()
    {
        var cut = Render<OmniSelect<string>>();
        Assert.Null(cut.Find(".omni-select-trigger").GetAttribute("aria-controls"));
    }

    [Fact]
    public void OnKeyDown_ModifiedOrComposingArrow_KeepsPanelClosed()
    {
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.Items, new[] { "a", "b" }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.KeyDown(new KeyboardEventArgs { Key = "ArrowDown", CtrlKey = true });
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        trigger.KeyDown(new KeyboardEventArgs { Key = "ArrowDown", IsComposing = true });
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        cut.Render(p => p.Add(c => c.ReadOnly, true));
        Assert.Equal("true", trigger.GetAttribute("aria-readonly"));
        trigger.KeyDown("ArrowDown");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Renders_trigger_with_base_class()
    {
        var cut = Render<OmniSelect<string>>();
        Assert.Contains("omni-select", cut.Find(".omni-select").ClassName);
        Assert.NotNull(cut.Find(".omni-select-trigger"));
    }

    [Fact]
    public void Shows_placeholder_when_no_value()
    {
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.Placeholder, "Selecione..."));
        Assert.Contains("Selecione...", cut.Find(".omni-select-placeholder").TextContent);
    }

    [Fact]
    public void Applies_explicit_accessible_name_to_combobox_trigger()
    {
        var cut = Render<OmniSelect<string>>(parameters => parameters
            .Add(component => component.AriaLabel, "Cidade"));

        Assert.Equal("Cidade", cut.Find(".omni-select-trigger").GetAttribute("aria-label"));
    }

    [Fact]
    public void Closed_by_default_opens_on_trigger_click()
    {
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.Items, new[] { "a", "b" }));
        Assert.Empty(cut.FindAll(".omni-select-panel"));
        cut.Find(".omni-select-trigger").Click();
        Assert.NotNull(cut.Find(".omni-select-panel"));
        Assert.Equal(2, cut.FindAll(".omni-select-option").Count);
    }

    [Fact]
    public void Keyboard_activation_ignores_the_native_synthetic_click()
    {
        var cut = Render<OmniSelect<string>>(parameters => parameters
            .Add(component => component.Items, new[] { "a", "b" }));
        var trigger = cut.Find(".omni-select-trigger");

        trigger.KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.NotEmpty(cut.FindAll(".omni-select-panel"));

        // A native button dispatches click after Enter/Space. It must not undo
        // the state transition already performed by the keyboard handler.
        trigger.Click();
        Assert.NotEmpty(cut.FindAll(".omni-select-panel"));
    }

    [Fact]
    public void Options_render_text_via_TextSelector()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" })
            .Add(c => c.TextSelector, v => v?.ToUpperInvariant() ?? ""));
        cut.Find(".omni-select-trigger").Click();
        var opts = cut.FindAll(".omni-select-option");
        Assert.Equal("A", opts[0].TextContent.Trim());
        Assert.Equal("B", opts[1].TextContent.Trim());
    }

    [Fact]
    public void Selecting_option_sets_value_identity()
    {
        string? captured = null;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "x", "y" })
            .Add(c => c.Value, "x")
            .Add(c => c.ValueChanged, v => captured = v));

        cut.Find(".omni-select-trigger").Click();
        cut.FindAll(".omni-select-option")[1].Click(); // "y"
        Assert.Equal("y", captured);
    }

    [Fact]
    public void Selecting_option_with_ValueSelector()
    {
        string? captured = null;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "x", "y" })
            .Add(c => c.ValueSelector, v => v)
            .Add(c => c.TextSelector, v => v ?? "")
            .Add(c => c.Value, "x")
            .Add(c => c.ValueChanged, v => captured = v));

        cut.Find(".omni-select-trigger").Click();
        cut.FindAll(".omni-select-option")[1].Click();
        Assert.Equal("y", captured);
    }

    private enum Fruit { Apple, Banana, Cherry }

    [Fact]
    public void Selecting_enum_value()
    {
        Fruit captured = Fruit.Apple;
        var cut = Render<OmniSelect<Fruit>>(p => p
            .Add(c => c.Items, new[] { Fruit.Apple, Fruit.Banana, Fruit.Cherry })
            .Add(c => c.Value, Fruit.Apple)
            .Add(c => c.ValueChanged, v => captured = v));

        cut.Find(".omni-select-trigger").Click();
        var opts = cut.FindAll(".omni-select-option");
        Assert.Equal("Cherry", opts[2].TextContent.Trim());
        opts[2].Click();
        Assert.Equal(Fruit.Cherry, captured);
    }

    [Fact]
    public void Selected_value_is_shown_in_the_trigger()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "Alpha", "Beta" })
            .Add(c => c.Value, "Beta"));
        Assert.Contains("Beta", cut.Find(".omni-select-value").TextContent);
    }

    [Fact]
    public void Selected_option_is_marked()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" })
            .Add(c => c.Value, "b"));
        cut.Find(".omni-select-trigger").Click();
        var opts = cut.FindAll(".omni-select-option");
        Assert.Contains("omni-selected", opts[1].ClassName);
        Assert.DoesNotContain("omni-selected", opts[0].ClassName);
    }

    [Theory]
    [InlineData(ComponentSize.Sm, "omni-input-sm")]
    [InlineData(ComponentSize.Lg, "omni-input-lg")]
    public void Size_maps_to_class(ComponentSize size, string expected)
    {
        Assert.Contains(expected, Render<OmniSelect<string>>(p => p.Add(c => c.Size, size)).Find(".omni-select").ClassName);
    }

    [Fact]
    public void Disabled_sets_trigger_attribute()
    {
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.Disabled, true));
        Assert.True(cut.Find(".omni-select-trigger").HasAttribute("disabled"));
    }

    [Fact]
    public void Appends_Class_Style_and_splats_attributes()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Class, "custom-cls")
            .Add(c => c.Style, "min-width: 200px")
            .AddUnmatched("data-testid", "sel1"));
        var root = cut.Find(".omni-select");
        Assert.Contains("custom-cls", root.ClassName);
        Assert.Contains("min-width: 200px", root.GetAttribute("style") ?? "");
        Assert.Equal("sel1", root.GetAttribute("data-testid"));
    }

    [Fact]
    public async Task ItemsProvider_pages_with_a_hard_retention_limit()
    {
        var requests = new List<OmniItemsRequest>();
        ValueTask<OmniItemsPage<string>> Provider(
            OmniItemsRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            requests.Add(request);
            var items = Enumerable.Range(request.Skip, 10).Select(index => $"opção-{index}").ToArray();
            return ValueTask.FromResult(new OmniItemsPage<string>(items, 50));
        }

        var cut = Render<OmniSelect<string>>(parameters => parameters
            .Add(component => component.ItemsProvider, Provider)
            .Add(component => component.ProviderPageSize, 2)
            .Add(component => component.MaxProviderItems, 3));

        await cut.Find(".omni-select-trigger").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".omni-select-option").Count));
        await cut.Find(".omni-select-load-more").ClickAsync(new());

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(3, cut.FindAll(".omni-select-option").Count);
            Assert.Empty(cut.FindAll(".omni-select-load-more"));
            Assert.Collection(requests,
                first => Assert.Equal((0, 2), (first.Skip, first.Take)),
                second => Assert.Equal((2, 1), (second.Skip, second.Take)));
        });
    }

    [Fact]
    public async Task OpenAsync_ReloadPending_DoesNotCommitPreviousOptions()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reload = false;
        string? selected = null;
        ValueTask<OmniItemsPage<string>> Load(OmniItemsRequest request, CancellationToken token)
        {
            if (!reload) return ValueTask.FromResult(new OmniItemsPage<string>(["old"], 1));
            started.SetResult();
            return new(pending.Task);
        }
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, Load)
            .Add(c => c.ValueChanged, value => selected = value));
        var trigger = cut.Find(".omni-select-trigger");
        await trigger.ClickAsync(new());
        Assert.Contains("old", cut.Find(".omni-select-option").TextContent);
        trigger.KeyDown("Escape");
        reload = true;
        var opening = trigger.ClickAsync(new());
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        trigger.KeyDown("Home");
        trigger.KeyDown("Enter");
        pending.SetResult(new(["new"], 1));
        await opening;

        Assert.Null(selected);
        Assert.Contains("new", cut.Find(".omni-select-option").TextContent);
    }

    [Fact]
    public void OnParametersSet_ValueExpressionChanges_TracksCurrentField()
    {
        var first = new { Name = "first" };
        var second = new { Name = "second" };
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.ValueExpression, () => first.Name));

        cut.Render(p => p.Add(c => c.ValueExpression, () => second.Name));

        Assert.True(cut.Instance.HasFieldIdentifier);
        Assert.Same(second, cut.Instance.FieldId.Model);
    }

    [Fact]
    public async Task OnParametersSet_ProviderVersionChangesWhileOpen_ReloadsOptions()
    {
        var current = "old";
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>([current], 1))));
        await cut.Find(".omni-select-trigger").ClickAsync(new());
        Assert.Contains("old", cut.Find(".omni-select-option").TextContent);

        current = "new";
        cut.Render(p => p.Add(c => c.ProviderVersion, 1L));

        Assert.Contains("new", cut.Find(".omni-select-option").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnParametersSet_InteractionBlocked_ClosesAndRemovesClearAction(bool disabled)
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "first", "second" })
            .Add(c => c.Value, "first")
            .Add(c => c.Clearable, true));
        cut.Find(".omni-select-trigger").Click();
        Assert.NotEmpty(cut.FindAll(".omni-select-option"));

        cut.Render(p => p.Add(c => c.Disabled, disabled).Add(c => c.ReadOnly, !disabled));

        Assert.Empty(cut.FindAll(".omni-input-clear"));
        Assert.Equal("false", cut.Find(".omni-select-trigger").GetAttribute("aria-expanded"));
        Assert.Empty(cut.FindAll(".omni-select-option"));
    }

    [Fact]
    public void Open_SelectedIdentifierSL01_HighlightsProjectedOptionAndTracksReplacement()
    {
        var items = new List<string> { "a:Ana", "b:Bia" };
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, items)
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.Value, "b"));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        Assert.Equal("b:Bia", cut.Find(".omni-active").TextContent.Trim());
        items.RemoveAt(0);
        cut.Render(p => p.Add(c => c.Items, items));
        Assert.Equal(trigger.GetAttribute("aria-activedescendant"), cut.Find(".omni-active").Id);
        trigger.KeyDown("Enter");
        Assert.Equal("b", cut.Instance.Value);
    }

    [Fact]
    public void Open_RepeatedNullValuesSL01_KeepsUniqueIdsAndNoSelection()
    {
        var cut = Render<OmniSelect<string?>>(p => p
            .Add(c => c.Items, new string?[] { null, "A", "A" }));
        cut.Find(".omni-select-trigger").Click();
        Assert.Equal(3, cut.FindAll("[role=option]").Select(option => option.Id).Distinct().Count());
        Assert.Empty(cut.FindAll("[aria-selected=true]"));
    }

    [Fact]
    public void TypeAhead_AccentAndReopeningSL02_FindsNewPrefix()
    {
        var cut = Render<OmniSelect<string>>(p => p.Add(c => c.Items, new[] { "B", "Água", "C" }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        trigger.KeyDown("a");
        Assert.Equal("Água", cut.Find(".omni-active").TextContent.Trim());
        trigger.KeyDown("Escape");
        trigger.Click();
        trigger.KeyDown("c");
        Assert.Equal("C", cut.Find(".omni-active").TextContent.Trim());
    }

    [Fact]
    public void Render_LowerLimitWhileOpenSL03_ReloadsBoundedPage()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["a", "b"], 2))));
        cut.Find(".omni-select-trigger").Click();
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        cut.Render(p => p.Add(c => c.MaxProviderItems, 1));
        Assert.Single(cut.FindAll("[role=option]"));
        Assert.Empty(cut.FindAll(".omni-select-load-more"));
    }

    [Fact]
    public void Open_LargeSourceSL04_BoundsRenderedOptions()
    {
        var cut = Render<OmniSelect<int>>(p => p.Add(c => c.Items, Enumerable.Range(1, 1000).ToArray()));
        cut.Find(".omni-select-trigger").Click();
        var count = cut.FindAll("[role=option]").Count;
        Assert.InRange(count, 1, 38);
        Assert.Single(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void Open_RehydratedObjectsSL09_UsesLogicalIdentityWithoutRepublishing()
    {
        var changes = 0;
        var current = new Uri("https://example.org/old");
        var cut = Render<OmniSelect<Uri>>(p => p
            .Add(c => c.Items, new[] { new Uri("https://other.org/"), new Uri("https://example.org/new") })
            .Add(c => c.Value, current)
            .Add(c => c.ValueComparer, EqualityComparer<Uri>.Create(
                (x, y) => x?.Host == y?.Host, x => x.Host.GetHashCode()))
            .Add(c => c.ValueChanged, _ => changes++));
        var trigger = cut.Find(".omni-select-trigger");
        Assert.Contains("/new", trigger.TextContent);
        trigger.Click();
        cut.Find(".omni-active[aria-selected=true]").Click();
        Assert.Same(current, cut.Instance.Value);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Open_RemotePageReplacedSL10_PreservesLabelUntilSourceInvalidation()
    {
        var calls = 0;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(
                new OmniItemsPage<string>([++calls == 1 ? "1:Ana" : "2:Bia"], 1))));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        cut.Find("[role=option]").Click();
        trigger.Click();
        Assert.Equal("1:Ana", trigger.TextContent.Trim());
        cut.Render(p => p.Add(c => c.ProviderVersion, 1L));
        Assert.Equal("1", trigger.TextContent.Trim());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Open_ScrollPagingSL13_RespectsOptInAndRetention(bool enabled)
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) => ValueTask.FromResult(
                new OmniItemsPage<string>([request.Skip.ToString()], 10)))
            .Add(c => c.MaxProviderItems, 2)
            .Add(c => c.ProviderPageSize, 1)
            .Add(c => c.LoadMoreOnScroll, enabled));
        cut.Find(".omni-select-trigger").Click();
        var more = cut.Find("button[class$='-load-more']");
        Assert.Equal(enabled, more.HasAttribute("data-omni-load-next"));
        more.Click();
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        Assert.Empty(cut.FindAll("button[class$='-load-more']"));
    }

    [Fact]
    public void Render_ReplacedKeySL14_CancelsStaleResolutionWithoutPublishing()
    {
        var first = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var changes = 0;
        CancellationToken previous = default;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Value, "1")
            .Add(c => c.ValueChanged, _ => changes++)
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.ResolveItems, (keys, token) =>
            {
                if (keys[0] == "2") return ValueTask.FromResult<IReadOnlyList<string>>(["2:Bia"]);
                previous = token;
                return new ValueTask<IReadOnlyList<string>>(first.Task);
            }));
        cut.Render(p => p.Add(c => c.Value, "2"));
        Assert.True(previous.IsCancellationRequested);
        first.SetResult(["1:Ana"]);
        Assert.Equal("2:Bia", cut.Find(".omni-select-value").TextContent);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Render_ActiveResolverFailsSL14_ReportsFailureAndKeepsKey()
    {
        Exception? failure = null;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Value, "unresolved")
            .Add(c => c.ResolveFailed, error => failure = error)
            .Add(c => c.ResolveItems, (_, _) => throw new InvalidOperationException()));
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal("unresolved", cut.Find(".omni-select-value").TextContent);
    }

    [Fact]
    public void KeyDown_GroupHeadersSL16_SkipsHeadingsAndExposesGroupNames()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, new[] { "A1", "A2", "B1" })
            .Add(c => c.GroupSelector, value => value[..1]));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        Assert.Equal(["A", "B"], cut.FindAll("[role=group]").Select(el => el.GetAttribute("aria-label")));
        Assert.Equal(3, cut.FindAll("[role=option]").Count);
        trigger.KeyDown("End");
        Assert.Equal(cut.FindAll("[role=option]")[2].Id, trigger.GetAttribute("aria-activedescendant"));
        trigger.KeyDown("Enter");
        Assert.Equal("B1", cut.Instance.Value);
    }

    [Theory]
    [InlineData(true, 38, "100000")]
    [InlineData(false, 50, null)]
    public void Open_LargeProviderSL21_UsesAbsoluteSizeOnlyWhenEnabled(bool ranges, int size, string? total)
    {
        var requests = new List<OmniItemsRequest>();
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.VirtualizeProvider, ranges)
            .Add(c => c.ItemsProvider, (request, _) =>
            {
                requests.Add(request);
                var rows = Enumerable.Range(request.Skip, request.Take).Select(n => n.ToString()).ToArray();
                return ValueTask.FromResult(new OmniItemsPage<string>(rows, 100000));
            }));
        cut.Find(".omni-select-trigger").Click();
        Assert.Equal(size, Assert.Single(requests).Take);
        Assert.Equal(total, cut.Find("[role=option]").GetAttribute("aria-setsize"));
        Assert.Equal(!ranges, cut.FindAll(".omni-select-load-more").Count > 0);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 2, 0)]
    [InlineData(10, 4, 1)]
    public void Open_TransientFailuresSL22_RetriesOnlyWithinBudget(int retries, int expected, int errors)
    {
        var calls = 0;
        var failures = 0;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                if (++calls == 2 && retries == 1)
                    return ValueTask.FromResult(new OmniItemsPage<string>(["ok"], 1));
                throw new TimeoutException();
            })
            .Add(c => c.RetryPolicy, retries == 0 ? null : new OptionRetryPolicy { MaxRetries = retries, Delay = TimeSpan.Zero })
            .Add(c => c.ItemsProviderFailed, _ => failures++));
        cut.Find(".omni-select-trigger").Click();
        Assert.Equal(expected, calls);
        Assert.Equal(errors, failures);
        if (errors == 0) Assert.Contains("ok", cut.Find("[role=option]").TextContent);
    }

    [Fact]
    public async Task Load_SupersededDuringBackoffSL22_CancelsRetry()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        var calls = 0;
        ValueTask<OmniItemsPage<string>> Fail(OmniItemsRequest request, CancellationToken token)
        {
            calls++;
            throw new TimeoutException();
        }

        var pending = coordinator.LoadAsync(Fail, new("old", 0, 10), TimeSpan.Zero,
            Xunit.TestContext.Current.CancellationToken, retryPolicy: new OptionRetryPolicy { Delay = TimeSpan.FromSeconds(5) });
        var page = await coordinator.LoadAsync((_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["new"], 1)),
            new("new", 0, 10), TimeSpan.Zero, Xunit.TestContext.Current.CancellationToken);
        Assert.Null(await pending.WaitAsync(TimeSpan.FromSeconds(2), Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(1, calls);
        Assert.Equal("new", Assert.Single(page!.Items));
    }

    [Fact]
    public async Task Load_NonTransientErrorSL22_DoesNotRetry()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        var calls = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() => coordinator.LoadAsync((_, _) =>
        {
            calls++;
            throw new InvalidOperationException();
        }, new(null, 0, 5), TimeSpan.Zero, Xunit.TestContext.Current.CancellationToken, retryPolicy: new OptionRetryPolicy()));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Refresh_NewRangeVersionSL24_ReplacesRowsAndTotal()
    {
        var total = 100000;
        OmniItemsProvider<string> provider = (request, _) =>
            ValueTask.FromResult(new OmniItemsPage<string>(
                Enumerable.Range(request.Skip, Math.Min(request.Take, total - request.Skip))
                    .Select(n => $"{total}-{n}").ToArray(), total));
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.VirtualizeProvider, true)
            .Add(c => c.ItemsProvider, provider));
        cut.Find(".omni-select-trigger").Click();
        Assert.Equal("100000", cut.Find("[role=option]").GetAttribute("aria-setsize"));
        total = 2;
        cut.Render(p => p.Add(c => c.ProviderVersion, 1));
        Assert.Equal(2, cut.FindAll("[role=option]").Count);
        Assert.Equal("2", cut.Find("[role=option]").GetAttribute("aria-setsize"));
        Assert.Contains("2-0", cut.Find("[role=option]").TextContent);
    }

    [Fact]
    public void TypeAhead_RankedAccentSL46_ActivatesBestMatchWithoutReordering()
    {
        var rows = new[] { "Café longo", "Chá", "Café" };
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.Items, rows)
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                Relevance = (item, term) => -item.Length,
                HighlightMatches = true
            }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        trigger.KeyDown("e");
        Assert.Equal(rows, cut.FindAll("[role=option]").Select(row => row.TextContent.Trim()));
        Assert.Equal("é", cut.Find(".omni-active mark").TextContent);
        trigger.KeyDown("Enter");
        Assert.Equal("Café", cut.Instance.Value);
    }

    [Fact]
    public void TypeAhead_RemoteSL46_KeepsProviderPriority()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["X", "ABC", "A"], 3)))
            .Add(c => c.SearchOptions, new OptionSearch<string> { Relevance = (item, term) => -item.Length }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        trigger.KeyDown("a");
        Assert.Equal("ABC", cut.Find(".omni-active").TextContent.Trim());
    }

    [Fact]
    public async Task Retry_PreviousErrorSL47_CannotReloadNewSourceOrClosedPanel()
    {
        var calls = 0;
        OmniItemsProviderErrorContext? error = null;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                calls++;
                throw new InvalidOperationException();
            })
            .Add(c => c.ErrorTemplate, context => builder =>
            {
                error = context;
                builder.AddContent(0, "failed");
            }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        var previous = Assert.IsType<OmniItemsProviderErrorContext>(error);
        cut.Render(p => p.Add(c => c.ProviderVersion, 2L));
        Assert.Equal(2, calls);
        await cut.InvokeAsync(previous.RetryAsync);
        Assert.Equal(2, calls);
        var current = Assert.IsType<OmniItemsProviderErrorContext>(error);
        trigger.KeyDown("Escape");
        await cut.InvokeAsync(current.RetryAsync);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Close_RemoteSelectionSL50_KeepsOnlyChosenLabelWithoutResolvingAgain()
    {
        var resolutions = 0;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["A:Ana", "B:Bruno"], 2)))
            .Add(c => c.ValueSelector, item => item?[..1])
            .Add(c => c.TextSelector, item => item?[2..] ?? "")
            .Add(c => c.ResolveItems, (_, _) =>
            {
                resolutions++;
                return ValueTask.FromResult<IReadOnlyList<string>>([]);
            }));
        cut.Find(".omni-select-trigger").Click();
        cut.FindAll("[role=option]")[1].Click();
        cut.Render(p => p.Add(c => c.Value, "B"));
        Assert.Equal("Bruno", cut.Find(".omni-select-value").TextContent.Trim());
        Assert.Equal(0, resolutions);
    }

    [Fact]
    public void Render_ExternalKeyMappingChangedSL57_RehydratesLabelWithoutChangingValue()
    {
        var edits = 0;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["A:B:Ana"], 1)))
            .Add(c => c.ValueSelector, item => item?.Split(':')[0])
            .Add(c => c.TextSelector, item => item?.Split(':')[^1] ?? "")
            .Add(c => c.ValueChanged, _ => edits++));
        cut.Find(".omni-select-trigger").Click();
        cut.Find("[role=option]").Click();
        Assert.Equal("Ana", cut.Find(".omni-select-value").TextContent.Trim());
        cut.Render(p => p
            .Add(c => c.Value, "A")
            .Add(c => c.ValueSelector, item => item?.Split(':')[1])
            .Add(c => c.ResolveItems, (_, _) => ValueTask.FromResult<IReadOnlyList<string>>(["C:A:Carla"])));
        cut.WaitForAssertion(() => Assert.Equal("Carla", cut.Find(".omni-select-value").TextContent.Trim()));
        Assert.Equal("A", cut.Instance.Value);
        Assert.Equal(1, edits);
    }
}
