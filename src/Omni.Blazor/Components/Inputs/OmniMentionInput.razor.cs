using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniMentionInput
{
    /// <summary>Cancellable provider receiving the text after @ as Search. Results must have unique stable IDs.</summary>
    [Parameter, EditorRequired] public OmniItemsProvider<MentionItem>? ItemsProvider { get; set; }
    /// <summary>Maximum visible suggestions, from 1 to 50. Default 8.</summary>
    [Parameter] public int MaxSuggestions { get; set; } = 8;
    /// <summary>Maximum input length in UTF-16 characters. Default 32,000.</summary>
    [Parameter] public int MaxLength { get; set; } = 32_000;
    /// <summary>Visible textarea rows. Default 3.</summary>
    [Parameter] public int Rows { get; set; } = 3;
    /// <summary>Placeholder for the message composer.</summary>
    [Parameter] public string? Placeholder { get; set; }
    /// <summary>Accessible textarea label.</summary>
    [Parameter] public string? AriaLabel { get; set; }
    /// <summary>Current structured mentions. Editing a mention removes its identity; edits before it adjust its span.</summary>
    [Parameter] public EventCallback<IReadOnlyList<MentionSelection>> MentionsChanged { get; set; }
    /// <summary>Diagnostic callback when loading suggestions fails.</summary>
    [Parameter] public EventCallback<Exception> ItemsProviderFailed { get; set; }
    private readonly ItemsProviderCoordinator<MentionItem> _requests = new();
    private readonly List<MentionSelection> _mentions = [];
    private IReadOnlyList<MentionItem> _items = [];
    private ElementReference _input;
    private DotNetObjectReference<OmniMentionInput>? _receiver;
    private string _text = "";
    private int _mentionStart, _mentionLength, _highlighted;
    private long _version;
    private bool _loading, _error, _disposed;
    private bool _ready;
    private readonly string _generatedId = "omni-mention-" + Guid.NewGuid().ToString("N");
    private string RootCss => CssBuilder.Default("omni-mention-input").AddClass("omni-invalid", IsInvalid).AddClass(Class).Build();
    private string EffectiveInputId => InputId ?? _generatedId;
    private string ListId => EffectiveInputId + "-mentions";

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _text = Value ?? "";
        RegisterParameter<string?>(nameof(Value)).WithParameter(() => Value).WithChangeHandler(() =>
        {
            string value = Value ?? "";
            if (value == _text) return;
            UpdateMentionSpans(value);
            _text = value;
            Close();
            StateHasChanged();
        }).Attach();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        if (firstRender)
        {
            _receiver = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("mentionInputCreate", _input, _receiver);
            if (_disposed) { await JS.InvokeVoidAsync("mentionInputDestroy", _input); return; }
            _ready = true;
            StateHasChanged();
        }
        await JS.InvokeVoidAsync("mentionInputSetOpen", _input, _items.Count > 0);
    }

    /// <summary>Browser input callback, including the actual caret position.</summary>
    [JSInvokable]
    public async Task OnMentionTextChanged(string text, int caret)
    {
        if (_disposed || Disabled || ReadOnly) return;
        if (MaxSuggestions is < 1 or > 50 || MaxLength < 1) throw new InvalidOperationException("Invalid mention input limits.");
        if (text.Length > MaxLength) return;
        long version = ++_version;
        _requests.CancelCurrent();
        UpdateMentionSpans(text);
        _text = text;
        _items = [];
        _loading = false;
        _error = false;
        await SetValueAsync(text);
        if (_disposed || version != _version) return;
        await MentionsChanged.InvokeAsync(_mentions.ToArray());
        if (_disposed || version != _version) return;
        caret = Math.Clamp(caret, 0, text.Length);
        int start = caret == 0 ? -1 : text.LastIndexOf('@', caret - 1, caret);
        if (start < 0 || (start > 0 && !char.IsWhiteSpace(text[start - 1]))) { StateHasChanged(); return; }
        string search = text[(start + 1)..caret];
        var provider = ItemsProvider;
        if (search.Length > 64 || search.Any(char.IsWhiteSpace) || provider is null) { StateHasChanged(); return; }
        _mentionStart = start;
        _mentionLength = caret - start;
        _loading = true;
        StateHasChanged();
        try
        {
            var page = await _requests.LoadAsync(provider, new(search, 0, MaxSuggestions), TimeSpan.FromMilliseconds(150));
            if (_disposed || version != _version || page is null) return;
            _items = page.Items.Where(x => !string.IsNullOrWhiteSpace(x.Id) && !string.IsNullOrWhiteSpace(x.Label))
                .DistinctBy(x => x.Id, StringComparer.Ordinal).ToArray();
            _highlighted = 0;
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (!_disposed && version == _version) { _error = true; await ItemsProviderFailed.InvokeAsync(error); } }
        finally { if (!_disposed && version == _version) { _loading = false; StateHasChanged(); } }
    }

    /// <summary>Browser keyboard callback; composing IME events are handled natively.</summary>
    [JSInvokable]
    public async Task OnMentionKey(string key)
    {
        if (_disposed) return;
        if (key == "Escape") { Close(); StateHasChanged(); return; }
        if (_items.Count == 0) return;
        if (key == "ArrowDown") _highlighted = (_highlighted + 1) % _items.Count;
        else if (key == "ArrowUp") _highlighted = (_highlighted + _items.Count - 1) % _items.Count;
        else if (key is "Enter" or "Tab") await SelectAsync(_items[_highlighted]);
        if (!_disposed) StateHasChanged();
    }

    private async Task SelectAsync(MentionItem item)
    {
        if (_disposed || Disabled || ReadOnly) return;
        string inserted = "@" + item.Label;
        string next = _text[.._mentionStart] + inserted + " " + _text[(_mentionStart + _mentionLength)..];
        if (next.Length > MaxLength) return;
        long version = ++_version;
        bool applied = await JS.InvokeAsync<bool>("mentionInputReplace", _input, _text, next, _mentionStart + inserted.Length + 1);
        if (_disposed || version != _version || !applied) return;
        UpdateMentionSpans(next);
        _mentions.Add(new(item.Id, item.Label, _mentionStart, inserted.Length));
        _text = next;
        Close();
        await SetValueAsync(next);
        if (!_disposed) await MentionsChanged.InvokeAsync(_mentions.OrderBy(x => x.Start).ToArray());
    }

    private void UpdateMentionSpans(string next)
    {
        int prefix = 0;
        while (prefix < Math.Min(_text.Length, next.Length) && _text[prefix] == next[prefix]) prefix++;
        int suffix = 0;
        while (suffix < Math.Min(_text.Length, next.Length) - prefix && _text[^(suffix + 1)] == next[^(suffix + 1)]) suffix++;
        int oldEnd = _text.Length - suffix;
        int delta = next.Length - _text.Length;
        for (int i = _mentions.Count - 1; i >= 0; i--)
        {
            var mention = _mentions[i];
            if (mention.Start >= oldEnd) _mentions[i] = mention with { Start = mention.Start + delta };
            else if (mention.Start + mention.Length > prefix) _mentions.RemoveAt(i);
        }
    }
    private void Close() { ++_version; _requests.CancelCurrent(); _items = []; _loading = false; }
    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        base.Dispose();
        _requests.Dispose();
        try { if (_receiver is not null) await JS.InvokeVoidAsync("mentionInputDestroy", _input); }
        catch (JSDisconnectedException) { }
        finally { _receiver?.Dispose(); _receiver = null; }
    }
}
