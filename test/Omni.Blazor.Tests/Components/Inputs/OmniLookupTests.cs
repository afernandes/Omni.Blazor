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
}
