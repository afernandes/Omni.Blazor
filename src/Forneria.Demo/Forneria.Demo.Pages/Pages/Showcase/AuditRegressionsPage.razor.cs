using Microsoft.AspNetCore.Components.Forms;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class AuditRegressionsPage
{
    private Omni.Blazor.Components.OmniDataGrid<string> _grid = default!;

    private Task SaveViewAsync() =>
        _grid.ApplyViewStateAsync(_grid.CaptureViewState() with { Search = "segunda" });

    private string _html = "<p>Original</p>";
    private string _contents = "";
    private int _renders;
    private readonly string[] _rows = ["primeira", "segunda"];
    private async Task ReadFilesAsync(IReadOnlyList<IBrowserFile> files)
    {
        var content = new List<string>();
        foreach (var file in files)
        {
            await using var stream = file.OpenReadStream(1024);
            using var reader = new StreamReader(stream);
            content.Add(await reader.ReadToEndAsync());
        }
        _contents = string.Join("|", content);
    }
}
