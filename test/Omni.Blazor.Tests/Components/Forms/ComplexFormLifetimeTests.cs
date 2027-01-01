using System.Diagnostics;
using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class ComplexFormLifetimeTests
{
    [Fact]
    public async Task Dispose_RepeatedCollectionsWithLiveContext_ReleasesParentAndChildForms()
    {
        var model = new ComplexFormModel();
        for (int index = 0; index < 12; index++) model.Contatos.Add(new FormFlowModel());
        var context = new EditContext(model);
        var references = new List<WeakReference>();
        for (int iteration = 0; iteration < 5; iteration++)
            await ExerciseAsync(context, references);
        await Task.Yield();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        int retained = references.Count(reference => reference.IsAlive);
        GC.KeepAlive(context);
        Assert.Equal(65, references.Count);
        Assert.Equal(0, retained);
        Assert.Empty(context.GetValidationMessages());
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task ExerciseAsync(EditContext context, List<WeakReference> references)
    {
        await using var host = new Inputs.EditorValidationHost();
        var cut = host.Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Schema, ComplexFormCollectionTests.CreateSchema()));
        references.Add(new WeakReference(cut.Instance));
        foreach (var child in cut.FindComponents<OmniDataForm<FormFlowModel>>())
            references.Add(new WeakReference(child.Instance));
        await cut.InvokeAsync(() =>
        {
            var start = Stopwatch.GetTimestamp();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int index = 0; index < 40; index++)
            {
                if (index % 10 == 0) ((ComplexFormModel)context.Model).Contatos.Reverse();
                cut.Render();
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            var elapsed = Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Complex cycle {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(12, cut.FindComponents<OmniDataForm<FormFlowModel>>().Count);
        await host.DisposeComponentsAsync();
    }
}
