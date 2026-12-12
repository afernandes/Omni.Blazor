using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class AuditRegressionsPage
{
    private static readonly GanttSchema<OmniChatMessage> Timeline = GanttSchema<OmniChatMessage>.Create(
        gantt => gantt.Task(message => message.Content, message => message.Timestamp, message => message.Timestamp));

    private string? _query = "(min-width: 417px)";
    private bool _matched;
    private readonly DateTime _start = new(2026, 1, 1);
    private readonly AuditClock _clock = new();
    private TimeZoneInfo _zone = TimeZoneInfo.CreateCustomTimeZone("UTC-03", TimeSpan.FromHours(-3), "UTC-03", "UTC-03");
    private OmniChatMessage[] _messages =
    [
        new() { Content = "A", UserId = "me", Timestamp = new DateTime(2026, 1, 1, 22, 0, 0, DateTimeKind.Utc) },
        new() { Content = "B", UserId = "me", Timestamp = new DateTime(2026, 1, 2, 1, 0, 0, DateTimeKind.Utc) }
    ];

    private void UseDaylightSaving()
    {
        _zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var before = new DateTime(2026, 3, 8, 6, 30, 0, DateTimeKind.Utc);
        _messages =
        [
            new() { Content = "Antes", UserId = "me", Timestamp = before },
            new() { Content = "Depois", UserId = "me", Timestamp = before.AddHours(1) }
        ];
    }

    private OmniDataGrid<string> _grid = default!;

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
