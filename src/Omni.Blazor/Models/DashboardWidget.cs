namespace Omni.Blazor.Models;

/// <summary>A dashboard tile with a stable key, column span in a twelve-column grid and height in row units.</summary>
public sealed record DashboardWidget(string Id, string Title, int Width = 4, int Height = 1, bool Visible = true);
