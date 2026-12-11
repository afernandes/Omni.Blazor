using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniFileUpload
{
    /// <summary>Allow selecting/dropping more than one file. Default false (single file replaces the previous).</summary>
    [Parameter] public bool Multiple { get; set; }
    /// <summary>HTML <c>accept</c> filter passed to the file input (e.g. <c>"image/*"</c>, <c>".pdf"</c>).</summary>
    [Parameter] public string? Accept { get; set; }

    /// <summary>Maximum size per file, in bytes. 0 = no limit. Default 10 MB.</summary>
    [Parameter] public long MaxFileSize { get; set; } = 10L * 1024 * 1024;

    /// <summary>Maximum number of files (Multiple only). 0 = no limit.</summary>
    [Parameter] public int MaxFileCount { get; set; }

    /// <summary>Main text shown inside the drop-zone. Default "Arraste arquivos aqui ou clique para selecionar".</summary>
    [Parameter] public string? LabelText { get; set; }
    /// <summary>Secondary hint under the label. When null, an auto hint listing Accept + max size is shown.</summary>
    [Parameter] public string? HintText { get; set; }

    /// <summary>Fires after files are added (validated), with the current accepted file list.</summary>
    [Parameter] public EventCallback<IReadOnlyList<IBrowserFile>> OnFilesSelected { get; set; }
    /// <summary>Fires when a file is removed from the list, with the removed file.</summary>
    [Parameter] public EventCallback<IBrowserFile> OnFileRemoved { get; set; }

    // ── Integração com EditContext / validators irmãos ──
    /// <summary>Expression apontando pra coleção de files no model — habilita validators irmãos.
    /// Ex: <c>FilesExpression="@(() => model.Anexos)"</c>.</summary>
    [Parameter] public Expression<Func<IReadOnlyList<IBrowserFile>?>>? FilesExpression { get; set; }

    /// <summary>Nome lógico — registra com OmniForm para validators irmãos.</summary>
    [Parameter] public string? Name { get; set; }

    [CascadingParameter] protected EditContext? FormEditContext { get; set; }
    [CascadingParameter] protected IOmniFormRegistry? FormRegistry { get; set; }

    private FieldIdentifier _fieldId;
    private bool _hasFieldId;

    string IOmniFormComponent.ResolvedName => Name ?? (_hasFieldId ? _fieldId.FieldName : string.Empty);
    FieldIdentifier IOmniFormComponent.FieldIdentifier => _fieldId;
    /// <summary>Lista de IBrowserFile selecionados (para validators custom).</summary>
    object? IOmniFormComponent.GetValue() => _files.Select(f => f.File).ToList();
    bool IOmniFormComponent.HasValue => _files.Count > 0;

    private readonly List<string> _inputIds = [$"up-{Guid.NewGuid():N}"];
    private string _id => _inputIds[^1];
    private string? _error;

    private string DefaultHint
    {
        get
        {
            if (MaxFileSize <= 0) return Accept ?? string.Empty;
            string size = string.Format(FormattingCulture, Texts.UpToSize, FormatSize(MaxFileSize));
            return string.IsNullOrEmpty(Accept) ? size : string.Concat(Accept, " · ", size);
        }
    }

    private readonly List<UploadFileEntry> _files = new();

    private string RootCss => CssBuilder.Default("omni-upload")
        .AddClass(Class)
        .Build();

    private async Task OnChangeAsync(InputFileChangeEventArgs e)
    {
        _error = null;
        if (Multiple && MaxFileCount > 0 && e.FileCount > MaxFileCount - _files.Count)
        {
            _error = string.Format(FormattingCulture, Texts.UploadFileCountExceeded, MaxFileCount);
            await ClearNativeInputAsync();
            return;
        }
        var incoming = Multiple ? e.GetMultipleFiles(e.FileCount) : new[] { e.File };
        string selectedInputId = _id;
        bool accepted = false;

        foreach (var file in incoming)
        {
            if (MaxFileSize > 0 && file.Size > MaxFileSize)
            {
                _error = string.Format(FormattingCulture, Texts.UploadFileSizeExceeded, file.Name, FormatSize(file.Size), FormatSize(MaxFileSize));
                continue;
            }
            if (!Multiple) _files.Clear();
            _files.Add(new UploadFileEntry(file, selectedInputId));
            accepted = true;
        }

        // IBrowserFile retains a reference to the originating InputFile. Keep that
        // element alive while files are listed; reusing it invalidates older streams.
        if (accepted)
        {
            _inputIds.Add($"up-{Guid.NewGuid():N}");
            PruneInputs();
        }

        if (OnFilesSelected.HasDelegate)
            await OnFilesSelected.InvokeAsync(_files.Select(f => f.File).ToList());
        NotifyEditContext();

        // Reset the underlying <input type="file"> so the same file can be
        // dropped/selected again. Browsers suppress the change event when the
        // FileList is identical, which would otherwise make re-adding a
        // just-removed file appear broken.
        if (!accepted) await ClearNativeInputAsync();
    }

    private async Task RemoveAsync(UploadFileEntry entry)
    {
        _files.Remove(entry);
        PruneInputs();
        if (OnFileRemoved.HasDelegate) await OnFileRemoved.InvokeAsync(entry.File);
        NotifyEditContext();
        await ClearNativeInputAsync();
    }

    private void NotifyEditContext()
    {
        // Sibling validators (OmniRequiredValidator etc.) reagem ao field change.
        if (_hasFieldId) FormEditContext?.NotifyFieldChanged(_fieldId);
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentOutOfRangeException.ThrowIfNegative(MaxFileSize);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxFileCount);
        if (FilesExpression is not null)
        {
            _fieldId = FieldIdentifier.Create(FilesExpression);
            _hasFieldId = true;
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && !string.IsNullOrEmpty(((IOmniFormComponent)this).ResolvedName))
        {
            FormRegistry?.RegisterComponent(this);
        }
    }

    public void Dispose() => FormRegistry?.UnregisterComponent(this);

    private void PruneInputs()
    {
        string active = _id;
        _inputIds.RemoveAll(id => id != active && !_files.Any(entry => entry.InputId == id));
    }

    private async Task ClearNativeInputAsync()
    {
        try { await JS.InvokeVoidAsync("clearFileInput", _id); }
        catch { }
    }

    private static string IconFor(string? mime) => mime switch
    {
        var m when m?.StartsWith("image/") == true => "star",       // could be "image" icon if added
        var m when m?.Contains("pdf") == true => "file-text",
        _ => "file-text"
    };

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:N1} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024):N1} MB";
        return $"{bytes / (1024.0 * 1024 * 1024):N2} GB";
    }
}
