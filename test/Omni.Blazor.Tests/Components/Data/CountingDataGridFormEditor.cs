using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Data;

internal sealed class CountingDataGridFormEditor<TModel> : OmniDataGridFormEditor<TModel> where TModel : class
{
    internal int Renders { get; private set; }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        Renders++;
    }
}
