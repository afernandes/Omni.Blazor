using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Omni.Blazor.Models;

/// <summary>Validated, portable theme values shared by the editor and CSS consumers.</summary>
public sealed record ThemeDefinition
{
    private ThemeDefinition() { }

    public static ThemeDefinition Create(string accent, string foreground, string surface, string text,
        int radius, int gap, string font, int shadow, int motion, int heading, int body, int border, int density, string timing)
    {
        static bool Color(string? value) => value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(char.IsAsciiHexDigit);
        if (!Color(accent) || !Color(foreground) || !Color(surface) || !Color(text) ||
            radius is < 0 or > 32 || gap is < 4 or > 32 || shadow is < 0 or > 32 ||
            motion is < 0 or > 600 || motion % 25 != 0 || heading is < 16 or > 40 || body is < 12 or > 24 ||
            border is < 0 or > 4 || density is < 4 or > 20 || font is not ("system" or "serif" or "mono") ||
            timing is not ("ease" or "linear" or "ease-in-out"))
            throw new ArgumentException("Invalid theme values.");
        return new()
        {
            Accent = accent,
            Foreground = foreground,
            Surface = surface,
            Text = text,
            Radius = radius,
            Gap = gap,
            Font = font,
            Shadow = shadow,
            Motion = motion,
            Heading = heading,
            Body = body,
            Border = border,
            Density = density,
            Timing = timing
        };
    }

    public string Accent { get; private init; } = "#115e59";
    public string Foreground { get; private init; } = "#ffffff";
    public string Surface { get; private init; } = "#f0fdfa";
    public string Text { get; private init; } = "#134e4a";
    public int Radius { get; private init; } = 12;
    public int Gap { get; private init; } = 16;
    public string Font { get; private init; } = "system";
    public int Shadow { get; private init; } = 8;
    public int Motion { get; private init; } = 150;
    public int Heading { get; private init; } = 18;
    public int Body { get; private init; } = 14;
    public int Border { get; private init; } = 1;
    public int Density { get; private init; } = 8;
    public string Timing { get; private init; } = "ease";

    public ThemeSignals Signals { get; private init; } = ThemeSignals.Default;

    public ThemeDefinition WithSignals(ThemeSignals signals) =>
        this with { Signals = signals ?? throw new ArgumentNullException(nameof(signals)) };

    public ThemeSignals MessageColors => new(MessageColor(Signals.Success), MessageColor(Signals.Info),
        MessageColor(Signals.Warning), MessageColor(Signals.Error));

    private string MessageColor(string seed)
    {
        if (Contrast(Surface, seed) >= 4.5) return seed;
        var hue = OklchHue.FromHex(seed);
        var light = Luminance(Surface) < .179;
        for (int i = 0; i <= 10; i++)
        {
            var level = .5 + (light ? 1 : -1) * i * .05;
            var candidate = hue.Tone(level, .18);
            if (Contrast(Surface, candidate) >= 4.5) return candidate;
        }
        return Focus;
    }

    public double MinimumMessageContrast
    {
        get
        {
            var colors = MessageColors;
            return new[] { colors.Success, colors.Info, colors.Warning, colors.Error }.Min(color => Contrast(Surface, color));
        }
    }

    public static ThemeDefinition Default { get; } = new();

