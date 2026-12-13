using System.Text;
using System.Text.Json;

namespace Omni.Blazor.Models;

/// <summary>Immutable layout. Persisted data can change positions and sizes but cannot add untrusted widgets.</summary>
public sealed class DashboardLayout
{
    public IReadOnlyList<DashboardWidget> Widgets { get; }

    public DashboardLayout(IEnumerable<DashboardWidget> widgets)
    {
        var items = widgets.Take(101).ToArray();
        if (items.Length > 100 || items.Any(w => string.IsNullOrWhiteSpace(w.Id) || w.Id.Length > 80 ||
            string.IsNullOrWhiteSpace(w.Title) || w.Width is < 1 or > 12 || w.Height is < 1 or > 12)
            || items.DistinctBy(w => w.Id).Count() != items.Length)
            throw new ArgumentException(nameof(widgets));
        Widgets = Array.AsReadOnly(items);
    }

    public DashboardLayout Move(string id, int index)
    {
        var items = Widgets.ToList();
        var item = items.Single(w => w.Id == id);
        items.Remove(item);
        items.Insert(index, item);
        return new(items);
    }

    public DashboardLayout Resize(string id, int width, int height) =>
        new(Widgets.Select(w => w.Id == id ? w with { Width = width, Height = height } : w));

    public DashboardLayout Toggle(string id) =>
        new(Widgets.Select(w => w.Id == id ? w with { Visible = !w.Visible } : w));

    public string Export()
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("version", 1);
            json.WriteStartArray("widgets");
            foreach (var item in Widgets)
            {
                json.WriteStartObject();
                json.WriteString("id", item.Id);
                json.WriteNumber("width", item.Width);
                json.WriteNumber("height", item.Height);
                json.WriteBoolean("visible", item.Visible);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public bool TryRestore(string json, out DashboardLayout layout)
    {
        layout = this;
        if (string.IsNullOrEmpty(json) || json.Length > 65536) return false;
        try
        {
            using var doc = JsonDocument.Parse(json, new() { MaxDepth = 5 });
            var root = doc.RootElement;
            if (root.GetProperty("version").GetInt32() != 1) return false;
            var entries = root.GetProperty("widgets");
            if (entries.GetArrayLength() != Widgets.Count) return false;
            var allowed = Widgets.ToDictionary(w => w.Id);
            List<DashboardWidget> result = [];
            foreach (var entry in entries.EnumerateArray())
            {
                if (!allowed.Remove(entry.GetProperty("id").GetString() ?? "", out var widget)) return false;
                result.Add(widget with
                {
                    Width = entry.GetProperty("width").GetInt32(),
                    Height = entry.GetProperty("height").GetInt32(),
                    Visible = entry.GetProperty("visible").GetBoolean()
                });
            }
            layout = new(result);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or FormatException or ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }
}
