using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public class OmniFileManagerTests : TestContextBase
{
    [Fact]
    public void Render_FirstLoad_KeepsStatusOutsideGridUntilRowsExist()
    {
        var provider = new CancellingProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find("section").GetAttribute("aria-busy"));
            Assert.NotNull(cut.Find(".omni-file-manager-state"));
            Assert.Empty(cut.FindAll("[role=grid], [aria-rowcount]"));
        });
    }

    [Fact]
    public void Loads_bounded_items_and_forwards_cross_cutting_attributes()
    {
        var provider = new FakeProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.MaxItems, 2)
            .Add(component => component.Class, "custom-manager")
            .Add(component => component.Style, "min-height: 20rem")
            .AddUnmatched("data-testid", "files"));

        cut.WaitForAssertion(() =>
        {
            var root = cut.Find("section.omni-file-manager");
            Assert.Contains("custom-manager", root.ClassName);
            Assert.Equal("min-height: 20rem", root.GetAttribute("style"));
            Assert.Equal("files", root.GetAttribute("data-testid"));
            Assert.Equal("false", root.GetAttribute("aria-busy"));
            Assert.NotNull(cut.Find("[role=grid][aria-rowcount]"));
            Assert.Equal(2, cut.FindAll(".omni-file-manager-item").Count);
            Assert.All(cut.FindAll(".omni-file-manager-item"), row =>
            {
                Assert.Equal("row", row.GetAttribute("role"));
                Assert.NotEmpty(row.QuerySelectorAll("[role=gridcell]"));
            });
        });
        Assert.Equal(2, provider.LastRequest?.Take);
    }

    [Fact]
    public void Selects_entry_and_opens_directory_on_double_click()
    {
        FileManagerEntry? selected = null;
        string? path = null;
        var provider = new FakeProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.SelectedItemChanged,
                EventCallback.Factory.Create<FileManagerEntry?>(this, item => selected = item))
            .Add(component => component.PathChanged,
                EventCallback.Factory.Create<string>(this, value => path = value)));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".omni-file-manager-item")));
        var directory = cut.FindAll(".omni-file-manager-item")[0];

        // Ausente, aria-selected significaria "linha não selecionável".
        Assert.Equal("false", directory.GetAttribute("aria-selected"));

        directory.Click();
        Assert.Equal("docs", selected?.Id);
        Assert.Equal("true", cut.FindAll(".omni-file-manager-item")[0].GetAttribute("aria-selected"));

        cut.FindAll(".omni-file-manager-item")[0].DoubleClick();
        cut.WaitForAssertion(() => Assert.Equal("/docs", path));
    }

    [Fact]
    public void Create_folder_uses_provider_and_refreshes_listing()
    {
        var provider = new FakeProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.Capabilities, FileManagerCapabilities.CreateFolder));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".omni-file-manager-item")));
        cut.FindAll(".omni-file-manager-tool")[0].Click();
        cut.Find(".omni-file-manager-editor-input").Input("Contratos");
        cut.Find(".omni-file-manager-editor button").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, provider.CreateCount);
            Assert.Contains(cut.Instance.Items, item => item.Name == "Contratos");
        });
    }

    [Fact]
    public void Delete_requires_explicit_confirmation()
    {
        var provider = new FakeProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.Capabilities, FileManagerCapabilities.Delete));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".omni-file-manager-item")));
        cut.FindAll(".omni-file-manager-item")[1].Click();
        cut.Find(".omni-file-manager-tool-danger").Click();

        Assert.Equal(0, provider.DeleteCount);
        Assert.NotNull(cut.Find(".omni-file-manager-confirm"));

        cut.Find(".omni-file-manager-confirm .omni-file-manager-tool-danger").Click();
        cut.WaitForAssertion(() => Assert.Equal(1, provider.DeleteCount));
    }

    [Fact]
    public void Disposal_cancels_in_flight_provider_load()
    {
        var provider = new CancellingProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider));

        cut.WaitForAssertion(() => Assert.True(provider.Started));
        cut.Instance.Dispose();

        Assert.True(provider.Token.IsCancellationRequested);
    }

    [Fact]
    public void Changing_item_limit_reloads_provider()
    {
        var provider = new FakeProvider();
        var cut = Render<OmniFileManager>(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.MaxItems, 3));
        cut.WaitForAssertion(() => Assert.Equal(3, provider.LastRequest?.Take));

        cut.Render(parameters => parameters
            .Add(component => component.Provider, provider)
            .Add(component => component.MaxItems, 1));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, provider.LastRequest?.Take);
            Assert.Single(cut.Instance.Items);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task UploadAsync_SourceChanged_CancelsAndSuppressesLateCompletion(bool changePath, bool fail)
    {
        var original = new FakeProvider();
        var current = new FakeProvider();
        var changes = 0;
        var errors = 0;
        var cut = Render<OmniFileManager>(p => p
            .Add(c => c.Provider, original)
            .Add(c => c.Capabilities, FileManagerCapabilities.Upload)
            .Add(c => c.ItemsChanged, () => changes++)
            .Add(c => c.OperationFailed, _ => errors++));
        var args = new InputFileChangeEventArgs([new Inputs.UploadBrowserFile("old.txt")]);
        var pending = cut.InvokeAsync(() => cut.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(args));
        var token = await original.Started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        if (changePath)
            cut.Render(p => p.Add(c => c.Path, "/docs"));
        else
            cut.Render(p => p.Add(c => c.Provider, current));

        var cancelled = token.IsCancellationRequested;
        var busy = cut.Instance.IsBusy;
        if (fail)
            original.Finished.SetException(new IOException("late failure"));
        else
            original.Finished.SetResult();
        await pending;
        Assert.True(cancelled);
        Assert.False(busy);
        Assert.Equal(0, changes);
        Assert.Equal(0, errors);
    }

    [Fact]
    public async Task UploadAsync_TransportFailure_AllowsReplacementAndReportsOnlyCurrentError()
    {
        var provider = new FakeProvider();
        var errors = new List<Exception>();
        var changes = 0;
        var cut = Render<OmniFileManager>(p => p
            .Add(c => c.Provider, provider)
            .Add(c => c.Capabilities, FileManagerCapabilities.Upload)
            .Add(c => c.ItemsChanged, () => changes++)
            .Add(c => c.OperationFailed, errors.Add));
        Task Send(string name) => cut.InvokeAsync(() => cut.FindComponent<InputFile>().Instance.OnChange
            .InvokeAsync(new InputFileChangeEventArgs([new Inputs.UploadBrowserFile(name)])));

        var failure = new IOException("transport failed");
        provider.Finished.SetException(failure);
        await Send("first.txt");
        Assert.Same(failure, Assert.Single(errors));
        Assert.False(cut.Instance.IsBusy);
        Assert.Equal(0, changes);
        provider.Finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        provider.Finished.SetResult();
        await Send("replacement.txt");
        Assert.Single(errors);
        Assert.Equal(1, changes);
        Assert.Equal("replacement.txt", provider.LastFile);
    }

    private sealed class FakeProvider : IOmniFileManagerProvider
    {
        private readonly List<FileManagerEntry> _root =
        [
            new("docs", "Documentos", "/docs", true),
            new("readme", "Leia-me.txt", "/Leia-me.txt", false) { Size = 2048 },
            new("logo", "Logo.png", "/Logo.png", false) { Size = 4096, ContentType = "image/png" }
        ];

        public FileManagerRequest? LastRequest { get; private set; }
        public TaskCompletionSource<CancellationToken> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string? LastFile { get; private set; }
        public TaskCompletionSource Finished { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask UploadAsync(string parentPath, IReadOnlyList<IBrowserFile> files, CancellationToken cancellationToken)
        {
            LastFile = files.Single().Name;
            Started.TrySetResult(cancellationToken);
            return new ValueTask(Finished.Task);
        }

        public int CreateCount { get; private set; }
        public int DeleteCount { get; private set; }

        public ValueTask<FileManagerPage> GetItemsAsync(
            FileManagerRequest request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            IReadOnlyList<FileManagerEntry> source = request.Path == "/docs"
                ? [new("contract", "Contrato.pdf", "/docs/Contrato.pdf", false) { Size = 8192 }]
                : _root.ToArray();
            return ValueTask.FromResult(new FileManagerPage(source, source.Count));
        }

        public ValueTask CreateFolderAsync(string parentPath, string name, CancellationToken cancellationToken)
        {
            CreateCount++;
            _root.Add(new(Guid.NewGuid().ToString("N"), name, $"/{name}", true));
            return ValueTask.CompletedTask;
        }

        public ValueTask DeleteAsync(FileManagerEntry entry, CancellationToken cancellationToken)
        {
            DeleteCount++;
            _root.RemoveAll(item => item.Id == entry.Id);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class CancellingProvider : IOmniFileManagerProvider
    {
        public bool Started { get; private set; }
        public CancellationToken Token { get; private set; }

        public async ValueTask<FileManagerPage> GetItemsAsync(
            FileManagerRequest request,
            CancellationToken cancellationToken)
        {
            Started = true;
            Token = cancellationToken;
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new FileManagerPage([], 0);
        }
    }
}
