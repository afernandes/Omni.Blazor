namespace Forneria.Demo.Pages.Pages.Showcase.Data;

internal sealed record TreeGridActivity(int Id, int? ParentId, string Team)
{
    public int Revision { get; init; }
    public required string Name { get; set; }
    public decimal Hours { get; set; }
}
