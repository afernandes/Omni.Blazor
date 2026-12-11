using Microsoft.Extensions.AI;

namespace Omni.Blazor.Ai;

/// <summary>
/// Configuration for an <see cref="OmniChatClient"/> conversation.
/// </summary>
public sealed class OmniChatOptions
{
    /// <summary>Optional system / instruction prompt prepended to every request.</summary>
    public string? SystemPrompt { get; set; }

    /// <summary>
    /// Cap on the number of prior turns sent to the model (sliding window). Null = send
    /// the whole conversation. The system prompt is always sent on top of this.
    /// </summary>
    public int? MaxHistory { get; set; }

    /// <summary>Maximum retained turns, including the active pair. Default 200; minimum 2.</summary>
    public int MaxRetainedTurns { get; set; } = 200;

    /// <summary>Maximum accepted user-message length in UTF-16 characters. Default 32,000.</summary>
    public int MaxInputCharacters { get; set; } = 32_000;

    /// <summary>Maximum streamed response length in UTF-16 characters. Default 128,000.</summary>
    public int MaxResponseCharacters { get; set; } = 128_000;

    /// <summary>
    /// Message shown in the assistant bubble when a request fails before any token
    /// arrives. Null uses a generic message without provider exception details.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Inference options forwarded to <see cref="IChatClient"/> — model id, temperature,
    /// max output tokens, tools, etc. (the standard Microsoft.Extensions.AI surface).
    /// </summary>
    public ChatOptions? ChatOptions { get; set; }
}
