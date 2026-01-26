// Copyright (c) DocAI. All rights reserved.

namespace DocAI.Web.Models;

/// <summary>
/// Represents a document response from the document list API.
/// </summary>
public record DocumentResponse(
    string Name,
    string? ContentType,
    long Size,
    DateTimeOffset? LastModified,
    Uri Url,
    DocumentProcessingStatus Status);

/// <summary>
/// Status of document processing in the pipeline.
/// </summary>
public enum DocumentProcessingStatus
{
    NotProcessed,
    Processing,
    Processed,
    Failed
}

/// <summary>
/// Response from document upload API.
/// </summary>
public record UploadDocumentsResponse(string[] UploadedFiles)
{
    public string? Error { get; init; }
    public bool IsSuccessful => Error is null;

    public static UploadDocumentsResponse FromError(string error) =>
        new([]) { Error = error };
}

/// <summary>
/// Represents a search result document from Azure Search.
/// </summary>
public record SearchResultDocument(string Id, string Title, string Content, float Score);
