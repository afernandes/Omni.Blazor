using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class WorkflowEvolutionTests
{
    [Fact]
    public void TryOrder_DiamondGraph_RespectsDependenciesAndRejectsCycles()
    {
        DiagramNode[] nodes = [new() { Id = "last" }, new() { Id = "start" }, new() { Id = "a" }, new() { Id = "b" }];
        DiagramEdge[] edges = [new("1", "start", "yes", "a"), new("2", "start", "no", "b"),
            new("3", "a", "out", "last"), new("4", "b", "out", "last")];
        Assert.True(WorkflowGraph.TryOrder(nodes, edges, out var order));
        Assert.Equal(["start", "a", "b", "last"], order.Select(n => n.Id));
        Assert.False(WorkflowGraph.TryOrder(nodes, [.. edges, new("5", "last", "cycle", "start")], out _));
        Assert.False(WorkflowGraph.TryOrder(nodes, [new("1", "missing", "out", "a")], out _));
    }
}
