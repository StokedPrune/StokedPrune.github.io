# DocAI - Document Intelligence Application

A simplified .NET 8 Blazor Server application for document Q&A powered by Azure OpenAI and Azure AI Search.

## Overview

This application is a proof-of-concept implementation based on the [Azure Search OpenAI Demo (C#)](https://github.com/Azure-Samples/azure-search-openai-demo-csharp) but significantly simplified with the following key differences:

1. **Blazor Server** instead of Blazor WebAssembly
2. **No vision/image services** - focused on text document processing only
3. **Supports PDF and TXT files** for document upload
4. **Simplified authentication** - uses API keys instead of managed identity
5. **All configuration in appsettings.json** - no Key Vault required

## Architecture

The application consists of a single Blazor Server project with the following components:

- **Services/**
  - `ChatService` - Implements RAG (Retrieval-Augmented Generation) pattern
  - `AzureSearchService` - Azure AI Search integration
  - `AzureBlobStorageService` - Document storage and management
  - `DocumentProcessingService` - PDF and TXT text extraction

- **Pages/**
  - `Home` - Landing page with navigation
  - `Chat` - Interactive Q&A interface
  - `Documents` - Document upload and management

## Prerequisites

- .NET 8.0 SDK
- Azure subscription with the following resources:
  - Azure OpenAI Service
  - Azure AI Search
  - Azure Blob Storage
  - Azure Document Intelligence (Form Recognizer)

## Configuration

Update `appsettings.json` with your Azure resource endpoints and API keys:

```json
{
  "AzureOpenAi": {
    "Endpoint": "https://omnisight-openai.openai.azure.com/",
    "ApiKey": "<YOUR-OPENAI-API-KEY>",
    "ChatDeployment": "gpt-5-mini",
    "EmbeddingDeployment": "text-embedding-3-small"
  },
  "AzureSearch": {
    "Endpoint": "https://omnisightsearch.search.windows.net",
    "ApiKey": "<YOUR-SEARCH-API-KEY>",
    "IndexName": "docai-index"
  },
  "AzureStorage": {
    "Endpoint": "https://aedefaultstorageaccount.blob.core.windows.net/",
    "ConnectionString": "<YOUR-STORAGE-CONNECTION-STRING>",
    "ContainerName": "documents"
  },
  "AzureFormRecognizer": {
    "Endpoint": "https://omnisightdocintelligence.cognitiveservices.azure.com/",
    "ApiKey": "<YOUR-FORM-RECOGNIZER-API-KEY>"
  }
}
```

## Running the Application

1. Navigate to the DocAI directory:
   ```bash
   cd DocAI
   ```

2. Build the solution:
   ```bash
   dotnet build
   ```

3. Run the application:
   ```bash
   dotnet run --project src/DocAI.Web
   ```

4. Open your browser to `https://localhost:5001` (or the port shown in the console)

## Features

### Document Upload
- Upload PDF and TXT files
- Files are automatically split and stored in Azure Blob Storage
- Supports drag-and-drop or file browser selection
- 10MB max file size

### Chat with Documents
- Ask questions about uploaded documents
- Uses RAG pattern to retrieve relevant content
- Provides source citations
- Suggests follow-up questions

## Azure AI Search Index Requirements

The application expects an Azure AI Search index with the following fields:
- `id` (string, key)
- `title` (string, searchable)
- `content` (string, searchable)
- `contentVector` (vector, for hybrid search)

With a semantic configuration named "default".

## Dependencies

Key NuGet packages used:
- `Azure.AI.OpenAI` - Azure OpenAI SDK
- `Azure.Search.Documents` - Azure AI Search SDK
- `Azure.Storage.Blobs` - Azure Blob Storage SDK
- `Azure.AI.FormRecognizer` - Azure Document Intelligence SDK
- `Microsoft.SemanticKernel` - Semantic Kernel for LLM orchestration
- `MudBlazor` - UI component library
- `PdfSharpCore` - PDF processing

## License

This project is provided as a proof-of-concept for educational purposes.
