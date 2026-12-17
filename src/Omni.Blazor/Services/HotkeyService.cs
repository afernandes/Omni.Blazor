using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

/// <summary>
/// Registry of keyboard shortcuts. Scoped: one instance per circuit (Server) or
/// per app (WASM). Components typically use <c>OmniHotkey</c>; code-behind /
/// service consumers call <see cref="RegisterAsync(string, Func{KeyboardEventArgs, Task}, bool, bool)"/>
/// directly.
///
/// Memory-leak defenses:
///   • A single <see cref="DotNetObjectReference"/> for the whole service. JS
///     calls back into <see cref="OnHotkeyAsync"/> with the registration id;
///     the service dispatches to the correct handler. Individual registrations
///     never own their own DotNet refs.
///   • Each <see cref="RegisterAsync(string, Func{KeyboardEventArgs, Task}, bool, bool)"/>
///     returns an <see cref="IAsyncDisposable"/>. Disposing it removes the
///     entry from the dictionary and tells JS to unregister.
///   • Dispose handles are idempotent — calling Dispose twice is safe.
///   • <see cref="DisposeAsync"/> on the service iterates remaining handles and
///     unregisters each (defense in depth for consumers that forget).
/// </summary>
public sealed class HotkeyService : IAsyncDisposable
{
    private readonly IOmniNavigationJsModule _js;
    private readonly Dictionary<string, Entry> _entries = new();
    private DotNetObjectReference<HotkeyService>? _selfRef;
    private readonly object _sync = new();
    private bool _disposed;

    internal HotkeyService(IOmniNavigationJsModule js) => _js = js;

    /// <summary>Number of active registrations (handy for leak tests).</summary>
    public int RegistrationCount
    {
        get { lock (_sync) return _entries.Count; }
    }

    private static readonly IReadOnlyList<HotkeyCombo[]> NoSequences = Array.Empty<HotkeyCombo[]>();
    private static readonly char[] SeqSeparators = { ' ', ',' };   // sequence steps: "g d" or VS-style "Ctrl+K, Ctrl+D"

    /// <summary>
    /// Register from a spec string. Alternatives split on <c>|</c>; an alternative
    /// with whitespace or commas is a SEQUENCE — <c>"g d"</c> (GitHub/Linear "go to")
    /// or VS-style <c>"Ctrl+K, Ctrl+D"</c> — fired by pressing the steps in succession.
    /// Mix freely: <c>"Ctrl+K|g d"</c> registers both a combo and a sequence.
    /// Note: register distinct, non-overlapping sequences. A bare single key that is
    /// also a sequence's first step (<c>"g"</c> + <c>"g d"</c>) shadows the sequence,
    /// and a sequence that is a prefix of a longer one (<c>"g d"</c> + <c>"g d e"</c>)
    /// fires first — the longer never completes.
    /// </summary>
    public Task<IAsyncDisposable> RegisterAsync(
        string combo,
        Func<KeyboardEventArgs, Task> handler,
        bool preventDefault = true,
        bool stopPropagation = false)
    {
        var (singles, sequences) = ParseSpec(combo);
        if (singles.Count == 0 && sequences.Count == 0)
            throw new ArgumentException($"Could not parse any combo or sequence from '{combo}'.", nameof(combo));
        return RegisterCoreAsync(singles, sequences, handler, preventDefault, stopPropagation);
    }

    public Task<IAsyncDisposable> RegisterAsync(
        HotkeyCombo combo,
        Func<KeyboardEventArgs, Task> handler,
        bool preventDefault = true,
        bool stopPropagation = false)
        => RegisterCoreAsync(new[] { combo }, NoSequences, handler, preventDefault, stopPropagation);

    public Task<IAsyncDisposable> RegisterAsync(
        IEnumerable<HotkeyCombo> combos,
        Func<KeyboardEventArgs, Task> handler,
        bool preventDefault = true,
        bool stopPropagation = false)
    {
        var comboArray = combos as IReadOnlyList<HotkeyCombo> ?? combos.ToArray();
        if (comboArray.Count == 0)
            throw new ArgumentException("At least one combo is required.", nameof(combos));
        return RegisterCoreAsync(comboArray, NoSequences, handler, preventDefault, stopPropagation);
    }

