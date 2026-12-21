using System.IO.Pipelines;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniDataGridCsvTests : TestContextBase
{
    [Fact]
    public async Task ProduceCsvAsync_SelectorComEstado_AvaliaUmaVezENeutralizaTexto()
    {
        int calls = 0;
        var text = Render<OmniDataGridColumn<int>>(p => p.Add(x => x.Title, "=header").Add(x => x.Property, _ => ++calls == 1 ? "=1+1" : -12));
        var number = Render<OmniDataGridColumn<int>>(p => p.Add(x => x.Title, "Numero").Add(x => x.Property, _ => -12));
        var pipe = new Pipe();
        var producer = GridCsvWriter<int>.ProduceCsvAsync(pipe.Writer, [text.Instance, number.Instance], Rows(), CsvTextPolicy.SpreadsheetSafe, Xunit.TestContext.Current.CancellationToken);
        await using var stream = pipe.Reader.AsStream();
        using var reader = new StreamReader(stream);
        string result = await reader.ReadToEndAsync(Xunit.TestContext.Current.CancellationToken);
        await producer;
        Assert.Equal(1, calls);
        Assert.Contains("'=header,Numero", result);
        Assert.Contains("'=1+1,-12", result);
    }

    private static async IAsyncEnumerable<int> Rows()
    {
        yield return 1;
        await Task.CompletedTask;
    }
}
