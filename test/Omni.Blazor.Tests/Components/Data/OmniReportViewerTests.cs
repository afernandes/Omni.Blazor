using Omni.Blazor.Components;
using Omni.Blazor.Reporting;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniReportViewerTests : TestContextBase, IReportSource
{
    public int PageCount => 3;
    public string Title => "Orders";
    public IReadOnlyList<string> Formats => ["CSV"];
    private readonly TaskCompletionSource<IReadOnlyList<string>> _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CancellationToken _cancelled;
    private MemoryStream? _export;
    private bool _fail;

    public ValueTask<IReadOnlyList<string>> PageAsync(int number, CancellationToken token)
    {
        if (_fail) throw new InvalidDataException("page");
        if (number == 2)
        {
            _cancelled = token;
            return new(_pending.Task);
        }
        return ValueTask.FromResult<IReadOnlyList<string>>([$"Order {number}"]);
    }

    public ValueTask<Stream> ExportAsync(string format, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_fail) throw new InvalidDataException("export");
        _export = new MemoryStream("Order,1"u8.ToArray());
        return ValueTask.FromResult<Stream>(_export);
    }

    [Fact]
    public void Find_MissingText_WrapsAndKeepsCurrentPage()
    {
        _pending.SetResult(["Order 2"]);
        var cut = Render<OmniReportViewer>(p => p.Add(c => c.Source, this));
        cut.Find("input").Input("Order 3");
        cut.FindAll("header button")[4].Click();
        Assert.Equal("Order 3", cut.Find("mark").TextContent);
        cut.Find("input").Input("missing");
        cut.FindAll("header button")[4].Click();
        Assert.Equal("0", cut.Find("output").TextContent);
        Assert.Equal("Order 3", cut.Find("article").TextContent.Trim());
    }

    [Fact]
    public void Export_ValidSource_ReleasesStreamAndDelegatesPrint()
    {
        IReportSource? printed = null;
        var cut = Render<OmniReportViewer>(p => p.Add(c => c.Source, this)
            .Add(c => c.PrintRequested, source => printed = source));
        cut.FindAll("header button")[5].Click();
        Assert.NotNull(_export);
        Assert.False(_export.CanRead);
        cut.FindAll("header button")[6].Click();
        Assert.Same(this, printed);
    }

    [Fact]
    public void Load_ProviderFailures_NotifiesAndRestoresControls()
    {
        _fail = true;
        var errors = new List<Exception>();
        var cut = Render<OmniReportViewer>(p => p.Add(c => c.Source, this).Add(c => c.Failed, errors.Add));
        cut.FindAll("header button")[5].Click();
        Assert.Equal(["page", "export"], errors.Select(e => e.Message));
        Assert.False(cut.FindAll("header button")[5].HasAttribute("disabled"));
        Assert.Equal("false", cut.Find("section").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task GoAsync_OlderPageArrivesLast_KeepsLatestRequest()
    {
        var cut = Render<OmniReportViewer>(p => p.Add(c => c.Source, this).Add(c => c.Class, "sample")
            .Add(c => c.Style, "width:100%").AddUnmatched("data-report", "demo"));
        Assert.Contains("width:100%", cut.Find(".sample[data-report=demo]").GetAttribute("style"));
        var first = cut.InvokeAsync(() => cut.Instance.GoAsync(2));
        cut.WaitForAssertion(() => Assert.True(_cancelled.CanBeCanceled));
        await cut.InvokeAsync(() => cut.Instance.GoAsync(3));
        Assert.True(_cancelled.IsCancellationRequested);
        _pending.SetResult(["Stale"]);
        await first;
        cut.Find("input").Input("Order");
        Assert.Equal("Order 3", cut.Find("mark").TextContent);
    }
}
