using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OmniLookupTests : TestContextBase
{
    [Fact]
    public void Select_ObjectsWithNullableKeysSL15_PublishesOnlyKeyAndClears()
    {
        var values = new List<int?>();
        var cut = Render<OmniLookup<string, int?>>(p => p
            .Add(c => c.Class, "custom")
            .Add(c => c.Style, "width:20rem")
            .AddUnmatched("data-source", "local")
            .Add(c => c.Clearable, true)
            .Add(c => c.Items, new[] { "Ana", "Bruno" })
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.ValueChanged, (int? value) => values.Add(value)));
        Assert.Equal("width:20rem", cut.Find(".omni-lookup.custom[data-source=local]").GetAttribute("style"));
        cut.Find(".omni-select-trigger").Click();
        cut.FindAll("[role=option]")[1].Click();
        Assert.Equal(5, cut.Instance.Value);
        Assert.Equal("Bruno", cut.Find(".omni-select-value").TextContent);
        cut.Find(".omni-input-clear").Click();
        Assert.Equal(new int?[] { 5, null }, values);
    }

    [Fact]
    public void Render_ExternalKeySL15_ResolvesLabelBeforeOpeningProvider()
    {
        var pages = 0;
        var cut = Render<OmniLookup<string, int>>(p => p
            .Add(c => c.Value, 3)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                pages++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["Bruno"], 1));
            })
            .Add(c => c.ResolveItems, (_, _) => ValueTask.FromResult<IReadOnlyList<string>>(["Ana"])));
        Assert.Equal("Ana", cut.Find(".omni-select-value").TextContent);
        Assert.Equal(0, pages);
        cut.Find(".omni-select-trigger").Click();
        cut.Find("[role=option]").Click();
        Assert.Equal(5, cut.Instance.Value);
        Assert.Equal(1, pages);
    }

    [Fact]
    public void Select_CustomTemplatesSL23_PresentsItemThenBoundKey()
    {
        var cut = Render<OmniLookup<string, int?>>(p => p
            .Add(c => c.Items, new[] { "Ana" })
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueTemplate, key => builder => builder.AddContent(0, $"ID {key}"))
            .Add(c => c.ItemTemplate, item => builder => builder.AddContent(0, $"Pessoa {item}")));
        cut.Find(".omni-select-trigger").Click();
        Assert.Contains("Pessoa Ana", cut.Find("[role=option]").TextContent);
        cut.Find("[role=option]").Click();
        Assert.Equal("ID 3", cut.Find(".omni-select-value").TextContent.Trim());
    }

    [Fact]
    public async Task ChangeParent_PendingChildSL26_CancelsAndClearsOnlyOnChange()
    {
        var changes = new List<int?>();
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniLookup<string, int?>>(p => p
            .Add(c => c.CascadeKey, "A")
            .Add(c => c.Value, 3)
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueChanged, (int? key) => changes.Add(key))
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                started.TrySetResult(token);
                return new ValueTask<OmniItemsPage<string>>(pending.Task);
            }));
        cut.Render(p => p.Add(c => c.CascadeKey, "A"));
        Assert.Empty(changes);
        var opening = cut.Find(".omni-select-trigger").ClickAsync(new());
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Render(p => p.Add(c => c.CascadeKey, "B"));
        pending.SetResult(new(["old"], 1));
        await opening;
        Assert.True(token.IsCancellationRequested);
        Assert.Null(Assert.Single(changes));
        Assert.Empty(cut.FindAll("[role=option]"));
        Assert.Null(cut.Instance.Value);
    }

    [Fact]
    public void Render_DeferredCompositeCascadeSL33_PreservesInitialKeyAndInvalidatesOnce()
    {
        var resolutions = 0;
        var changes = new List<int?>();
        var cut = Render<OmniLookup<string, int?>>(p => p
            .Add(c => c.CascadePending, true)
            .Add(c => c.Value, 3)
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ItemsProvider, (_, _) => throw new InvalidOperationException())
            .Add(c => c.ResolveItems, (_, _) =>
            {
                resolutions++;
                return ValueTask.FromResult<IReadOnlyList<string>>(["ABC"]);
            })
            .Add(c => c.ValueChanged, (int? value) => changes.Add(value)));
        Assert.Equal(0, resolutions);
        cut.Render(p => p.Add(c => c.CascadeKey, (1, 2)).Add(c => c.CascadePending, false));
        cut.WaitForAssertion(() => Assert.Equal(1, resolutions));
        Assert.Equal(3, cut.Instance.Value);
        cut.Render(p => p.Add(c => c.CascadeKey, (1, 2)));
        Assert.Empty(changes);
        cut.Render(p => p.Add(c => c.CascadeKey, (2, 2)));
        Assert.Null(Assert.Single(changes));
    }

    [Fact]
    public void TypeAhead_SecondaryKeySL46_CommitsProjectedKey()
    {
        var cut = Render<OmniLookup<string, string>>(p => p
            .Add(c => c.Items, new[] { "RJ:Rio", "SP:Campinas" })
            .Add(c => c.ValueSelector, item => item[..2])
            .Add(c => c.TextSelector, item => item[3..])
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                Mode = OptionMatchMode.StartsWith,
                Fields = item => [item[..2]]
            }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        trigger.KeyDown("s");
        trigger.KeyDown("Enter");
        Assert.Equal("SP", cut.Instance.Value);
    }

    [Fact]
    public async Task Open_CustomStatusSL47_ShowsLoadingFailureAndEmptyAfterSingleRetry()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        OmniItemsProviderErrorContext? error = null;
        var cut = Render<OmniLookup<string, string>>(p => p
            .Add(c => c.ValueSelector, item => item)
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
        var opening = cut.Find(".omni-select-trigger").ClickAsync(new());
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
