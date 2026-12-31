#:project ../src/Omni.Blazor/Omni.Blazor.csproj
#:property PublishAot=false

using System.Diagnostics;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

using var service = new NotificationService();
if (args.Contains("--retention"))
{
    var references = QueueAndClear(service);
    for (var attempt = 0; attempt < 10; attempt++)
    {
        await Task.Delay(100);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        if (references.All(reference => !reference.IsAlive)) break;
    }

    var alive = references.Count(reference => reference.IsAlive);
    Console.WriteLine($"queued={references.Length},active={service.Messages.Count},alive={alive}");
    GC.KeepAlive(service);
    return alive == 0 && service.Messages.Count == 0 ? 0 : 1;
}

var message = new NotificationMessage { Duration = 0, Summary = "Saved" };
Console.WriteLine("read_snapshot,iteration,elapsed_ms,allocated_bytes");
foreach (var read in new[] { false, true })
{
    for (var iteration = -5; iteration < 10; iteration++)
    {
        var start = Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var n = 0; n < 1000; n++)
        {
            service.Notify(message);
            if (read && service.Messages.Count != n + 1) throw new InvalidOperationException();
        }
        service.Clear();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var elapsed = Stopwatch.GetElapsedTime(start);
        if (iteration >= 0)
            Console.WriteLine(FormattableString.Invariant($"{read},{iteration},{elapsed.TotalMilliseconds:F3},{allocated}"));
    }
}

return 0;

[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static WeakReference[] QueueAndClear(NotificationService service)
{
    var references = new WeakReference[1000];
    for (var n = 0; n < references.Length; n++)
    {
        var item = new NotificationMessage { Duration = 60000 };
        service.Notify(item);
        references[n] = new WeakReference(item);
    }

    if (service.Messages.Count != references.Length) throw new InvalidOperationException();
    service.Clear();
    return references;
}
