// Copyright (c) DocAI. All rights reserved.

using System.Text.Json;
using Azure;
using Azure.AI.OpenAI;
using DocAI.Web.Models;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using Microsoft.SemanticKernel.Embeddings;

namespace DocAI.Web.Services;

// Note: These experimental API warnings are suppressed because the Semantic Kernel
// embedding and related APIs are still in preview. These APIs may change in future
// versions of Semantic Kernel. Monitor SK releases for stable API availability.
#pragma warning disable SKEXP0010 // Experimental API - AzureOpenAI connector
#pragma warning disable SKEXP0001 // Experimental API - Text embedding generation

/// <summary>
/// Chat service implementing the Read-Retrieve-Read pattern for RAG-based Q&A.
/// </summary>
public class ChatService : IChatService
{
    private readonly ISearchService _searchService;
    private readonly Kernel _kernel;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        ISearchService searchService,
        AzureOpenAIClient openAIClient,
        IOptions<AzureOpenAiOptions> options,
        ILogger<ChatService> logger)
    {
        _searchService = searchService;
        _logger = logger;

        var config = options.Value;
        
        // Build Semantic Kernel with Azure OpenAI services
        var kernelBuilder = Kernel.CreateBuilder()
            .AddAzureOpenAIChatCompletion(
                deploymentName: config.ChatDeployment,
                endpoint: config.Endpoint,
                apiKey: config.ApiKey)
            .AddAzureOpenAITextEmbeddingGeneration(
                deploymentName: config.EmbeddingDeployment,
                endpoint: config.Endpoint,
                apiKey: config.ApiKey);

        _kernel = kernelBuilder.Build();
    }

    /// <inheritdoc />
    public async Task<ChatAppResponseOrError> ChatAsync(
        ChatMessage[] history,
        RequestOverrides? overrides,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var chat = _kernel.GetRequiredService<IChatCompletionService>();
            var embedding = _kernel.GetRequiredService<ITextEmbeddingGenerationService>();

            // Get the user's question
            var question = history.LastOrDefault(m => m.IsUser)?.Content
                ?? throw new InvalidOperationException("No user question found");

            // Step 1: Generate embeddings for vector search if needed
            float[]? embeddings = null;
            if (overrides?.RetrievalMode != RetrievalMode.Text)
            {
                var embeddingResult = await embedding.GenerateEmbeddingAsync(question, cancellationToken: cancellationToken);
                embeddings = embeddingResult.ToArray();
            }

            // Step 2: Generate search query using LLM if needed
            string? searchQuery = null;
            if (overrides?.RetrievalMode != RetrievalMode.Vector)
            {
                searchQuery = await GenerateSearchQueryAsync(chat, question, cancellationToken);
            }

            // Step 3: Search for relevant documents
            var documents = await _searchService.QueryDocumentsAsync(
                searchQuery ?? question,
                embeddings,
                overrides,
                cancellationToken);

            // Build context from retrieved documents
            var documentContents = documents.Length == 0
                ? "No relevant documents found."
                : string.Join("\r\n", documents.Select(d => $"{d.Title}: {d.Content}"));

            // Step 4: Generate answer using context and conversation history
            var (answer, thoughts) = await GenerateAnswerAsync(
                chat,
                history,
                documentContents,
                overrides,
                cancellationToken);

            // Step 5: Generate follow-up questions if requested
            string[]? followupQuestions = null;
            if (overrides?.SuggestFollowupQuestions == true)
            {
                followupQuestions = await GenerateFollowupQuestionsAsync(chat, answer, cancellationToken);
                
                // Append follow-up questions to answer
                foreach (var followup in followupQuestions)
                {
                    answer += $" <<{followup}>>";
                }
            }

            // Build response
            var responseMessage = new ResponseMessage("assistant", answer);
            var context = new ResponseContext(
                DataPointsContent: documents.Select(d => new SupportingContentRecord(d.Title, d.Content)).ToArray(),
                FollowupQuestions: followupQuestions ?? Array.Empty<string>(),
                Thoughts: thoughts);

            var choice = new ResponseChoice(
                Index: 0,
                Message: responseMessage,
                Context: context);

            return new ChatAppResponseOrError([choice]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request");
            return new ChatAppResponseOrError([])
            {
                Error = $"Error processing your request: {ex.Message}"
            };
        }
    }

    private async Task<string> GenerateSearchQueryAsync(
        IChatCompletionService chat,
        string question,
        CancellationToken cancellationToken)
    {
        var queryChat = new ChatHistory("""
            You are a helpful AI assistant. Generate a search query for the following question.
            Make your response simple and precise. Return only the search query, no other text.
            """);

        queryChat.AddUserMessage(question);
        
        var result = await chat.GetChatMessageContentAsync(queryChat, cancellationToken: cancellationToken);
        return result.Content ?? question;
    }

    private async Task<(string answer, string thoughts)> GenerateAnswerAsync(
        IChatCompletionService chat,
        ChatMessage[] history,
        string documentContents,
        RequestOverrides? overrides,
        CancellationToken cancellationToken)
    {
        var answerChat = new ChatHistory(
            "You are a helpful AI assistant that answers questions based on the provided documents. Be concise and accurate.");

        // Add conversation history
        foreach (var message in history)
        {
            if (message.IsUser)
            {
                answerChat.AddUserMessage(message.Content);
            }
            else
            {
                answerChat.AddAssistantMessage(message.Content);
            }
        }

        // Add context and instructions
        var prompt = $$"""
            ## Source Documents ##
            {{documentContents}}
            ## End Documents ##

            Answer the question based on the source documents above.
            Your response must be a JSON object with the following format:
            {
                "answer": "Your answer here. Add source references like [document.pdf] when citing. If no relevant information is found, say 'I don't have enough information to answer that question.'",
                "thoughts": "Brief explanation of your reasoning and which sources you used."
            }
            
            Return only the JSON object, no markdown code blocks.
            """;

        answerChat.AddUserMessage(prompt);

        var settings = new AzureOpenAIPromptExecutionSettings
        {
            MaxTokens = 1024,
            Temperature = overrides?.Temperature ?? 0.7
        };

        var result = await chat.GetChatMessageContentAsync(
            answerChat,
            settings,
            cancellationToken: cancellationToken);

        var responseJson = result.Content ?? throw new InvalidOperationException("No response from AI");
        
        try
        {
            var responseObject = JsonSerializer.Deserialize<JsonElement>(responseJson);
            var answer = responseObject.GetProperty("answer").GetString() ?? "I couldn't generate an answer.";
            var thoughts = responseObject.GetProperty("thoughts").GetString() ?? "";
            return (answer, thoughts);
        }
        catch (JsonException ex)
        {
            // If JSON parsing fails, log the error and return the raw response
            _logger.LogWarning(ex, "Failed to parse structured response. Raw content: {Content}", 
                responseJson.Length > 500 ? responseJson[..500] + "..." : responseJson);
            return (responseJson, $"Response parsing failed: {ex.Message}");
        }
    }

    private async Task<string[]> GenerateFollowupQuestionsAsync(
        IChatCompletionService chat,
        string answer,
        CancellationToken cancellationToken)
    {
        var followupChat = new ChatHistory("You are a helpful AI assistant.");
        followupChat.AddUserMessage($"""
            Based on this answer, generate 3 relevant follow-up questions:
            
            Answer: {answer}
            
            Return the questions as a JSON array of strings. No markdown, just the JSON array.
            Example: ["Question 1?", "Question 2?", "Question 3?"]
            """);

        var result = await chat.GetChatMessageContentAsync(followupChat, cancellationToken: cancellationToken);
        var json = result.Content ?? "[]";

        try
        {
            var questions = JsonSerializer.Deserialize<string[]>(json);
            return questions ?? Array.Empty<string>();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}
