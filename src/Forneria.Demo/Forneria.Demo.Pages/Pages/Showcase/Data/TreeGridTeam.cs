namespace Forneria.Demo.Pages.Pages.Showcase.Data;

internal sealed record TreeGridTeam(int Id, int? ParentId)
{
    public required string Name { get; set; }
}
