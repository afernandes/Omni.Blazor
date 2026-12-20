using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Forms;

internal sealed class CountingDataFormEditor<TModel> : OmniDataFormFieldRenderer<TModel, string> where TModel : class
{
    internal int Renders { get; private set; }

    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        Renders++;
    }
}
