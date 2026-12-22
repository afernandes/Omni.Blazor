namespace Omni.Blazor.Models;

/// <summary>Rules for one column, evaluated together before combining columns.</summary>
public sealed record TreeGridFilterGroup(FilterLogic Logic, IReadOnlyList<FilterDescriptor> Rules);
