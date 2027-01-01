using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Tests.Components.Inputs;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class FormDistributionTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    [InlineData(32)]
    public async Task NotifyValidationStateChanged_UnrelatedField_MaintainsExternalDelivery(int rows)
    {
        var context = new EditContext(new object());
        await using var host = new EditorValidationHost();
        host.Mount(context, rows);
        var external = 0;
        context.OnValidationStateChanged += (_, _) => external++;
        int Renders() => host.Counters.Sum(read => read());
        var initial = Renders();
        await host.Renderer.Dispatcher.InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) context.NotifyValidationStateChanged();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Distribution {host.Counters.Count} fields {external} events, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(20, external);
        Assert.Equal(initial, Renders());
    }

    [Fact]
    public async Task ValidateAsync_RepeatedEquivalentMessages_OnlyPublishesChanges()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        await using var host = new EditorValidationHost();
        var calls = 0;
        string[] errors = [];
        Func<string?, IEnumerable<string>> validate = _ =>
        {
            calls++;
            return errors;
        };
        var cut = host.Render<OmniTextBox>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.OnlyValidateIfDirty, false).Add(c => c.Validation, validate));
        var external = new ValidationMessageStore(context);
        external.Add(cut.Instance.FieldId, "External");
        var notifications = new List<string>();
        context.OnValidationStateChanged += (_, _) =>
            notifications.Add(string.Join(",", context.GetValidationMessages().Where(m => m != "External")));
        foreach (var next in new string[][] { [], ["First", "Second"], ["First", "Second"],
                     ["Second", "First"], ["Second", "Third"], [], [] })
        {
            errors = next;
            await cut.InvokeAsync(() => cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken));
        }
        Assert.Equal(7, calls);
        Assert.Equal(["External"], context.GetValidationMessages());
        Assert.Equal(["First,Second", "Second,First", "Second,Third", ""], notifications);
        external.Clear();
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Empty(cut.FindAll("[aria-invalid=true]"));
    }
}