    // The serializer only ever reads these getters, so trimming would drop them.
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(HotkeyComboPayload))]
    private async Task<IAsyncDisposable> RegisterCoreAsync(
        IReadOnlyList<HotkeyCombo> combos,
        IReadOnlyList<HotkeyCombo[]> sequences,
        Func<KeyboardEventArgs, Task> handler,
        bool preventDefault,
        bool stopPropagation)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (combos.Count == 0 && sequences.Count == 0)
            throw new ArgumentException("At least one combo or sequence is required.");

        var id = $"hk-{Guid.NewGuid():N}";
        DotNetObjectReference<HotkeyService> reference;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            reference = _selfRef ??= DotNetObjectReference.Create(this);
        }

        await _js.InvokeVoidAsync("registerHotkey",
            id, reference, nameof(OnHotkeyAsync),
            combos.Select(ToJs),
            sequences.Select(seq => seq.Select(ToJs)),
            preventDefault, stopPropagation);

        lock (_sync)
        {
            if (!_disposed)
            {
                _entries.Add(id, new Entry(id, handler));
                return new Handle(this, id);
            }
        }

        // Disposal could not see a registration that was still being installed.
        await DetachAsync(id);
        throw new ObjectDisposedException(nameof(HotkeyService));

        static HotkeyComboPayload ToJs(HotkeyCombo c) => new()
        {
            Key = c.Key,
            Ctrl = c.Modifiers.HasFlag(Modifier.Ctrl),
            Alt = c.Modifiers.HasFlag(Modifier.Alt),
            Shift = c.Modifiers.HasFlag(Modifier.Shift),
            Meta = c.Modifiers.HasFlag(Modifier.Meta)
        };
    }

    /// <summary>
    /// Split a spec into single combos and sequences. <c>|</c> separates alternatives;
    /// an alternative with whitespace becomes an ordered sequence of combos.
    /// </summary>
    internal static (List<HotkeyCombo> singles, List<HotkeyCombo[]> sequences) ParseSpec(string spec)
    {
        var singles = new List<HotkeyCombo>();
        var sequences = new List<HotkeyCombo[]>();
        if (string.IsNullOrWhiteSpace(spec)) return (singles, sequences);

        foreach (var alt in spec.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // A sequence is space- or comma-separated combos, each parsing on its own
            // ("g d", "Ctrl+K Ctrl+D", or VS-style "Ctrl+K, Ctrl+D"). Requiring 2+ valid
            // steps means padding around '+' ("Ctrl + K") or a lone comma key ("Ctrl+,")
            // falls through and parses as a single combo instead of a dead sequence.
            if (alt.Contains(' ') || alt.Contains(','))
            {
                var steps = alt.Split(SeqSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (steps.Length >= 2)
                {
                    var combos = new List<HotkeyCombo>(steps.Length);
                    var ok = true;
                    foreach (var s in steps)
                    {
                        if (HotkeyCombo.TryParse(s, out var c)) combos.Add(c);
                        else { ok = false; break; }
                    }
                    if (ok) { sequences.Add(combos.ToArray()); continue; }
                }
            }
            if (HotkeyCombo.TryParse(alt, out var single)) singles.Add(single);
        }
        return (singles, sequences);
    }

    /// <summary>Toggle a registration without unregistering it.</summary>
    public async Task SetDisabledAsync(IAsyncDisposable handle, bool disabled)
    {
        if (handle is not Handle h) return;
        lock (_sync)
        {
            if (!_entries.ContainsKey(h.Id)) return;
        }
        try { await _js.InvokeVoidAsync("setHotkeyDisabled", h.Id, disabled); }
        catch { }
    }

    [JSInvokable]
    public async Task OnHotkeyAsync(string id, KeyboardEventArgs args)
    {
        Entry? entry;
        lock (_sync) _entries.TryGetValue(id, out entry);
        if (entry is not null)
        {
            try { await entry.Handler(args); }
            catch { /* swallow handler exceptions to keep dispatch alive */ }
        }
    }

    private async ValueTask UnregisterAsync(string id)
    {
        lock (_sync)
        {
            if (!_entries.Remove(id)) return;
        }
        await DetachAsync(id);
    }

    private async ValueTask DetachAsync(string id)
    {
        try { await _js.InvokeVoidAsync("unregisterHotkey", id); }
        catch { /* JS may already be gone during teardown. */ }
    }

    public async ValueTask DisposeAsync()
    {
        string[] ids;
        DotNetObjectReference<HotkeyService>? reference;
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            ids = _entries.Keys.ToArray();
            _entries.Clear();
            reference = _selfRef;
            _selfRef = null;
        }

        try
        {
            foreach (var id in ids) await DetachAsync(id);
        }
        finally
        {
            reference?.Dispose();
        }
    }

    private sealed record Entry(string Id, Func<KeyboardEventArgs, Task> Handler);

    private sealed class Handle : IAsyncDisposable
    {
        private readonly HotkeyService _svc;
        public string Id { get; }

        public Handle(HotkeyService svc, string id) { _svc = svc; Id = id; }

        public async ValueTask DisposeAsync()
        {
            await _svc.UnregisterAsync(Id);
        }
    }
}
