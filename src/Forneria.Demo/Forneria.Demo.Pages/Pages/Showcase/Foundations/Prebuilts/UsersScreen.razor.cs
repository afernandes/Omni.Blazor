namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class UsersScreen
{
    private readonly string[] _people = ["Ana Costa", "Bia Oliveira", "Caio Lima"];
    private readonly HashSet<string> _admins = ["Ana Costa"];
    private readonly HashSet<string> _blocked = [];
    private string _filter = "";

    private IEnumerable<string> Visible => _people.Where(name =>
        name.Contains(_filter.Trim(), StringComparison.OrdinalIgnoreCase));

    private bool LastAdmin(string name) => _admins.Count == 1 && _admins.Contains(name);

    private void ToggleRole(string name)
    {
        if (LastAdmin(name) || _blocked.Contains(name)) return;
        if (!_admins.Add(name)) _admins.Remove(name);
    }

    private void ToggleAccess(string name)
    {
        if (LastAdmin(name)) return;
        if (!_blocked.Add(name)) _blocked.Remove(name);
        _admins.Remove(name);
    }
}
