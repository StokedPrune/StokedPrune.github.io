// Copyright (c) DocAI. All rights reserved.

namespace DocAI.Web.Models;

/// <summary>
/// Represents a chat message with role and content.
/// </summary>
public record ChatMessage(string Role, string Content)
{
    public bool IsUser => Role.Equals("user", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Represents a chat request with message history and optional overrides.
/// </summary>
public record ChatRequest(ChatMessage[] History, RequestOverrides? Overrides = null);

/// <summary>
/// Request overrides for fine-tuning the chat behavior.
/// </summary>
public record RequestOverrides
{
    public int? Top { get; init; } = 3;
    public double? Temperature { get; init; } = 0.7;
    public bool? SemanticRanker { get; init; } = false;
    public bool? SemanticCaptions { get; init; } = false;
    public bool? SuggestFollowupQuestions { get; init; } = true;
    public RetrievalMode? RetrievalMode { get; init; } = Models.RetrievalMode.Hybrid;
    public string? ExcludeCategory { get; init; }
}

/// <summary>
/// Defines the retrieval mode for document search.
/// </summary>
public enum RetrievalMode
{
    Text,
    Vector,
    Hybrid
}

/// <summary>
/// Represents a simple prompt request.
/// </summary>
public record PromptRequest(string Prompt);

/// <summary>
/// Response from the chat API.
/// </summary>
public record ChatAppResponse(ResponseChoice[] Choices);

/// <summary>
/// Response or error from the chat API.
/// </summary>
public record ChatAppResponseOrError : ChatAppResponse
{
    public ChatAppResponseOrError(ResponseChoice[] choices) : base(choices) { }
    public string? Error { get; init; }
}

/// <summary>
/// Represents a single response choice.
/// </summary>
public record ResponseChoice(
    int Index,
    ResponseMessage Message,
    ResponseContext Context,
    string? CitationBaseUrl = null);

/// <summary>
/// Represents the response message content.
/// </summary>
public record ResponseMessage(string Role, string Content);

/// <summary>
/// Context information for a response including supporting content.
/// </summary>
public record ResponseContext(
    SupportingContentRecord[] DataPointsContent,
    string[] FollowupQuestions,
    string? Thoughts = null);

/// <summary>
/// Record representing a supporting content record.
/// </summary>
public record SupportingContentRecord(string Title, string Content);

/// <summary>
/// Streaming chat chunk response.
/// </summary>
public record ChatChunkResponse(int Length, string Text);
