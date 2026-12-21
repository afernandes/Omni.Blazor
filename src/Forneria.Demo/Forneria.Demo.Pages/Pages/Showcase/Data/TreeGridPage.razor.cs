namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class TreeGridPage
{
    private static readonly int[] Roots = Enumerable.Range(1, 500).Select(i => i * 10).ToArray();
    private string? _search;
    private Func<int, bool>? SearchFilter => string.IsNullOrWhiteSpace(_search)
        ? null : id => id.ToString().Contains(_search.Trim(), StringComparison.Ordinal);

    private static bool IsGroup(int id) => id % 10 == 0;
    private static IEnumerable<int> ChildrenOf(int id) => IsGroup(id) ? Enumerable.Range(id + 1, 9) : [];

    private TreeGridOrgNode? _selected;

    private readonly TreeGridOrgNode[] _organization =
    [
        new("company", "Omni Commerce", "Diretoria", 84,
        [
            new("engineering", "Engenharia", "Marina", 32,
            [
                new("platform", "Plataforma", "Rafael", 14),
                new("product", "Produto", "Carla", 18)
            ]),
            new("operations", "Operações", "Beatriz", 28),
            new("sales", "Vendas", "Eduardo", 24)
        ])
    ];

    private readonly TreeGridLazyNode[] _lazyRoots =
    [
        new("src", "src", true, "—"),
        new("docs", "docs", true, "—")
    ];

    private static async ValueTask<IReadOnlyList<TreeGridLazyNode>> ProvideChildrenAsync(
        TreeGridLazyNode parent,
        CancellationToken cancellationToken)
    {
        await Task.Delay(700, cancellationToken);
        return parent.Id switch
        {
            "src" =>
            [
                new("components", "Components", true, "—"),
                new("program", "Program.cs", false, "6 KB")
            ],
            "components" =>
            [
                new("treegrid", "OmniTreeGrid.razor", false, "8 KB"),
                new("treegridcs", "OmniTreeGrid.razor.cs", false, "22 KB")
            ],
            "docs" =>
            [
                new("readme", "README.md", false, "12 KB"),
                new("catalog", "components.json", false, "480 KB")
            ],
            _ => []
        };
    }
}
