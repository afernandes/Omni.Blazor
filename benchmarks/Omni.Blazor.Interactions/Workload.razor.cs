using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Interactions;

public partial class Workload
{
    private static readonly int[] Rows = Enumerable.Range(0, 100_000)
        .Select(i => i * 7919 % 100_000).ToArray();
    private static readonly Func<string?, Task<string?>> Validator = async value =>
    {
        await Task.Yield();
        return value == "bad" ? "Invalid" : null;
    };

    private readonly StrongBox<string>[] _fields = Enumerable.Range(0, 63)
        .Select(_ => new StrongBox<string>("")).ToArray();
    private readonly string _value = "";
    private readonly EditContext _context;
    private OmniDataGrid<int>? _grid;
    private OmniTextBox? _input;

    public Workload() => _context = new EditContext(this);

    internal void TrackComponents(List<WeakReference> references)
    {
        references.Add(new WeakReference(_grid));
        references.Add(new WeakReference(_input));
    }
}
