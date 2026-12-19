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

    // â”€â”€ IntegraÃ§Ã£o com EditContext / validators irmÃ£os â”€â”€
    /// <summary>Expression apontando pra coleÃ§Ã£o de files no model â€” habilita validators irmÃ£os.
    /// Ex: <c>FilesExpression="@(() => model.Anexos)"</c>.</summary>
    [Parameter] public Expression<Func<IReadOnlyList<IBrowserFile>?>>? FilesExpression { get; set; }

    /// <summary>Nome lÃ³gico â€” registra com OmniForm para validators irmÃ£os.</summary>
    [Parameter] public string? Name { get; set; }

    [CascadingParameter] protected EditContext? FormEditContext { get; set; }
    [CascadingParameter] protected IOmniFormRegistry? FormRegistry { get; set; }

    private FieldIdentifier _fieldId;
    private bool _hasFieldId;

    private IOmniFormRegistry? _registeredForm;
    private string _resolvedName = string.Empty;

    string IOmniFormComponent.ResolvedName => _resolvedName;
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
            return string.IsNullOrEmpty(Accept) ? size : string.Concat(Accept, " Â· ", size);
        }
    }

    private readonly List<UploadFileEntry> _files = new();

    private string RootCss => CssBuilder.Default("omni-upload")
        .AddClass(Class)
        .Build();

    private async Task OnChangeAsync(string selectedInputId, InputFileChangeEventArgs e)
    {
        if (_disposed || selectedInputId != _id || e.FileCount == 0) return;
        _error = null;
        if (Multiple && MaxFileCount > 0 && e.FileCount > MaxFileCount - _files.Count)
        {
            _error = string.Format(FormattingCulture, Texts.UploadFileCountExceeded, MaxFileCount);
            await ClearNativeInputAsync();
            return;
        }
        var incoming = Multiple ? e.GetMultipleFiles(e.FileCount) : new[] { e.File };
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
        if (!accepted)
        {
            await ClearNativeInputAsync();
            return;
        }

        _inputIds.Add($"up-{Guid.NewGuid():N}");
        PruneInputs();

        if (OnFilesSelected.HasDelegate)
            await OnFilesSelected.InvokeAsync(_files.Select(f => f.File).ToList());
        NotifyEditContext();
    }

    private async Task RemoveAsync(UploadFileEntry entry)
    {
        if (_disposed || !_files.Remove(entry)) return;
        _error = null;
        PruneInputs();
        if (OnFileRemoved.HasDelegate) await OnFileRemoved.InvokeAsync(entry.File);
        NotifyEditContext();
    }

    private void NotifyEditContext()
    {
        // Sibling validators (OmniRequiredValidator etc.) reagem ao field change.
        if (!_disposed && _hasFieldId) FormEditContext?.NotifyFieldChanged(_fieldId);
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentOutOfRangeException.ThrowIfNegative(MaxFileSize);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxFileCount);
        _fieldId = FilesExpression is null ? default : FieldIdentifier.Create(FilesExpression);
        _hasFieldId = FilesExpression is not null;
        var name = Name ?? (_hasFieldId ? _fieldId.FieldName : string.Empty);
        if (!ReferenceEquals(_registeredForm, FormRegistry) || name != _resolvedName)
        {
            Unregister();
            _resolvedName = name;
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (_disposed || _registeredForm is not null || FormRegistry is null || _resolvedName.Length == 0)
            return;

        _registeredForm = FormRegistry;
        _registeredForm.RegisterComponent(this);
    }

    private void Unregister()
    {
        _registeredForm?.UnregisterComponent(this);
        _registeredForm = null;
    }

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _files.Clear();
        Unregister();
    }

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
