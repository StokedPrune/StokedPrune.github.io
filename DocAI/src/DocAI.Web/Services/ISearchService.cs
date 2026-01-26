// Copyright (c) DocAI. All rights reserved.

using DocAI.Web.Models;

namespace DocAI.Web.Services;

/// <summary>
/// Service interface for Azure Search operations.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Queries documents from Azure Search using text and/or vector search.
    /// </summary>
    Task<SearchResultDocument[]> QueryDocumentsAsync(
        string? query,
        float[]? embeddings,
        RequestOverrides? overrides,
        CancellationToken cancellationToken = default);
}
