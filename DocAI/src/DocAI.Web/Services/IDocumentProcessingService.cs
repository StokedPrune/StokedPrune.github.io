// Copyright (c) DocAI. All rights reserved.

namespace DocAI.Web.Services;

/// <summary>
/// Service interface for document processing and text extraction.
/// </summary>
public interface IDocumentProcessingService
{
    /// <summary>
    /// Extracts text from a PDF document using Azure Form Recognizer.
    /// </summary>
    Task<string> ExtractTextFromPdfAsync(Stream stream, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Reads text from a text file stream.
    /// </summary>
    Task<string> ReadTextFileAsync(Stream stream, CancellationToken cancellationToken = default);
}
