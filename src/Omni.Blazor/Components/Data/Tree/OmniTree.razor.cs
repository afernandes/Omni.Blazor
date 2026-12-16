using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniTree : IAsyncDisposable
{
    [Inject] private IOmniDataJsModule DataModule { get; set; } = default!;
    private readonly ElementRegistration _keys = new();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender) await _keys.AttachAsync(DataModule, "mountTreeKeys", Element);
    }

    public ValueTask DisposeAsync() => _keys.DisposeAsync();

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        var visible = VisibleNodes();
        if (visible.Count == 0 || e.AltKey || e.CtrlKey || e.MetaKey) return;

        var current = _focusedItem is not null && visible.Contains(_focusedItem)
            ? _focusedItem : visible[0];
        var idx = visible.IndexOf(current);

        switch (e.Key)
        {
            case "ArrowDown":
                if (idx < visible.Count - 1) await FocusNodeAsync(visible[idx + 1]);
                break;
            case "ArrowUp":
                if (idx > 0) await FocusNodeAsync(visible[idx - 1]);
                break;
            case "ArrowRight":
                if (current.CanExpand && !current.IsExpanded)
                {
                    await current.ExpandAsync();
                }
                else if (current.CanExpand && current.IsExpanded)
                {
                    var first = current.ChildItems.FirstOrDefault();
                    if (first is not null) await FocusNodeAsync(first);
                }
                break;
            case "ArrowLeft":
                if (current.CanExpand && current.IsExpanded)
                {
                    await current.CollapseAsync();
                }
                else if (current.Parent is not null)
                {
                    await FocusNodeAsync(current.Parent);
                }
                break;
            case "Home":
                await FocusNodeAsync(visible[0]);
                break;
            case "End":
                await FocusNodeAsync(visible[^1]);
                break;
            case " ":
                if (AllowCheckboxes) await current.CheckFromKeyboardAsync();
                else await current.SelectFromKeyboardAsync();
                break;
            case "Enter":
                if (AllowCheckboxes) await current.CheckFromKeyboardAsync();
                else await current.SelectFromKeyboardAsync();
                break;
        }
    }
}
