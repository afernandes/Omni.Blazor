namespace Omni.Blazor.Models;

/// <summary>Document metadata returned by the application's authorized provider. URL access remains the backend's responsibility.</summary>
public sealed record DocumentSource(string Name, DocumentKind Kind, string? Url = null, string? Text = null);
