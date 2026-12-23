using System.Globalization;
using Omni.Blazor.Models;

namespace GridBrowser;

// One row shared only by the circuits in this disposable benchmark process.
internal sealed class SessionStock
{
    private readonly Lock _gate = new();
    private int _quantity = 10;
    private int _revision;
    private Guid _lastId;

    internal (int Quantity, int Revision) Read()
    {
        lock (_gate) return (_quantity, _revision);
    }

    internal GridBatchResult Write(GridBatchCommit<int> request)
    {
        var change = request.Cells.Single();
        lock (_gate)
        {
            if (_lastId == request.OperationId) return new(GridBatchStatus.Committed);
            if (!Equals(request.Versions[change.Row], _revision))
                return new(GridBatchStatus.Conflict, Issues:
                    [new(change.Row, change.Column, "Conflito", _quantity.ToString(CultureInfo.InvariantCulture), _revision)]);
            _quantity = int.Parse(change.Text, CultureInfo.InvariantCulture);
            _revision++;
            _lastId = request.OperationId;
            return new(GridBatchStatus.Committed);
        }
    }

    internal bool Confirm(Guid id)
    {
        lock (_gate) return _lastId == id;
    }
}
