namespace Omni.Blazor.Services;

/// <summary>One immutable-at-open command rendered by <c>OmniContextMenuHost</c>.</summary>
public class ContextMenuItem
{
    /// <summary>Visible and accessible item label.</summary>
    public string? Text { get; set; }

    /// <summary>Optional leading icon.</summary>
    public string? Icon { get; set; }

    /// <summary>Optional keyboard shortcut hint.</summary>
    public string? Shortcut { get; set; }

    /// <summary>Optional secondary description.</summary>
    public string? Description { get; set; }

    /// <summary>Optional visual group label.</summary>
    public string? Group { get; set; }

    /// <summary>Whether this entry is a separator.</summary>
    public bool IsSeparator { get; set; }

    /// <summary>Whether this entry uses destructive styling.</summary>
    public bool IsDanger { get; set; }

    /// <summary>Whether activation is unavailable.</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional nested commands. A nonempty branch opens a new level instead of executing OnClick.</summary>
    public IReadOnlyList<ContextMenuItem> Children { get; set; } = [];

    /// <summary>Load nested commands on demand. Takes precedence over Children. Cancelled on back, replacement or close.</summary>
    public Func<CancellationToken, Task<IReadOnlyList<ContextMenuItem>>>? LoadChildrenAsync { get; set; }

    /// <summary>Asynchronous activation callback.</summary>
    public Func<Task>? OnClick { get; set; }

    /// <summary>Creates a separator entry.</summary>
    public static ContextMenuItem Separator() => new() { IsSeparator = true };
}
