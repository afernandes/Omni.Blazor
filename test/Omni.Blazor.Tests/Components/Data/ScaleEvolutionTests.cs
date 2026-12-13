using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Spreadsheet;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class ScaleEvolutionTests : TestContextBase
{
    [Fact]
    public async Task Render_MillionRowsAndThousandColumns_KeepsWindowBounded()
    {
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Columns, GridColumnWindowTests.Columns(count: 1000))
            .Add(g => g.Data, Enumerable.Range(0, 1_000_000).ToArray())
            .Add(g => g.Virtualize, true).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.ColumnOverscan, 0));
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 99_500, 500));
        Assert.Equal("1000", cut.Find("table").GetAttribute("aria-colcount"));
        Assert.InRange(cut.FindAll("thead th").Count, 2, 12);
        Assert.NotEmpty(cut.FindAll("th[aria-colindex='998']"));
        Assert.InRange(cut.FindAll("tbody tr").Count, 2, 102 + 2 * cut.Instance.OverscanCount);
    }

    [Fact]
    public void Render_FiveHundredFields_ChangesOnlyLastValue()
    {
        var values = new string?[500];
        var cut = Render<Microsoft.AspNetCore.Components.Forms.EditForm>(p => p
            .Add(f => f.Model, values)
            .Add(f => f.ChildContent, _ => builder =>
            {
                for (int i = 0; i < values.Length; i++)
                {
                    var index = i;
                    builder.OpenComponent<OmniTextBox>(0);
                    builder.SetKey(i);
                    builder.AddAttribute(1, "Name", $"field{i}");
                    builder.AddAttribute(2, "Value", values[i]);
                    builder.AddAttribute(3, "ValueChanged",
                        Microsoft.AspNetCore.Components.EventCallback.Factory.Create<string?>(this,
                            value => values[index] = value));
                    builder.CloseComponent();
                }
            }));
        var inputs = cut.FindAll("input");
        Assert.Equal(500, inputs.Count);
        inputs[^1].Input("last");
        Assert.Equal("last", Assert.Single(values, value => value is not null));
    }

    [Fact]
    public async Task Search_TenThousandRequests_KeepsLatestSuggestion()
    {
        var calls = 0;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (request, token) =>
            {
                token.ThrowIfCancellationRequested();
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>([request.Search!], 1));
            })
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.TextSelector, value => value));
        var input = cut.Find("input");
        for (var i = 0; i < 10_000; i++)
            await input.InputAsync($"query{i}");
        Assert.Equal(10_000, calls);
        Assert.Contains("query9999", cut.Markup);
    }

    [Fact]
    public void Calculate_MillionLogicalCells_StoresOnlyUsedCells()
    {
        var sheet = new Worksheet("Scale", 10_000, 100);
        sheet.Apply([(new(9999, 99), "2"), (new(0, 0), "=CV10000+1")]);
        Assert.Equal(3m, sheet.Value(new(0, 0)));
        Assert.Equal(2, sheet.Used.Count());
    }

    [Fact]
    public void Restore_HundredWidgets_PreservesLastWidget()
    {
        var layout = new DashboardLayout(Enumerable.Range(1, 100)
            .Select(i => new DashboardWidget($"w{i}", $"Widget {i}")).ToArray());
        Assert.True(layout.TryRestore(layout.Move("w100", 0).Export(), out var restored));
        Assert.Equal("w100", restored.Widgets[0].Id);
        Assert.Equal(100, restored.Widgets.Count);
    }
}
