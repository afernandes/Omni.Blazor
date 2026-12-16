using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.PdvFeature.Components;

public partial class PdvCustomerHead
{
    private Customer? _picked;

    protected override void OnInitialized() => Order.OnChange += StateHasChanged;
    public void Dispose() => Order.OnChange -= StateHasChanged;

    private void Clear() => Order.SetCustomer(null);

    private void OnPicked()
    {
        if (_picked is not null)
        {
            Order.SetCustomer(_picked);
            _picked = null;
        }
    }

    private ValueTask<OmniItemsPage<Customer>> LoadCustomers(
        OmniItemsRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = request.Search;
        IEnumerable<Customer> results;
        if (string.IsNullOrWhiteSpace(query))
        {
            results = PdvMockData.Customers;
        }
        else
        {
            var digits = new string(query.Where(char.IsDigit).ToArray());
            results = digits.Length >= 3
                ? PdvMockData.Customers.Where(c =>
                    new string(c.Phone.Where(char.IsDigit).ToArray()).Contains(digits))
                : PdvMockData.Customers.Where(c =>
                    c.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
        }
        var materialized = results.ToList();
        return ValueTask.FromResult(new OmniItemsPage<Customer>(
            materialized.Skip(request.Skip).Take(request.Take).ToList(),
            materialized.Count));
    }

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                          .Take(2).Select(w => w[0]));
}
