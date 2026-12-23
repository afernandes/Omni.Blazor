namespace Omni.Blazor.Tests.Components.Data;

internal sealed class GridStock
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int Version { get; set; }
    public Guid? Operation { get; set; }
}
