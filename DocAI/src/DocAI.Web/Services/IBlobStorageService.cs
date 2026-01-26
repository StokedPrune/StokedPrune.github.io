// Copyright (c) DocAI. All rights reserved.

using DocAI.Web.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace DocAI.Web.Services;

/// <summary>
/// Service interface for blob storage operations.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>
    /// Uploads files to blob storage.
    /// </summary>
    Task<UploadDocumentsResponse> UploadFilesAsync(IReadOnlyList<IBrowserFile> files, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets all documents from blob storage.
    /// </summary>
    IAsyncEnumerable<DocumentResponse> GetDocumentsAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Deletes a document from blob storage.
    /// </summary>
    Task<bool> DeleteDocumentAsync(string fileName, CancellationToken cancellationToken = default);
}
