// Copyright (c) DocAI. All rights reserved.

using DocAI.Web.Models;

namespace DocAI.Web.Services;

/// <summary>
/// Service interface for chat operations using RAG pattern.
/// </summary>
public interface IChatService
{
    /// <summary>
    /// Processes a chat request using the Read-Retrieve-Read pattern.
    /// </summary>
    Task<ChatAppResponseOrError> ChatAsync(
        ChatMessage[] history,
        RequestOverrides? overrides,
        CancellationToken cancellationToken = default);
}