    public static bool TryParse(string? json, [NotNullWhen(true)] out ThemeDefinition? theme)
    {
        theme = null;
        if (string.IsNullOrWhiteSpace(json) || json.Length > 2048) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
                if (!names.Add(property.Name)) return false;
            string ReadText(string name) => root.GetProperty(name).GetString() ?? string.Empty;
            int ReadNumber(string name) => root.GetProperty(name).GetInt32();
            var version = names.Remove("version") ? ReadNumber("version") : 1;
            if (version is not (1 or 2)) return false;
            var signals = ThemeSignals.Default;
            if (version == 2)
            {
                if (!names.Remove("success") || !names.Remove("info") || !names.Remove("warning") || !names.Remove("error"))
                    return false;
                signals = new ThemeSignals(ReadText("success"), ReadText("info"), ReadText("warning"), ReadText("error"));
            }
            if (names.Count is not (6 or 9 or 14)) return false;
            bool advanced = names.Count == 14;
            bool styled = names.Count >= 9;
            theme = Create(ReadText("accent"), ReadText("foreground"), ReadText("surface"), ReadText("text"),
                ReadNumber("radius"), ReadNumber("gap"), styled ? ReadText("font") : Default.Font,
                styled ? ReadNumber("shadow") : Default.Shadow, styled ? ReadNumber("motion") : Default.Motion,
                advanced ? ReadNumber("heading") : Default.Heading, advanced ? ReadNumber("body") : Default.Body,
                advanced ? ReadNumber("border") : Default.Border, advanced ? ReadNumber("density") : Default.Density,
                advanced ? ReadText("timing") : Default.Timing).WithSignals(signals);
            return true;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    private string Extra => (Heading, Body, Border, Density, Timing) == (18, 14, 1, 8, "ease") ? "" :
        $", \"heading\": {Heading}, \"body\": {Body}, \"border\": {Border}, \"density\": {Density}, \"timing\": \"{Timing}\"";
    private string StatusJson => Signals == ThemeSignals.Default ? "" : $$"""
        , "success": "{{Signals.Success}}", "info": "{{Signals.Info}}", "warning": "{{Signals.Warning}}", "error": "{{Signals.Error}}"
        """;

    public string ToJson() => $$"""
        {
          "version": {{(Signals == ThemeSignals.Default ? 1 : 2)}}, "accent": "{{Accent}}", "foreground": "{{Foreground}}",
          "surface": "{{Surface}}", "text": "{{Text}}",
          "radius": {{Radius}}, "gap": {{Gap}},
          "font": "{{Font}}", "shadow": {{Shadow}}, "motion": {{Motion}}{{Extra}}{{StatusJson}}
        }
        """;

    private string Typeface => Font switch
    {
        "serif" => "Georgia, serif",
        "mono" => "ui-monospace, monospace",
        _ => "system-ui, sans-serif"
    };

    /// <summary>Contrast of normal-size text on the primary button.</summary>
    public double ButtonContrast => Contrast(Accent, Foreground);
    public double HoverContrast => Contrast(Hover, Foreground);
    public double TextContrast => Contrast(Surface, Text);
    public string Focus => Contrast(Surface, "#000000") > Contrast(Surface, "#ffffff") ? "#000000" : "#ffffff";

    private static string Legible(string background, string preferred) =>
        Contrast(background, preferred) >= 4.5 ? preferred :
        Contrast(background, "#000000") > Contrast(background, "#ffffff") ? "#000000" : "#ffffff";

    /// <summary>Keep the chosen accent and geometry. Derive companion tones and readable foregrounds.</summary>
    public ThemeDefinition Harmonize(bool dark)
    {
        var hue = OklchHue.FromHex(Accent);
        var surface = hue.Tone(dark ? .18 : .985, .012);
        return this with
        {
            Surface = surface,
            Text = Legible(surface, hue.Tone(dark ? .95 : .23, .035)),
            Foreground = Legible(Accent, "#ffffff")
        };
    }

    /// <summary>Repairs failing text pairs without replacing the accent or surface.</summary>
    public ThemeDefinition RepairContrast() => this with
    {
        Text = Legible(Surface, Text),
        Foreground = Legible(Accent, Foreground)
    };

    public string Secondary => OklchHue.FromHex(Accent).Tone(Luminance(Surface) < .18 ? .31 : .91, .045);
    public string SecondaryText => Legible(Secondary, Text);
    public double SecondaryContrast => Contrast(Secondary, SecondaryText);
    public bool NeedsButtonOutline => Contrast(Accent, Surface) < 3 || Contrast(Hover, Surface) < 3;
    public double FocusContrast => Contrast(Surface, Focus);
    public bool HasReadablePairs => ButtonContrast >= 4.5 && HoverContrast >= 4.5 &&
        TextContrast >= 4.5 && SecondaryContrast >= 4.5 && FocusContrast >= 3;

    public IReadOnlyList<string> AccentScale()
    {
        var hue = OklchHue.FromHex(Accent);
        return Enumerable.Range(1, 9).Select(i => hue.Tone(1 - i * .09, .2)).ToArray();
    }

    // Move away from the text luminance. For black/white extremes the
    // alternative direction is allowed only when the resulting pair passes.
    public string Hover
    {
        get
        {
            var rgb = Convert.FromHexString(Accent[1..]);
            bool lighten = Luminance(Accent) > Luminance(Foreground);
            for (int i = 0; i < 2; i++)
            {
                var target = lighten ? 255 : 0;
                var mixed = rgb.Select(channel => (byte)((channel * 85 + target * 15 + 50) / 100)).ToArray();
                var candidate = "#" + Convert.ToHexStringLower(mixed);
                if (!candidate.Equals(Accent, StringComparison.OrdinalIgnoreCase) && Contrast(candidate, Foreground) >= 4.5)
                    return candidate;
                lighten = !lighten;
            }
            return Accent;
        }
    }

    private static double Contrast(string background, string foreground)
    {
        var a = Luminance(background);
        var b = Luminance(foreground);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string color)
    {
        var rgb = Convert.FromHexString(color[1..]);
        return 0.2126 * OklchHue.Linear(rgb[0]) + 0.7152 * OklchHue.Linear(rgb[1]) + 0.0722 * OklchHue.Linear(rgb[2]);
    }

    /// <summary>Exports a scoped CSS rule. Use the same class on a container in the consuming application.</summary>
    public string ToCss(string className = "brand")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(className);
        if (!char.IsAsciiLetter(className[0]) || className.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
            throw new ArgumentException("Expected a simple CSS class name.", nameof(className));

        var colors = MessageColors;
        var outline = NeedsButtonOutline
            ? $".{className} .omni-btn-primary {{ box-shadow: 0 0 0 1px var(--omni-focus); }}"
            : string.Empty;
        return $$"""
            .{{className}} {
              --omni-accent: {{Accent}};
              --omni-accent-fg: {{Foreground}};
              --omni-accent-hover: {{Hover}};
              --omni-focus: {{Focus}};
              --omni-good-text: {{colors.Success}};
              --omni-info-text: {{colors.Info}};
              --omni-warn-text: {{colors.Warning}};
              --omni-danger-text: {{colors.Error}};
              --omni-secondary: {{Secondary}};
              --omni-secondary-fg: {{SecondaryText}};
              --omni-bg-sunken: {{Secondary}};
              --omni-bg-elev: {{Surface}};
              --omni-fg-muted: {{Text}};
              --omni-bg: {{Surface}};
              --omni-fg: {{Text}};
              --omni-radius: {{Radius}}px;
              --omni-control-radius: {{Radius}}px;
              --omni-content-gap: {{Gap}}px;
              --omni-font-ui: {{Typeface}};
              --omni-shadow: 0 {{Shadow / 3}}px {{Shadow}}px rgb(0 0 0 / 18%);
              --omni-control-duration: {{Motion}}ms;
              --omni-heading-size: {{Heading}}px;
              --omni-body-size: {{Body}}px;
              --omni-control-border: {{Border}}px;
              --omni-control-padding-y: {{Density}}px;
              --omni-control-timing: {{Timing}};
              font-family: var(--omni-font-ui);
              font-size: var(--omni-body-size);
              color: var(--omni-fg);
              background: var(--omni-bg);
              gap: var(--omni-content-gap);
              border: var(--omni-control-border) solid currentColor;
              border-radius: var(--omni-radius);
              box-shadow: var(--omni-shadow);
              transition: background-color var(--omni-control-duration) var(--omni-control-timing), box-shadow var(--omni-control-duration) var(--omni-control-timing);
            }
            .{{className}} > :is(strong, h1, h2, h3, h4, h5, h6) { font-size: var(--omni-heading-size); }
            {{outline}}
            @media (prefers-reduced-motion: reduce) {
              .{{className}} { transition: none; }
            }
            """;
    }
}
