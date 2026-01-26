// Copyright (c) DocAI. All rights reserved.

using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using DocAI.Web.Models;

namespace DocAI.Web.Services;

/// <summary>
/// Azure Search service implementation for document querying.
/// </summary>
public class AzureSearchService : ISearchService
{
    private readonly SearchClient _searchClient;
    private readonly ILogger<AzureSearchService> _logger;

    public AzureSearchService(SearchClient searchClient, ILogger<AzureSearchService> logger)
    {
        _searchClient = searchClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SearchResultDocument[]> QueryDocumentsAsync(
        string? query,
        float[]? embeddings,
        RequestOverrides? overrides,
        CancellationToken cancellationToken = default)
    {
        var top = overrides?.Top ?? 3;
        var retrievalMode = overrides?.RetrievalMode ?? RetrievalMode.Hybrid;

        try
        {
            var searchOptions = new SearchOptions
            {
                Size = top,
                QueryType = SearchQueryType.Semantic,
                SemanticSearch = new SemanticSearchOptions
                {
                    SemanticConfigurationName = "default",
                    QueryCaption = new QueryCaption(QueryCaptionType.Extractive),
                    QueryAnswer = new QueryAnswer(QueryAnswerType.Extractive)
                }
            };

            // Add vector search if embeddings are provided
            if (embeddings is not null && retrievalMode != RetrievalMode.Text)
            {
                searchOptions.VectorSearch = new VectorSearchOptions
                {
                    Queries =
                    {
                        new VectorizedQuery(embeddings)
                        {
                            KNearestNeighborsCount = top,
                            Fields = { "contentVector" }
                        }
                    }
                };
            }

            // Use text search query if provided
            var searchText = retrievalMode != RetrievalMode.Vector ? query : null;

            var response = await _searchClient.SearchAsync<SearchDocument>(
                searchText,
                searchOptions,
                cancellationToken);

            var results = new List<SearchResultDocument>();
            await foreach (var result in response.Value.GetResultsAsync())
            {
                var doc = result.Document;
                var id = doc.TryGetValue("id", out var idValue) ? idValue?.ToString() ?? "" : "";
                var title = doc.TryGetValue("title", out var titleValue) ? titleValue?.ToString() ?? "" : "";
                var content = doc.TryGetValue("content", out var contentValue) ? contentValue?.ToString() ?? "" : "";
                var score = (float)(result.Score ?? 0);

                results.Add(new SearchResultDocument(id, title, content, score));
            }

            _logger.LogInformation("Search returned {Count} results for query: {Query}", results.Count, query);
            return results.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying documents from Azure Search");
            return Array.Empty<SearchResultDocument>();
        }
    }
}
