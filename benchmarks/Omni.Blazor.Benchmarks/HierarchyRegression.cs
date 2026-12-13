namespace Omni.Blazor.Benchmarks;

internal static class HierarchyRegression
{
    internal static void Setup_ValidAndDuplicateKeys_ChecksMeasuredWork()
    {
        foreach (var count in new[] { 100, 1_000, 100_000 })
        {
            var benchmark = new DataGridHierarchyBenchmarks { RowCount = count };
            benchmark.Setup();
            Console.WriteLine($"Rows={count} collapsed={benchmark.TreeCollapsed()} expanded={benchmark.TreeFullyExpanded()} rebuilt={benchmark.RebuildOnItemsChange()}");
        }

        try
        {
            DataGridHierarchyBenchmarks.ValidateKeys([new(0, [new(1, [])]), new(1, [])], 3);
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("Rejected duplicate root and child key.");
            return;
        }
        throw new InvalidOperationException("Duplicate keys were accepted.");
    }
}
