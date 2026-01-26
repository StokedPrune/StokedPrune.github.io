// Copyright (c) DocAI. All rights reserved.

namespace DocAI.Web.Models;

/// <summary>
/// Configuration options for Azure OpenAI service.
/// </summary>
public class AzureOpenAiOptions
{
    public const string SectionName = "AzureOpenAi";
    
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ChatDeployment { get; set; } = string.Empty;
    public string EmbeddingDeployment { get; set; } = string.Empty;
}

/// <summary>
/// Configuration options for Azure Search service.
/// </summary>
public class AzureSearchOptions
{
    public const string SectionName = "AzureSearch";
    
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string IndexName { get; set; } = string.Empty;
}

/// <summary>
/// Configuration options for Azure Storage account.
/// </summary>
public class AzureStorageOptions
{
    public const string SectionName = "AzureStorage";
    
    public string Endpoint { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
}

/// <summary>
/// Configuration options for Azure Form Recognizer (Document Intelligence).
/// </summary>
public class AzureFormRecognizerOptions
{
    public const string SectionName = "AzureFormRecognizer";
    
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
}
