// Copyright (c) DocAI. All rights reserved.

using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using DocAI.Web.Models;
using Microsoft.AspNetCore.Components.Forms;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace DocAI.Web.Services;

/// <summary>
/// Azure Blob Storage service for document upload and management.
/// Supports PDF and TXT file uploads.
/// </summary>
public class AzureBlobStorageService : IBlobStorageService
{
    private readonly BlobContainerClient _containerClient;
    private readonly IDocumentProcessingService _documentProcessor;
    private readonly ILogger<AzureBlobStorageService> _logger;
    private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

    public AzureBlobStorageService(
        BlobContainerClient containerClient,
        IDocumentProcessingService documentProcessor,
        ILogger<AzureBlobStorageService> logger)
    {
        _containerClient = containerClient;
        _documentProcessor = documentProcessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<UploadDocumentsResponse> UploadFilesAsync(
        IReadOnlyList<IBrowserFile> files,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Ensure container exists
            await _containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var uploadedFiles = new List<string>();

            foreach (var file in files)
            {
                var extension = Path.GetExtension(file.Name).ToLowerInvariant();
                
                // Only allow PDF and TXT files
                if (extension is not ".pdf" and not ".txt")
                {
                    _logger.LogWarning("Skipping unsupported file type: {FileName}", file.Name);
                    continue;
                }

                await using var stream = file.OpenReadStream(MaxFileSize);
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream, cancellationToken);
                memoryStream.Position = 0;

                if (extension == ".pdf")
                {
                    // Split PDF into pages and upload each page
                    var pageFiles = await UploadPdfPagesAsync(file.Name, memoryStream, cancellationToken);
                    uploadedFiles.AddRange(pageFiles);
                }
                else if (extension == ".txt")
                {
                    // Upload text file directly
                    var uploaded = await UploadTextFileAsync(file.Name, memoryStream, cancellationToken);
                    if (uploaded)
                    {
                        uploadedFiles.Add(file.Name);
                    }
                }
            }

            if (uploadedFiles.Count == 0)
            {
                return UploadDocumentsResponse.FromError(
                    "No files were uploaded. Only PDF and TXT files are supported, and files may already exist.");
            }

            _logger.LogInformation("Successfully uploaded {Count} files", uploadedFiles.Count);
            return new UploadDocumentsResponse(uploadedFiles.ToArray());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading files to blob storage");
            return UploadDocumentsResponse.FromError($"Error uploading files: {ex.Message}");
        }
    }

    private async Task<List<string>> UploadPdfPagesAsync(
        string fileName,
        MemoryStream stream,
        CancellationToken cancellationToken)
    {
        var uploadedPages = new List<string>();

        try
        {
            using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            
            for (int i = 0; i < document.PageCount; i++)
            {
                var pageName = $"{Path.GetFileNameWithoutExtension(fileName)}-{i}.pdf";
                var blobClient = _containerClient.GetBlobClient(pageName);

                if (await blobClient.ExistsAsync(cancellationToken))
                {
                    _logger.LogInformation("Blob already exists: {BlobName}", pageName);
                    continue;
                }

                var tempFileName = Path.GetTempFileName();
                try
                {
                    using var pageDocument = new PdfDocument();
                    pageDocument.AddPage(document.Pages[i]);
                    pageDocument.Save(tempFileName);

                    await using var pageStream = File.OpenRead(tempFileName);
                    await blobClient.UploadAsync(
                        pageStream,
                        new BlobHttpHeaders { ContentType = "application/pdf" },
                        metadata: new Dictionary<string, string>
                        {
                            { nameof(DocumentProcessingStatus), DocumentProcessingStatus.NotProcessed.ToString() }
                        },
                        cancellationToken: cancellationToken);

                    uploadedPages.Add(pageName);
                    _logger.LogInformation("Uploaded PDF page: {PageName}", pageName);
                }
                finally
                {
                    if (File.Exists(tempFileName))
                    {
                        File.Delete(tempFileName);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PDF file: {FileName}", fileName);
        }

        return uploadedPages;
    }

    private async Task<bool> UploadTextFileAsync(
        string fileName,
        MemoryStream stream,
        CancellationToken cancellationToken)
    {
        try
        {
            var blobClient = _containerClient.GetBlobClient(fileName);

            if (await blobClient.ExistsAsync(cancellationToken))
            {
                _logger.LogInformation("Blob already exists: {FileName}", fileName);
                return false;
            }

            stream.Position = 0;
            await blobClient.UploadAsync(
                stream,
                new BlobHttpHeaders { ContentType = "text/plain" },
                metadata: new Dictionary<string, string>
                {
                    { nameof(DocumentProcessingStatus), DocumentProcessingStatus.NotProcessed.ToString() }
                },
                cancellationToken: cancellationToken);

            _logger.LogInformation("Uploaded text file: {FileName}", fileName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading text file: {FileName}", fileName);
            return false;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<DocumentResponse> GetDocumentsAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var blob in _containerClient.GetBlobsAsync(
            traits: BlobTraits.Metadata,
            cancellationToken: cancellationToken))
        {
            if (blob is { Deleted: false })
            {
                var props = blob.Properties;
                var builder = new UriBuilder(_containerClient.Uri);
                builder.Path += $"/{blob.Name}";

                var status = DocumentProcessingStatus.NotProcessed;
                if (blob.Metadata.TryGetValue(nameof(DocumentProcessingStatus), out var statusValue) &&
                    Enum.TryParse<DocumentProcessingStatus>(statusValue, out var parsedStatus))
                {
                    status = parsedStatus;
                }

                yield return new DocumentResponse(
                    blob.Name,
                    props.ContentType,
                    props.ContentLength ?? 0,
                    props.LastModified,
                    builder.Uri,
                    status);
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteDocumentAsync(string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var blobClient = _containerClient.GetBlobClient(fileName);
            var response = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
            
            _logger.LogInformation("Deleted document: {FileName}, Success: {Success}", fileName, response.Value);
            return response.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document: {FileName}", fileName);
            return false;
        }
    }
}
