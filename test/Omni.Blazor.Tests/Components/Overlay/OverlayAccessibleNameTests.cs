using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor.Localization;

namespace Omni.Blazor.Tests.Components.Overlay;

public sealed class OverlayAccessibleNameTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenAsync_WithTitle_ExposesDialogName(bool side)
    {
        var service = Services.GetRequiredService<DialogService>();
        var cut = Render<OmniDialogHost>();
        var result = side
            ? service.OpenSideAsync<OmniMenuSeparator>("Cadastro")
            : service.OpenAsync<OmniMenuSeparator>("Cadastro", parameters: null);
        cut.WaitForAssertion(() => Assert.Equal("Cadastro", cut.Find("[role=dialog]").GetAttribute("aria-label")));
        await cut.InvokeAsync(() =>
        {
            if (side) service.CloseSide(null);
            else service.Close(null);
        });
        await result;
    }

    [Fact]
    public void BottomSheet_LocalizedTitle_UsesTranslatedCloseLabel()
    {
        Services.AddSingleton(new OmniTexts { Close = "Dismiss" });
        var cut = Render<OmniBottomSheet>(p => p.Add(c => c.Open, true).Add(c => c.Title, "Conta"));
        var close = cut.Find(".omni-bs-close");
        Assert.Equal("Dismiss", close.GetAttribute("title"));
        Assert.Equal("Dismiss", close.GetAttribute("aria-label"));
        Assert.Equal(cut.Find(".omni-bs-title").Id, cut.Find("[role=dialog]").GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void BottomSheet_WithoutTitle_PreservesSuppliedAccessibleName()
    {
        var cut = Render<OmniBottomSheet>(p => p.Add(c => c.Open, true)
            .AddUnmatched("aria-label", "Detalhes"));
        var dialog = cut.Find("[role=dialog]");
        Assert.Equal("Detalhes", dialog.GetAttribute("aria-label"));
        Assert.False(dialog.HasAttribute("aria-labelledby"));
    }
}
