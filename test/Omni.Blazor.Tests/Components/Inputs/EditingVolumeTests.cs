using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class EditingVolumeTests : TestContextBase
{
    [Fact]
    public async Task NotifyValidationStateChanged_TwoHundredFields_RendersOnlyChangedValidity()
    {
        var context = new EditContext(new object());
        var messages = new ValidationMessageStore(context);
        var fields = Enumerable.Range(0, 200).Select(_ => new StrongBox<string>("")).ToArray();
        var areas = fields.Take(100).Select(field => Render<OmniTextArea>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        var masks = fields.Skip(100).Select(field => Render<OmniMaskedTextBox>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Mask, "99-99"))).ToArray();
        int Renders() => areas.Sum(c => c.RenderCount) + masks.Sum(c => c.RenderCount);
        var initial = Renders();
        await areas[0].InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                messages.Clear();
                if (i % 2 == 0)
                {
                    messages.Add(() => fields[0].Value!, "Required");
                    messages.Add(() => fields[100].Value!, "Required");
                }
                context.NotifyValidationStateChanged();
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Validation batch {Renders() - initial} renders, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(20, Renders() - initial);
        Assert.Null(areas[0].Find("textarea").GetAttribute("aria-invalid"));
        Assert.Null(masks[0].Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void NotifyValidationStateChanged_TextArea_UpdatesErrorAndClearsIt()
    {
        var field = new StrongBox<string>("Text");
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var area = Render<OmniTextArea>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        messages.Add(() => field.Value!, "Invalid");
        context.NotifyValidationStateChanged();
        area.WaitForAssertion(() => Assert.Equal("true", area.Find("textarea").GetAttribute("aria-invalid")));
        messages.Clear();
        context.NotifyValidationStateChanged();
        area.WaitForAssertion(() => Assert.Null(area.Find("textarea").GetAttribute("aria-invalid")));
    }
}
