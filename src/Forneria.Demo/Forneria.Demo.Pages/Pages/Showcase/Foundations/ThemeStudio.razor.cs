using System.Text.Json;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemeStudio
{
    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.ThemePresetStorageService Storage { get; set; } = default!;

    private string Font { get; set; } = "system";
    private int Shadow { get; set; } = 8;
    private int Motion { get; set; } = 150;
    private string Typeface => Font switch
    {
        "serif" => "Georgia, serif",
        "mono" => "ui-monospace, monospace",
        _ => "system-ui, sans-serif"
    };

    private async Task SaveAsync() => _status = await Storage.SaveAsync(Json)
        ? "Tema salvo neste navegador." : "Armazenamento indisponível.";

    private async Task LoadAsync()
    {
        var saved = await Storage.LoadAsync();
        if (saved is null)
        {
            _status = "Nenhum tema disponível neste navegador.";
            return;
        }

        _input = saved;
        Import();
    }

    private async Task RemoveAsync() => _status = await Storage.RemoveAsync()
        ? "Tema salvo removido." : "Armazenamento indisponível.";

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
        $"--omni-font-ui: {Typeface}; --omni-shadow: 0 {Shadow / 3}px {Shadow}px rgb(0 0 0 / 18%); --omni-dur: {Motion}ms; " +
        "--omni-accent-hover: color-mix(in srgb, var(--omni-accent) 90%, var(--omni-accent-fg));";
    private string Css => ".brand {\n  " + Tokens.Replace("; ", ";\n  ") + "\n}";
    private string Json => $$"""
        {
          "accent": "{{Accent}}", "foreground": "{{Foreground}}",
          "surface": "{{Surface}}", "text": "{{Text}}",
          "radius": {{Radius}}, "gap": {{Gap}},
          "font": "{{Font}}", "shadow": {{Shadow}}, "motion": {{Motion}}
        }
        """;

    private void Toggle() => _confirmed = !_confirmed;

    private void Reset()
    {
        (Font, Shadow, Motion) = ("system", 8, 150);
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
            if (root.ValueKind != JsonValueKind.Object) return;
            int fields = root.EnumerateObject().Count();
            if (fields is not (6 or 9)) return;
            string font = "system";
            int shadow = 8;
            int motion = 150;
            if (fields == 9)
            {
                if (!root.TryGetProperty("font", out var face) || face.ValueKind != JsonValueKind.String ||
                    face.GetString() is not ("system" or "serif" or "mono") ||
                    !root.TryGetProperty("shadow", out var shade) || shade.ValueKind != JsonValueKind.Number ||
                    !shade.TryGetInt32(out shadow) || shadow is < 0 or > 32 ||
                    !root.TryGetProperty("motion", out var time) || time.ValueKind != JsonValueKind.Number ||
                    !time.TryGetInt32(out motion) || motion is < 0 or > 600 || motion % 25 != 0) return;
                font = face.GetString()!;
            }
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
            (Font, Shadow, Motion) = (font, shadow, motion);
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
