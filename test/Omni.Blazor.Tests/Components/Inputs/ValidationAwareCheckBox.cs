using Microsoft.AspNetCore.Components.Rendering;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

internal sealed class ValidationAwareCheckBox : OmniCheckBox
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        base.BuildRenderTree(builder);
        builder.AddContent(0, ValidationMessages.FirstOrDefault());
    }
}
