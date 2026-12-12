using System.Text.Json;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemeStudio
{
    private string Accent { get; set; } = "#115e59";
    private string Foreground { get; set; } = "#ffffff";
    private string Surface { get; set; } = "#f0fdfa";
    private string Text { get; set; } = "#134e4a";
    private int Radius { get; set; } = 12;
    private int Gap { get; set; } = 16;
    private bool _confirmed;
    private ComponentSize _size = ComponentSize.Md;
    private string _state = "ready";
    private bool Disabled => _state == "disabled";
    private bool Loading => _state == "loading";
    private string Caption => _confirmed ? "Desfazer" : "Confirmar";
    private string Markup =>
        $"<OmniButton Variant=\"ButtonVariant.Primary\" Size=\"ComponentSize.{_size}\"" +
        (Disabled ? " Disabled=\"true\"" : Loading ? " Loading=\"true\"" : "") +
        $">{Caption}</OmniButton>";
    private string _input = "";
    private string _status = "";

    private string Tokens => $"--omni-accent: {Accent}; --omni-accent-fg: {Foreground}; " +
        $"--omni-bg: {Surface}; --omni-fg: {Text}; --omni-radius: {Radius}px; --studio-gap: {Gap}px; " +
        "--omni-accent-hover: color-mix(in srgb, var(--omni-accent) 90%, var(--omni-accent-fg));";
    private string Css => ".brand {\n  " + Tokens.Replace("; ", ";\n  ") + "\n}";
    private string Json => $$"""
        {
          "accent": "{{Accent}}", "foreground": "{{Foreground}}",
          "surface": "{{Surface}}", "text": "{{Text}}",
          "radius": {{Radius}}, "gap": {{Gap}}
        }
        """;

    private void Toggle() => _confirmed = !_confirmed;

    private void Reset()
    {
        (_size, _state) = (ComponentSize.Md, "ready");
        (Accent, Foreground, Surface, Text) = ("#115e59", "#ffffff", "#f0fdfa", "#134e4a");
        (Radius, Gap, _input, _status, _confirmed) = (12, 16, "", "Padrão restaurado.", false);
    }

    private void Import()
    {
        _status = "JSON inválido. Use o formato exportado e cores #RRGGBB.";
        if (_input.Length > 2048) return;
        try
        {
            using var doc = JsonDocument.Parse(_input);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 6) return;
            var colors = new List<string>();
            foreach (var key in new[] { "accent", "foreground", "surface", "text" })
            {
                if (!root.TryGetProperty(key, out var entry) || entry.ValueKind != JsonValueKind.String ||
                    entry.GetString() is not { Length: 7 } value || value[0] != '#' ||
                    !value.Skip(1).All(char.IsAsciiHexDigit)) return;
                colors.Add(value);
            }

            if (!root.TryGetProperty("radius", out var radius) || radius.ValueKind != JsonValueKind.Number ||
                !radius.TryGetInt32(out var r) || r is < 0 or > 32 ||
                !root.TryGetProperty("gap", out var gap) || gap.ValueKind != JsonValueKind.Number ||
                !gap.TryGetInt32(out var g) || g is < 4 or > 32) return;

            (Accent, Foreground, Surface, Text) = (colors[0], colors[1], colors[2], colors[3]);
            (Radius, Gap) = (r, g);
            _status = "Tema aplicado à proposta.";
        }
        catch (JsonException)
        {
            // Preserve the current preview and the validation message.
        }
    }

    private static string Contrast(string background, string foreground)
    {
        static double Channel(byte value)
        {
            var fraction = value / 255d;
            return fraction <= 0.04045 ? fraction / 12.92 : Math.Pow((fraction + 0.055) / 1.055, 2.4);
        }

        static double Luminance(string color)
        {
            var rgb = Convert.FromHexString(color[1..]);
            return 0.2126 * Channel(rgb[0]) + 0.7152 * Channel(rgb[1]) + 0.0722 * Channel(rgb[2]);
        }

        var a = Luminance(background);
        var b = Luminance(foreground);
        var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        return $"{ratio:F2}∶1 ({(ratio >= 4.5 ? "AA" : "abaixo de AA")})";
    }
}
