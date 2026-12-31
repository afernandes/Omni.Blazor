namespace Forneria.Demo.Pages.Pages.Showcase.Navigation;

public partial class TabsPage
{
    private readonly List<int> _orders = [101, 102, 103];
    private int _nextOrder = 104;
    private int _index;

    private void AddTab()
    {
        _orders.Add(_nextOrder++);
        _index = _orders.Count - 1;
    }

    private void CloseTab()
    {
        if (_orders.Count <= 1) return;
        _orders.RemoveAt(_index);
        _index = Math.Min(_index, _orders.Count - 1);
    }

    private string? _quote;
    private string? _saved;
    private string? _status;

    private Task<bool> ConfirmCloseAsync(Omni.Blazor.Components.OmniTabItem tab, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var allowed = tab.Title != "Orçamento" || _saved == _quote;
        _status = allowed ? null : "Salve a observação antes de fechar.";
        StateHasChanged();
        return Task.FromResult(allowed);
    }

    private void SaveQuote()
    {
        _saved = _quote;
        _status = "Observação salva nesta sessão.";
    }
}
