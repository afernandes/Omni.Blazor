using System.Diagnostics;
using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class PersistenceFlowLifetimeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dispose_SnapshotRestoreCycles_ReleasesFormAndCopies(bool deep)
    {
        var model = new ComplexFormModel();
        for (int i = 0; i < 20; i++) model.Contatos.Add(new FormFlowModel());
        var context = new EditContext(model);
        var references = new List<WeakReference>();
        for (int i = 0; i < 5; i++) await ExerciseAsync(context, references, deep);
        await Task.Yield();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        int retained = references.Count(reference => reference.IsAlive);
        GC.KeepAlive(context);
        Assert.Equal(deep ? 10 : 5, references.Count);
        Assert.Equal(0, retained);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task ExerciseAsync(EditContext context, List<WeakReference> references, bool deep)
    {
        await using var host = new Inputs.EditorValidationHost();
        var model = (ComplexFormModel)context.Model;
        ComplexFormModel? lastCopy = null;
        Func<ComplexFormModel, ComplexFormModel>? factory = deep
            ? source => lastCopy = PersistenceFlowTests.Copy(source)
            : null;
        var cut = host.Render<OmniForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.SnapshotFactory, factory).AddChildContent("form"));
        references.Add(new WeakReference(cut.Instance));
        await cut.InvokeAsync(() =>
        {
            var form = cut.Instance;
            var start = Stopwatch.GetTimestamp();
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int index = 0; index < 200; index++)
            {
                form.Snapshot();
                model.Pais = 5;
                form.Restore();
            }
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Persistence cycle {deep} {bytes} bytes, {elapsed.TotalMilliseconds:F3} ms");
        });
        Assert.Equal(1, model.Pais);
        if (deep) references.Add(new WeakReference(lastCopy));
        await host.DisposeComponentsAsync();
    }
}
