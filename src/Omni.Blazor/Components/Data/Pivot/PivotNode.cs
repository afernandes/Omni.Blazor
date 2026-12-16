using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotNode<TItem>
{
    public object? Key;
    public OmniPivotFieldBase<TItem> Field = null!;
    public int Level;
    public List<int> Indices = new();
    public List<PivotNode<TItem>> Children = new();
    public PivotNode<TItem>? Parent;
    public string PathKey = "";
    public bool IsLeaf => Children.Count == 0;
}
