// Copyright (c) DocAI. All rights reserved.

using Azure;
using Azure.AI.FormRecognizer.DocumentAnalysis;
using Azure.AI.OpenAI;
using Azure.Search.Documents;
using Azure.Storage.Blobs;
using DocAI.Web.Models;
using DocAI.Web.Services;

namespace DocAI.Web.Extensions;

/// <summary>
/// Extension methods for configuring Azure services in the DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Azure services to the service collection using API key authentication.
    /// </summary>
    public static IServiceCollection AddAzureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure options from appsettings
        services.Configure<AzureOpenAiOptions>(configuration.GetSection(AzureOpenAiOptions.SectionName));
        services.Configure<AzureSearchOptions>(configuration.GetSection(AzureSearchOptions.SectionName));
        services.Configure<AzureStorageOptions>(configuration.GetSection(AzureStorageOptions.SectionName));
        services.Configure<AzureFormRecognizerOptions>(configuration.GetSection(AzureFormRecognizerOptions.SectionName));

        // Register Azure OpenAI client with API key
        services.AddSingleton<AzureOpenAIClient>(sp =>
        {
            var options = configuration.GetSection(AzureOpenAiOptions.SectionName).Get<AzureOpenAiOptions>()
                ?? throw new InvalidOperationException("Azure OpenAI configuration is missing");
            
            return new AzureOpenAIClient(
                new Uri(options.Endpoint),
                new AzureKeyCredential(options.ApiKey));
        });

        // Register Azure Search client with API key
        services.AddSingleton<SearchClient>(sp =>
        {
            var options = configuration.GetSection(AzureSearchOptions.SectionName).Get<AzureSearchOptions>()
                ?? throw new InvalidOperationException("Azure Search configuration is missing");
            
            return new SearchClient(
                new Uri(options.Endpoint),
                options.IndexName,
                new AzureKeyCredential(options.ApiKey));
        });

        // Register Blob Service client with connection string
        services.AddSingleton<BlobServiceClient>(sp =>
        {
            var options = configuration.GetSection(AzureStorageOptions.SectionName).Get<AzureStorageOptions>()
                ?? throw new InvalidOperationException("Azure Storage configuration is missing");
            
            return new BlobServiceClient(options.ConnectionString);
        });

        // Register Blob Container client
        services.AddSingleton<BlobContainerClient>(sp =>
        {
            var blobServiceClient = sp.GetRequiredService<BlobServiceClient>();
            var options = configuration.GetSection(AzureStorageOptions.SectionName).Get<AzureStorageOptions>()
                ?? throw new InvalidOperationException("Azure Storage configuration is missing");
            
            return blobServiceClient.GetBlobContainerClient(options.ContainerName);
        });

        // Register Document Analysis client with API key
        services.AddSingleton<DocumentAnalysisClient>(sp =>
        {
            var options = configuration.GetSection(AzureFormRecognizerOptions.SectionName).Get<AzureFormRecognizerOptions>()
                ?? throw new InvalidOperationException("Azure Form Recognizer configuration is missing");
            
            return new DocumentAnalysisClient(
                new Uri(options.Endpoint),
                new AzureKeyCredential(options.ApiKey));
        });

        // Register application services
        services.AddScoped<ISearchService, AzureSearchService>();
        services.AddScoped<IBlobStorageService, AzureBlobStorageService>();
        services.AddScoped<IDocumentProcessingService, DocumentProcessingService>();
        services.AddScoped<IChatService, ChatService>();

        return services;
    }
}
