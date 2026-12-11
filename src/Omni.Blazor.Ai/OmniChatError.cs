namespace Omni.Blazor.Ai;

/// <summary>Provider failure for application diagnostics. Do not display exception details to end users.</summary>
public sealed record OmniChatError(Exception Exception, DateTimeOffset Timestamp);
