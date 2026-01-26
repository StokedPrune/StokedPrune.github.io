// Copyright (c) DocAI. All rights reserved.

using System.Text;
using Azure;
using Azure.AI.FormRecognizer.DocumentAnalysis;

namespace DocAI.Web.Services;

/// <summary>
/// Service for processing documents and extracting text content.
/// Uses Azure Form Recognizer for PDF text extraction.
/// </summary>
public class DocumentProcessingService : IDocumentProcessingService
{
    private readonly DocumentAnalysisClient _documentAnalysisClient;
    private readonly ILogger<DocumentProcessingService> _logger;

    public DocumentProcessingService(
        DocumentAnalysisClient documentAnalysisClient,
        ILogger<DocumentProcessingService> logger)
    {
        _documentAnalysisClient = documentAnalysisClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> ExtractTextFromPdfAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        try
        {
            var operation = await _documentAnalysisClient.AnalyzeDocumentAsync(
                WaitUntil.Completed,
                "prebuilt-read",
                stream,
                cancellationToken: cancellationToken);

            var result = operation.Value;
            var textBuilder = new StringBuilder();

            foreach (var page in result.Pages)
            {
                foreach (var line in page.Lines)
                {
                    textBuilder.AppendLine(line.Content);
                }
            }

            var extractedText = textBuilder.ToString();
            _logger.LogInformation("Extracted {Length} characters from PDF", extractedText.Length);
            
            return extractedText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from PDF");
            return string.Empty;
        }
    }

    /// <inheritdoc />
    public async Task<string> ReadTextFileAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        try
        {
            using var reader = new StreamReader(stream);
            var content = await reader.ReadToEndAsync(cancellationToken);
            
            _logger.LogInformation("Read {Length} characters from text file", content.Length);
            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading text file");
            return string.Empty;
        }
    }
}
