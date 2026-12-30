using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OmniMultiLookupTests : TestContextBase
{
    [Fact]
    public void Select_MultipleObjectsSL19_EmitsDistinctOrderedKeys()
    {
        var changes = new List<int[]>();
        var cut = Render<OmniMultiLookup<string, int>>(p => p
            .Add(c => c.Class, "test")
            .Add(c => c.Style, "width:100%")
            .AddUnmatched("data-source", "states")
            .Add(c => c.Items, new[] { "Ana", "Bruno", "Bia" })
            .Add(c => c.Value, new[] { 3 })
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueChanged, (IEnumerable<int>? keys) => changes.Add(keys!.ToArray())));
        Assert.Equal("width:100%", cut.Find(".omni-multilookup.test[data-source=states]").GetAttribute("style"));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.FindAll("[role=option]")[1].Click();
        Assert.Equal([3, 5], Assert.Single(changes));
        cut.FindAll(".omni-multiselect-chip-x")[0].Click();
        Assert.Equal([5], changes.Last());
    }

    [Fact]
    public void Render_RemoteKeysSL19_ResolvesWithoutPagingAndHonorsLimit()
    {
        var pages = 0;
        var cut = Render<OmniMultiLookup<string, int>>(p => p
            .Add(c => c.Value, new[] { 3 })
            .Add(c => c.MaxSelectedItems, 1)
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ResolveItems, (_, _) => ValueTask.FromResult<IReadOnlyList<string>>(["Ana"]))
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                pages++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["Bruno"], 1));
            }));
        Assert.Contains("Ana", cut.Find(".omni-multiselect-chip").TextContent);
        Assert.Equal(0, pages);
        cut.Find(".omni-multiselect-trigger").Click();
        Assert.Equal(1, pages);
        Assert.Equal("true", cut.Find("[role=option]").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Input_SecondaryFieldSL20_FindsKeyAbsentFromLabel()
    {
        var cut = Render<OmniMultiLookup<string, string>>(p => p
            .Add(c => c.Items, new[] { "SP:São Paulo", "RJ:Rio" })
            .Add(c => c.ValueSelector, item => item[..2])
            .Add(c => c.TextSelector, item => item[3..])
            .Add(c => c.Searchable, true)
            .Add(c => c.SearchOptions, new OptionSearch<string> { Fields = item => item.Split(':') }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find(".omni-multiselect-search input").Input("sp");
        Assert.Contains("São Paulo", Assert.Single(cut.FindAll("[role=option]")).TextContent);
    }

    [Fact]
    public void Render_CustomTemplatesSL23_KeepsAccessibleNamesAndRemoval()
    {
        var cut = Render<OmniMultiLookup<string, int>>(p => p
            .Add(c => c.Items, new[] { "Ana" })
            .Add(c => c.Value, new[] { 3 })
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.GroupSelector, _ => "Equipe")
            .Add(c => c.GroupHeaderTemplate, group => builder => builder.AddContent(0, $"Grupo {group}"))
            .Add(c => c.ItemTemplate, item => builder => builder.AddContent(0, $"Pessoa {item}"))
            .Add(c => c.ChipTemplate, key => builder => builder.AddContent(0, $"ID {key}")));
        Assert.Contains("ID 3", cut.Find(".omni-multiselect-chip").TextContent);
        cut.Find(".omni-multiselect-trigger").Click();
        Assert.Equal("Equipe", cut.Find("[role=group]").GetAttribute("aria-label"));
        Assert.Contains("Grupo Equipe", cut.Find(".omni-option-heading").TextContent);
        Assert.Contains("Pessoa Ana", cut.Find("[role=option]").TextContent);
        Assert.Equal("Ana", cut.Find("[role=option]").GetAttribute("aria-label"));
        Assert.Contains("Ana", cut.Find(".omni-multiselect-chip-x").GetAttribute("aria-label"));
        cut.Find(".omni-multiselect-chip-x").Click();
        Assert.Empty(cut.Instance.Value!);
    }

    [Fact]
    public void Open_SearchableLookupSL24_LabelsInputAndPreservesBoundKey()
    {
        var cut = Render<OmniMultiLookup<string, string>>(p => p
            .Add(c => c.AriaLabel, "Destinos")
            .Add(c => c.Items, new[] { "São Paulo" })
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.ValueSelector, item => item)
            .Add(c => c.Searchable, true)
            .Add(c => c.Value, new[] { "São Paulo" }));
        cut.Find(".omni-multiselect-trigger").Click();
        var input = cut.Find(".omni-multiselect-search input");
        Assert.Contains("Destinos", input.GetAttribute("aria-label"));
        input.Input("inexistente");
        Assert.Empty(cut.FindAll("[role=option]"));
        Assert.Equal("São Paulo", Assert.Single(cut.Instance.Value!));
    }

    [Fact]
    public void ClearParent_ExistingKeysSL26_DropsSelectionAndChips()
    {
        var cut = Render<OmniMultiLookup<string, int>>(p => p
            .Add(c => c.CascadeKey, "A")
            .Add(c => c.Items, new[] { "Ana" })
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.Value, new[] { 3 }));
        Assert.Single(cut.FindAll(".omni-multiselect-chip"));
        cut.Render(p => p.Add(c => c.CascadeKey, (object?)null));
        Assert.Empty(cut.Instance.Value!);
        Assert.Empty(cut.FindAll(".omni-multiselect-chip"));
    }

    [Fact]
    public void Render_DeferredParentsSL33_WaitsForCompleteKey()
    {
        var cut = Render<OmniMultiLookup<string, int>>(p => p
            .Add(c => c.CascadePending, true)
            .Add(c => c.Value, new[] { 3 })
            .Add(c => c.Items, new[] { "ABC" })
            .Add(c => c.ValueSelector, item => item.Length)
            .Add(c => c.TextSelector, item => item));
        cut.Render(p => p.Add(c => c.CascadeKey, (1, 2, 3)).Add(c => c.CascadePending, false));
        Assert.Equal([3], cut.Instance.Value);
        cut.Render(p => p.Add(c => c.CascadeKey, (1, 2, 4)));
        Assert.Empty(cut.Instance.Value!);
    }

    [Fact]
    public void Input_RankedLabelsSL46_ProjectsScoresAndHighlightToItems()
    {
        var cut = Render<OmniMultiLookup<string, string>>(p => p
            .Add(c => c.Items, new[] { "A:Café longo", "B:Café", "C:Chá" })
            .Add(c => c.ValueSelector, item => item[..1])
            .Add(c => c.TextSelector, item => item[2..])
            .Add(c => c.Searchable, true)
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                HighlightMatches = true,
                Relevance = (item, term) => -item.Length
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        cut.Find("input").Input("cafe");
        var options = cut.FindAll("[role=option]");
        Assert.Equal(2, options.Count);
        Assert.Equal("Café", options[0].TextContent.Trim());
        Assert.Equal(2, cut.FindAll("mark").Count);
        options[0].Click();
        Assert.Equal(["B"], cut.Instance.Value);
    }

    [Fact]
    public async Task Open_CustomStatusSL47_ShowsLoadingFailureAndEmptyAfterSingleRetry()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        OmniItemsProviderErrorContext? error = null;
        var cut = Render<OmniMultiLookup<string, string>>(p => p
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
        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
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
