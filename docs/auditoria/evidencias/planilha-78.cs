using System;
using System.Diagnostics;
using System.Linq;
using Omni.Blazor.Spreadsheet;

var sheet = new Worksheet("Budget", 1000000, 100);
sheet.Apply(Enumerable.Range(0, 4000).SelectMany(i => new[]
{
    (new CellAddress(i, 0), "1"), (new CellAddress(i, 1), $"=A{i+1}*2")
}));
for (int i = 0; i < 4000; i++) _ = sheet.Value(new(i, 1));
var samples = new double[100];
long bytes = 0;
for (int i = -10; i < samples.Length; i++)
{
    long before = GC.GetAllocatedBytesForCurrentThread();
    long start = Stopwatch.GetTimestamp();
    sheet.Set("A1", i % 2 == 0 ? "2" : "3");
    if ((decimal)sheet.Value(new(0, 1)) != (i % 2 == 0 ? 4m : 6m)) throw new Exception();
    var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    if (i < 0) continue;
    samples[i] = ms;
    bytes += GC.GetAllocatedBytesForCurrentThread() - before;
}
Array.Sort(samples);
Console.WriteLine(FormattableString.Invariant(
    $"medianMs={(samples[49]+samples[50])/2:F4} p95Ms={samples[94]:F4} allocatedBytes={bytes/100}"));
