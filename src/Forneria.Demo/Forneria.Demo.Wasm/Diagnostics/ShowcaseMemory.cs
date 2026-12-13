using Microsoft.JSInterop;

namespace Forneria.Demo.Wasm.Diagnostics;

/// <summary>Samples the managed heap in the standalone showcase without forcing collections.</summary>
public static class ShowcaseMemory
{
    [JSInvokable]
    public static long ManagedHeapBytes() => GC.GetTotalMemory(forceFullCollection: false);

    [JSInvokable]
    public static long ManagedAllocatedBytes() => GC.GetTotalAllocatedBytes(precise: false);
}
