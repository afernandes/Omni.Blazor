namespace Forneria.Demo.Pages.Pages.Showcase.Data;

internal sealed record TreeGridOrgNode(
    string Id,
    string Name,
    string Owner,
    int People,
    IReadOnlyList<TreeGridOrgNode>? ChildNodes = null)
{
    public IReadOnlyList<TreeGridOrgNode> Children { get; } = ChildNodes ?? [];
}
