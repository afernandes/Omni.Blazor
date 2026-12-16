using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemeStudio
{
    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.ThemePresetStorageService Storage { get; set; } = default!;

    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.IWorkspacePresetStore Preferences { get; set; } = default!;
    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.FileDownloadService Downloads { get; set; } = default!;

    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.ThemeService Theme { get; set; } = default!;

    private string _paletteMode = "light";

    private async Task SelectFamilyAsync(ThemePreset preset)
    {
        await Theme.InitializeAsync();
        await Theme.SetPresetAsync(preset);
    }

    private void UseMetronic()
    {
        _dark = Theme.Dark ? "dark" : "light";
        var draft = Theme.Dark
            ? ThemeDefinition.Create("#93c5fd", "#09090b", "#18181b", "#fafafa", 6, 16, "system", 2, 150, 20, 14, 1, 8, "ease")
            : ThemeDefinition.Create("#2563eb", "#ffffff", "#ffffff", "#18181b", 6, 16, "system", 2, 150, 20, 14, 1, 8, "ease");
        ApplyRevision(draft);
    }

    private void Manual() => _paletteMode = "manual";

    private void SetAccent(string? value)
    {
        if (ValidColor(value) is not { } color) return;
        Accent = color;
        UpdatePalette();
        Snapshot();
    }

    private void UpdatePalette()
    {
        if (_paletteMode == "manual") return;
        _dark = _paletteMode;
        var draft = Definition.Harmonize(_paletteMode == "dark");
        (Foreground, Surface, Text) = (draft.Foreground, draft.Surface, draft.Text);
        _status = "";
    }

    private void Repair()
    {
        var draft = Definition.RepairContrast();
        (Foreground, Text) = (draft.Foreground, draft.Text);
        Snapshot();
        _status = "Contraste corrigido sem alterar a cor principal e o fundo.";
    }

    private string _scope = "local";
    private bool _showPreview;
    private string _scenario = "compare";
    private int _width = 360;
    private string _dark = "light";
    private string _frameJson = ThemeDefinition.Default.ToJson();
    private string PreviewUrl => $"theme-preview?mode={_dark}&theme={Uri.EscapeDataString(_frameJson)}";
    private void RefreshPreview() => _frameJson = Json;
    private readonly Dictionary<string, string> _saved = [];
    private string SaveState => _saved.GetValueOrDefault(_scope) == Json ? "Salvo" :
        Definition == ThemeDefinition.Default && !_saved.ContainsKey(_scope) ? "Versão inicial" : "Alterações não salvas";

    private string? ValidColor(object? value)
    {
        if (value is string { Length: 7 } color && color[0] == '#' && color.Skip(1).All(char.IsAsciiHexDigit))
            return color;

        _status = "Use uma cor no formato #RRGGBB.";
        return null;
    }

    private int? ValidNumber(object? value, int min, int max, int step)
    {
        if (int.TryParse(value?.ToString(), out var number) && number >= min && number <= max && number % step == 0)
            return number;

        _status = $"Informe um valor de {min} a {max}, em passos de {step}.";
        return null;
    }
    private int Heading { get; set; } = 18;
    private int Body { get; set; } = 14;
    private int Border { get; set; } = 1;
    private int Density { get; set; } = 8;
    private string Timing { get; set; } = "ease";
    private readonly List<string> _history = [];
    private int _position = -1;

    private void Snapshot()
    {
        if (_position >= 0 && _history[_position] == Json) return;
        if (_position + 1 < _history.Count) _history.RemoveRange(_position + 1, _history.Count - _position - 1);
        if (_history.Count == 20) _history.RemoveAt(0);
        _history.Add(Json);
        _position = _history.Count - 1;
    }

    protected override void OnInitialized()
    {
        Snapshot();
        Theme.OnChange += ThemeChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await Theme.InitializeAsync();
        StateHasChanged();
    }

    private void ThemeChanged() => InvokeAsync(StateHasChanged);

    public void Dispose() => Theme.OnChange -= ThemeChanged;

    private void Restore(int step)
    {
        if (_position + step < 0 || _position + step >= _history.Count) return;
        _position += step;
        _input = _history[_position];
        Import();
    }

    private async Task ExportAsync(string format)
    {
        if (format != "json" && !Definition.HasReadablePairs) return;
        var content = format == "json" ? Json : Css;
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        await Downloads.DownloadAsync($"theme.{format}", stream, format == "json" ? "application/json" : "text/plain");
    }

    private string Font { get; set; } = "system";
    private int Shadow { get; set; } = 8;
    private int Motion { get; set; } = 150;
    private async Task SaveAsync()
    {
        var scope = _scope;
        var json = Json;
        var ok = scope == "local" ? await Storage.SaveAsync(json) : await Preferences.WriteAsync("theme." + scope, json);
        if (ok) _saved[scope] = json;
        _status = ok ? "Tema salvo neste navegador." : "Armazenamento indisponível.";
    }

    private async Task LoadAsync()
    {
        var scope = _scope;
        var previous = Json;
        var saved = scope == "local" ? await Storage.LoadAsync() : await Preferences.ReadAsync("theme." + scope);
        if (scope != _scope || Json != previous) return;
        if (saved is null)
        {
            _status = "Nenhum tema disponível neste navegador.";
            return;
        }

        if (ThemeDefinition.TryParse(saved, out var parsed)) _saved[scope] = parsed.ToJson();
        _input = saved;
        Import();
    }

    private async Task RemoveAsync()
    {
        var scope = _scope;
        var ok = scope == "local" ? await Storage.RemoveAsync() : await Preferences.WriteAsync("theme." + scope, null);
        if (ok) _saved.Remove(scope);
        _status = ok ? "Tema salvo removido." : "Armazenamento indisponível.";
    }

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

    private readonly string _previewClass = $"omni-preview-{Guid.NewGuid():N}";
    private string _success = ThemeSignals.Default.Success;
    private string _info = ThemeSignals.Default.Info;
    private string _warning = ThemeSignals.Default.Warning;
    private string _error = ThemeSignals.Default.Error;

    private void SetSignals(ThemeSignals colors) =>
        (_success, _info, _warning, _error) = (colors.Success, colors.Info, colors.Warning, colors.Error);

    private ThemeDefinition Definition => ThemeDefinition.Create(Accent, Foreground, Surface, Text, Radius, Gap,
        Font, Shadow, Motion, Heading, Body, Border, Density, Timing)
        .WithSignals(new ThemeSignals(_success, _info, _warning, _error));
    private string Css => Definition.ToCss();
    private string Json => Definition.ToJson();

    private void Toggle() => _confirmed = !_confirmed;

    private void Reset()
    {
        SetSignals(ThemeSignals.Default);
        _paletteMode = "light";
        _dark = "light";
        (Heading, Body, Border, Density, Timing) = (18, 14, 1, 8, "ease");
        (Font, Shadow, Motion) = ("system", 8, 150);
        (_size, _state) = (ComponentSize.Md, "ready");
        (Accent, Foreground, Surface, Text) = ("#115e59", "#ffffff", "#f0fdfa", "#134e4a");
        (Radius, Gap, _input, _status, _confirmed) = (12, 16, "", "Padrão restaurado.", false);
        Snapshot();
    }

    private void ApplyRevision(ThemeDefinition revision)
    {
        _input = revision.ToJson();
        Import();
    }

    private void Import()
    {
        _status = "JSON inválido. Use o formato exportado e cores #RRGGBB.";
        if (!ThemeDefinition.TryParse(_input, out var theme)) return;
        Manual();
        SetSignals(theme.Signals);
        (Accent, Foreground, Surface, Text) = (theme.Accent, theme.Foreground, theme.Surface, theme.Text);
        (Font, Shadow, Motion) = (theme.Font, theme.Shadow, theme.Motion);
        (Heading, Body, Border, Density, Timing) = (theme.Heading, theme.Body, theme.Border, theme.Density, theme.Timing);
        (Radius, Gap) = (theme.Radius, theme.Gap);
        Snapshot();
        _status = "Tema aplicado à proposta.";
    }

    private static string Contrast(double ratio)
        => $"{Math.Floor(ratio * 100) / 100:F2}∶1 ({(ratio >= 4.5 ? "AA" : "abaixo de AA")})";

    private static readonly ThemePreset[] PresetOptions = Enum.GetValues<ThemePreset>();

    private static readonly Dictionary<string, string> PaletteModeOptions = new()
    {
        ["light"] = "Automática · clara",
        ["dark"] = "Automática · escura",
        ["manual"] = "Manual",
    };

    private void ChangePalette()
    {
        UpdatePalette();
        Snapshot();
    }

    private static readonly Dictionary<string, string> FontOptions = new()
    {
        ["system"] = "Sistema",
        ["serif"] = "Serifada",
        ["mono"] = "Monoespaçada",
    };

    private static readonly Dictionary<string, string> TimingOptions = new()
    {
        ["ease"] = "ease",
        ["linear"] = "linear",
        ["ease-in-out"] = "ease-in-out",
    };

    private static readonly Dictionary<string, string> ScenarioOptions = new()
    {
        ["compare"] = "Comparação",
        ["app"] = "Aplicativo interativo",
    };

    private static readonly Dictionary<int, string> WidthOptions = new()
    {
        [360] = "Celular · 360 px",
        [768] = "Tablet · 768 px",
        [1280] = "Desktop · 1280 px",
    };

    private static readonly Dictionary<string, string> DarkOptions = new()
    {
        ["light"] = "Claro",
        ["dark"] = "Escuro",
    };

    private static readonly ComponentSize[] SizeOptions = Enum.GetValues<ComponentSize>();

    private static readonly Dictionary<string, string> StateOptions = new()
    {
        ["ready"] = "Disponível",
        ["loading"] = "Carregando",
        ["disabled"] = "Desabilitado",
    };

    private static readonly Dictionary<string, string> ScopeOptions = new()
    {
        ["local"] = "Navegador",
        ["org.demo"] = "Organização",
        ["org.demo.user"] = "Usuário",
    };
}
