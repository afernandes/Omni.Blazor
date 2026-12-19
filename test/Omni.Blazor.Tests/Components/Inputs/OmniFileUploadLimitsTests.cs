using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class OmniFileUploadLimitsTests : TestContextBase
{
    [Fact]
    public async Task Dispose_SelectedFile_ReleasesReferenceAndRejectsLateSelection()
    {
        var calls = 0;
        var upload = Render<OmniFileUpload>(p => p.Add(c => c.OnFilesSelected, _ => calls++));
        var field = (IOmniFormComponent)upload.Instance;
        var file = new InputFileChangeEventArgs([new UploadBrowserFile("example.txt")]);
        await upload.InvokeAsync(() => upload.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(file));
        Assert.True(field.HasValue);
        var current = upload.FindComponents<InputFile>()[^1].Instance;
        await upload.InvokeAsync(upload.Instance.Dispose);
        await upload.InvokeAsync(() => current.OnChange.InvokeAsync(file));
        Assert.False(field.HasValue);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task OnChangeAsync_StaleOrEmptySelection_KeepsActiveInputAndPreviousFiles()
    {
        var calls = 0;
        var upload = Render<OmniFileUpload>(p => p.Add(x => x.OnFilesSelected, _ => calls++));
        var original = upload.FindComponent<InputFile>().Instance;
        await upload.InvokeAsync(() => original.OnChange.InvokeAsync(
            new InputFileChangeEventArgs([new UploadBrowserFile("original.txt")])));
        var current = upload.FindComponents<InputFile>()[^1].Instance;

        await upload.InvokeAsync(() => original.OnChange.InvokeAsync(
            new InputFileChangeEventArgs([new UploadBrowserFile("stale.txt")])));
        Assert.Equal(1, calls);
        await upload.InvokeAsync(() => current.OnChange.InvokeAsync(new InputFileChangeEventArgs([])));
        Assert.Same(current, upload.FindComponents<InputFile>()[^1].Instance);
        Assert.Contains("original.txt", upload.Find(".omni-upload-file").TextContent);
    }

    [Fact]
    public async Task OnChangeAsync_RejectedFile_DoesNotResubmitPreviousSelection()
    {
        var calls = 0;
        var upload = Render<OmniFileUpload>(p => p
            .Add(c => c.MaxFileSize, 10)
            .Add(c => c.OnFilesSelected, _ => calls++));
        Task SelectAsync(string name, long size) => upload.InvokeAsync(() =>
            upload.FindComponents<InputFile>()[^1].Instance.OnChange.InvokeAsync(
                new InputFileChangeEventArgs([new UploadBrowserFile(name, size)])));

        await SelectAsync("initial.txt", 5);
        await SelectAsync("oversized.txt", 11);
        Assert.Equal(1, calls);
        Assert.Contains("initial.txt", upload.Find(".omni-upload-file").TextContent);
        Assert.Contains("oversized.txt", upload.Find("[role=alert]").TextContent);
        await SelectAsync("replacement.txt", 6);
        Assert.Equal(2, calls);
        Assert.Empty(upload.FindAll("[role=alert]"));
        Assert.Contains("replacement.txt", upload.Find("button.omni-upload-file-remove").GetAttribute("aria-label"));
    }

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
