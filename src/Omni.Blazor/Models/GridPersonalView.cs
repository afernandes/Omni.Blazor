namespace Omni.Blazor.Models;

/// <summary>User-owned layout with a stable ID. Scope storage to the authenticated user and grid.</summary>
public sealed record GridPersonalView(Guid Id, string Name, DataGridViewState Layout, bool Favorite = false);
