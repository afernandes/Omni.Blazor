using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniTabItem
{
    protected override void OnInitialized()
    {
        Parent?.Register(this);
        RegisterParameter<(string, string?, bool, bool)>(nameof(Title))
            .WithParameter(() => (Title, Icon, Closable, Pinned))
            .WithChangeHandler(change =>
            {
                if (change.LastValue != change.Value) Parent?.RefreshHeader(this, change.LastValue.Item4 != Pinned);
            })
            .Attach();
    }

    [CascadingParameter] internal OmniTabs? Parent { get; set; }

    /// <summary>Tab label shown on the tab button. Required.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    /// <summary>Optional icon name shown before the title on the tab button.</summary>
    [Parameter] public string? Icon { get; set; }
    /// <summary>The tab's panel content, rendered while active or when the parent enables KeepAlive.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    public void Dispose() => Parent?.Unregister(this);

    /// <summary>Allow closing this tab via the close control or Delete.</summary>
    [Parameter] public bool Closable { get; set; }

    /// <summary>Keep this tab at the start and prevent closing and dragging.</summary>
    [Parameter] public bool Pinned { get; set; }
}
