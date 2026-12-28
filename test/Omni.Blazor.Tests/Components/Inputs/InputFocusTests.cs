using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class InputFocusTests : TestContextBase
{
    [Fact]
    public async Task FocusAsync_MixedEditors_InvokesNativeFocusForEachInput()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var text = Render<OmniTextBox>();
        var area = Render<OmniTextArea>();
        var mask = Render<OmniMaskedTextBox>(p => p.Add(c => c.Mask, "999"));
        var number = Render<OmniNumeric<decimal>>();

        await text.Instance.FocusAsync();
        await area.Instance.FocusAsync();
        await mask.Instance.FocusAsync();
        await number.Instance.FocusAsync();

        var calls = JSInterop.Invocations.Where(call => call.Identifier == "Blazor._internal.domWrapper.focus");
        var ids = calls.Select(call => Assert.IsType<ElementReference>(call.Arguments[0]).Id).ToArray();
        Assert.Equal(4, ids.Distinct().Count());
        Assert.All(ids, id => Assert.False(string.IsNullOrWhiteSpace(id)));
    }
}
