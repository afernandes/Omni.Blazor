using System;
using System.Diagnostics;
using System.Linq;
using Omni.Blazor.Spreadsheet;

var book = new Workbook();
var sheet = book.Add("Stock", 1_000_000, 100);
sheet.Apply(Enumerable.Range(0, 5000).Select(i => (new CellAddress(i, 0), "12")));
SheetRegion source = new(new(0, 0), new(4999, 0));
sheet.SetValidation(new(new(0, 1), new(4999, 1)), CellValidation.Number(0m, 100m, "Range"));
var samples = new double[30];
long bytes = 0;
for (int i = -5; i < samples.Length; i++)
{
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    long start = Stopwatch.GetTimestamp();
    sheet.Copy(source).Paste(new(0, 1));
    sheet.Undo();
    double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    long delta = GC.GetAllocatedBytesForCurrentThread() - allocated;
    if (sheet.Raw(new(4999, 1)) != "" || sheet.Raw(new(4999, 0)) != "12")
        throw new InvalidOperationException("Undo failed");
    if (i < 0) continue;
    bytes += delta;
    samples[i] = elapsed;
}
Array.Sort(samples);
Console.WriteLine(FormattableString.Invariant(
    $"medianMs={(samples[14] + samples[15]) / 2:F2} p95Ms={samples[28]:F2} allocatedBytes={bytes / samples.Length}"));
