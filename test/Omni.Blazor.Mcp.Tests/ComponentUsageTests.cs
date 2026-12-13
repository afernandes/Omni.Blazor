using Xunit;

namespace Omni.Blazor.Mcp.Tests;

public sealed class ComponentUsageTests
{
    [Fact]
    public void ValidateComponent_InvalidArguments_ReportsUnknownMissingAndInvalidValues()
    {
        var catalog = ComponentCatalog.Load(null);
        var result = OmniCatalogTools.ValidateComponent(catalog, "OmniButton", new()
        {
            ["Variant"] = "Wrong",
            ["Disabled"] = "No",
            ["NotAParameter"] = "Text"
        });
        Assert.Contains("Unknown parameter: NotAParameter", result);
        Assert.Contains("Variant expects", result);
        Assert.Contains("Disabled expects", result);
        Assert.Contains("Required parameter: Value", OmniCatalogTools.ValidateComponent(catalog, "OmniStat", []));
        Assert.Contains("Unknown component", OmniCatalogTools.ValidateComponent(catalog, "OmniMissing", []));
    }

    [Fact]
    public void ValidateComponent_ValidArguments_AcceptsLiteralsAndDefersExpressions()
    {
        var catalog = ComponentCatalog.Load(null);
        var result = OmniCatalogTools.ValidateComponent(catalog, "OmniButton", new()
        {
            ["Variant"] = "ButtonVariant.Primary",
            ["Disabled"] = "@isBusy",
            ["ChildContent"] = "Save"
        });
        Assert.Contains("checked literals match", result);
        Assert.Equal("/showcase/datagrid", catalog.Get("OmniDataGrid")?.ShowcaseRoute);
    }
}
