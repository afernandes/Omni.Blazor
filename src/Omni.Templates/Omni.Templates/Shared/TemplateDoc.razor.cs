using Microsoft.AspNetCore.Components;

namespace Omni.Templates.Shared;

public partial class TemplateDoc
{
    /// <summary>Template name (page H1).</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>One-line description under the title.</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>Razor source the user copies. When set, a "Ver código" toggle appears.</summary>
    [Parameter] public string? Code { get; set; }

    /// <summary>Optional route to view this template full-screen (no gallery chrome).</summary>
    [Parameter] public string? FullScreenPath { get; set; }

    /// <summary>Wrap the preview in a bordered surface. Default true.</summary>
    [Parameter] public bool Framed { get; set; } = true;

    /// <summary>The live template markup.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Embedded template displayed by this preview.</summary>
    [Parameter] public string? SourceName { get; set; }

    private bool _show;
    private bool _copied;
    private string? _feedback;
    private bool HasSource => SourceName is not null || !string.IsNullOrEmpty(Code);
    private string Source => SourceName is null ? Code ?? "" : TemplateSource.Read(SourceName);

    private void ToggleCode()
    {
        _show = !_show;
        _copied = false;
        _feedback = null;
    }

    private async Task CopyAsync()
    {
        _copied = await Clipboard.TryWriteTextAsync(Source);
        _feedback = _copied ? "Código copiado." : "Não foi possível copiar. Selecione o código abaixo.";
    }
}
