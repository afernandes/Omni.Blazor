using Microsoft.EntityFrameworkCore;

namespace Omni.Blazor.Tests.Components.Data;

internal sealed class GridStockContext(string connection) : DbContext
{
    internal DbSet<GridStock> Stock => Set<GridStock>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite(connection);

    protected override void OnModelCreating(ModelBuilder builder)
        => builder.Entity<GridStock>().Property(row => row.Version).IsConcurrencyToken();
}
