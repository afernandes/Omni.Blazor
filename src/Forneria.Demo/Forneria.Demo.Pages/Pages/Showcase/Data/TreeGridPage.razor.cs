using Omni.Blazor.Components;
using Omni.Blazor.Models;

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

    private OmniTreeGrid<TreeGridTeam>? _teamGrid;
    private readonly List<TreeGridTeam> _teams =
    [
        new(1, null) { Name = "Desenvolvimento" },
        new(2, null) { Name = "Operações" },
        new(3, 1) { Name = "Aplicações" },
        new(4, 2) { Name = "Logística" }
    ];

    private int _nextTeam = 5;
    private TreeGridTeam[] _departments = [];

    protected override void OnInitialized()
    {
        RefreshDepartments();
        _activityRoots = [_activities[0]];
    }

    private void RefreshDepartments() => _departments = _teams.Where(team => team.ParentId is null).ToArray();
    private IEnumerable<TreeGridTeam> TeamChildren(TreeGridTeam parent) => _teams.Where(team => team.ParentId == parent.Id);
    private static TreeGridTeam CopyTeam(TreeGridTeam team) => team with { };

    private static async ValueTask<string?> ValidateTeamAsync(TreeGridTeam team, CancellationToken token)
    {
        await Task.Delay(100, token);
        return string.IsNullOrWhiteSpace(team.Name) ? "Informe o nome da equipe." : null;
    }

    private void SaveTeam(TreeGridTeam team)
    {
        _teams[_teams.FindIndex(item => item.Id == team.Id)] = team;
        RefreshDepartments();
    }

    private Task AddTeamAsync(TreeGridTeam department) =>
        _teamGrid!.RequestChangeAsync(new(TreeGridOperation.Insert,
            new(_nextTeam, department.Id) { Name = $"Equipe {_nextTeam}" }, department.Id));

    private Task MoveTeamAsync(TreeGridTeam team) =>
        _teamGrid!.RequestChangeAsync(new(TreeGridOperation.Move, team, team.ParentId == 1 ? 2 : 1));

    private Task RemoveTeamAsync(TreeGridTeam team) =>
        _teamGrid!.RequestChangeAsync(new(TreeGridOperation.Delete, team));

    private void ChangeTeam(TreeGridChange<TreeGridTeam> change)
    {
        switch (change.Operation)
        {
            case TreeGridOperation.Insert:
                _teams.Add(change.Item);
                _nextTeam++;
                break;
            case TreeGridOperation.Delete:
                _teams.Remove(change.Item);
                break;
            case TreeGridOperation.Move:
                SaveTeam(change.Item with { ParentId = (int)change.ParentKey! });
                return;
        }
        RefreshDepartments();
    }

    private TreeGridActivity[] _activities =
    [
        new(1, null, "Produto") { Name = "Lançamento" },
        new(2, 1, "Design") { Name = "Protótipo", Hours = 8 },
        new(3, 1, "Engenharia") { Name = "Integração", Hours = 12 },
        new(4, 1, "Design") { Name = "Revisão", Hours = 4 }
    ];

    private IEnumerable<TreeGridActivity> ActivityChildren(TreeGridActivity parent) =>
        _activities.Where(item => item.ParentId == parent.Id);

    private static TreeGridActivity CopyActivity(TreeGridActivity item) => item with { };

    private static ValueTask<string?> CheckActivity(TreeGridActivity item, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult(string.IsNullOrWhiteSpace(item.Name) ? "Informe a atividade." : null);
    }

    private ValueTask<TreeGridCommitResult<TreeGridActivity>> CommitPlanAsync(
        TreeGridCommit<TreeGridActivity> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var conflicts = _activities.Where(item => request.Versions.TryGetValue(item.Id, out var revision) &&
            !Equals(revision, item.Revision)).ToArray();
        if (conflicts.Length > 0)
            return ValueTask.FromResult(new TreeGridCommitResult<TreeGridActivity>(TreeGridCommitStatus.Conflict, Conflicts: conflicts));
        var updated = request.Items.ToDictionary(item => item.Id, item => item with { Revision = item.Revision + 1 });
        _activities = _activities.Select(item => updated.GetValueOrDefault(item.Id, item)).ToArray();
        _activityRoots = [_activities[0]];
        StateHasChanged();
        return ValueTask.FromResult(new TreeGridCommitResult<TreeGridActivity>(TreeGridCommitStatus.Committed));
    }

    private TreeGridActivity[] _activityRoots = [];

    private ValueTask<string?> CheckPlanAsync(IReadOnlyList<TreeGridActivity> changes, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var updated = changes.ToDictionary(item => item.Id);
        var hours = _activities.Where(item => item.ParentId.HasValue)
            .Sum(item => updated.GetValueOrDefault(item.Id, item).Hours);
        return ValueTask.FromResult(hours > 40m ? "O planejamento ultrapassa o limite de 40 horas." : null);
    }

    private ValueTask<OmniItemsPage<TreeGridOrgNode>> ReadOrganizationAsync(TreeGridPageRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        bool Matches(TreeGridOrgNode item) => string.IsNullOrWhiteSpace(request.Query.Search) ||
            item.Name.Contains(request.Query.Search, StringComparison.OrdinalIgnoreCase) || item.Children.Any(Matches);
        var siblings = request.ParentKey is null ? _organization.AsEnumerable()
            : _organization.Concat(_organization.SelectMany(item => item.Children))
                .First(item => Equals(item.Id, request.ParentKey)).Children;
        var matches = siblings.Where(Matches).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<TreeGridOrgNode>(
            matches.Skip(request.Skip).Take(request.Take).ToArray(), matches.Length));
    }
}
