using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class OmniFileUploadLimitsTests : TestContextBase
{
    [Fact]
    public async Task OnChangeAsync_SegundaSelecaoNoLimite_PreservaArquivoAnterior()
    {
        var upload = Render<OmniFileUpload>(p => p.Add(x => x.Multiple, true).Add(x => x.MaxFileCount, 1));
        await upload.InvokeAsync(() => upload.FindComponents<InputFile>()[^1].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([new UploadBrowserFile("a.txt")])));
        await upload.InvokeAsync(() => upload.FindComponents<InputFile>()[^1].Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([new UploadBrowserFile("b.txt")])));
        Assert.Single(upload.FindAll(".omni-upload-file"));
        Assert.Contains("a.txt", upload.Markup);
        Assert.NotNull(upload.Find("[role=alert]"));
    }

    [Fact]
    public async Task OnChangeAsync_LoteAcimaDoLimite_ExibeErroSemExcecao()
    {
        var upload = Render<OmniFileUpload>(p => p.Add(x => x.Multiple, true).Add(x => x.MaxFileCount, 1));
        await upload.InvokeAsync(() => upload.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([new UploadBrowserFile("a.txt"), new UploadBrowserFile("b.txt")])));
        Assert.Empty(upload.FindAll(".omni-upload-file"));
        Assert.NotNull(upload.Find("[role=alert]"));
    }

    [Fact]
    public async Task OnChangeAsync_ArquivoAceito_PreservaInputAteRemocao()
    {
        var upload = Render<OmniFileUpload>();
        var original = upload.FindComponent<InputFile>().Instance;
        await upload.InvokeAsync(() => original.OnChange.InvokeAsync(new InputFileChangeEventArgs([new UploadBrowserFile("a.txt")])));
        Assert.Equal(2, upload.FindComponents<InputFile>().Count);
        Assert.Same(original, upload.FindComponents<InputFile>()[0].Instance);
        upload.Find(".omni-upload-file-remove").Click();
        Assert.Single(upload.FindComponents<InputFile>());
    }
}
