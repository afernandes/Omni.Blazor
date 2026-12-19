using Omni.Blazor.Models;
using Slot = Omni.Blazor.Models.DataGridFormRecovery<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class IsolationTrial
{
    internal static void Run()
    {
        var tenant = Guid.NewGuid();
        var other = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var operation = Guid.NewGuid();
        try
        {
            using var source = new TrialDatabase(tenant, owner);
            using var peer = new TrialDatabase(tenant, Guid.NewGuid());
            using var external = new TrialDatabase(other, owner);
            var row = new RecoveryRow { Id = 1, Name = "Private", Version = 1 };
            source.Checkpoint(new(DataGridFormOperation.Edit, 1, row, operation, DateTimeOffset.UtcNow));
            if (!source.Save(new(operation, DataGridFormOperation.Edit, 1, row)).Applied || source.Restore(null))
                throw new InvalidOperationException("Unexpected write or implicit recovery.");

            foreach (var unrelated in new[] { peer, external })
            {
                if (unrelated.Receipt(operation) is not null || unrelated.Restore(NewSlot()))
                    throw new InvalidOperationException("A checkpoint or receipt escaped its owner.");
            }

            using var reopened = new TrialDatabase(tenant, owner);
            var slot = NewSlot();
            if (!reopened.Restore(slot) || slot.PendingId != operation ||
                reopened.Receipt(operation)?.Name != row.Name || external.Current().Version != 1)
                throw new InvalidOperationException("Missing authorized state or cross-tenant write.");

            var ownRow = new RecoveryRow { Id = 1, Name = "Other", Version = 1 };
            if (!external.Save(new(operation, DataGridFormOperation.Edit, 1, ownRow)).Applied ||
                external.Receipt(operation)?.Name != ownRow.Name || source.Receipt(operation)?.Name != row.Name)
                throw new InvalidOperationException("Receipt collision between tenants.");

            peer.Checkpoint(new(DataGridFormOperation.Edit, 1, ownRow, null, DateTimeOffset.UtcNow));
            source.Checkpoint(null);
            if (source.Restore(NewSlot()) || !peer.Restore(NewSlot()))
                throw new InvalidOperationException("Clearing a checkpoint affected another user.");
            Console.WriteLine("Isolation: optional recovery, two users, two tenants, independent receipts.");
        }
        finally
        {
            File.Delete(TrialDatabase.Location(tenant));
            File.Delete(TrialDatabase.Location(other));
        }
    }

    private static Slot NewSlot() => new(row => row.Copy(), TimeSpan.FromMinutes(5));
}
