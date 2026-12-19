using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Interactions;

public partial class IsolationScreen
{
    [Parameter] public string Scenario { get; set; } = "";
    private static readonly int[] Rows = Enumerable.Range(0, 100).ToArray();
    private bool _visible;
    private void Toggle() => _visible = !_visible;
}
