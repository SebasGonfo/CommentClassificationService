namespace CommentClassificationService.Infrastructure.services;
using CommentClassificationService.Domain.Interfaces;
using CommentClassificationService.Domain.valueobjects;
using CommentClassificationService.Infrastructure.configurations;
using CommentClassificationService.Infrastructure.models;
using Microsoft.Extensions.Logging; 
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

public class OllamaClassificationService : IClassificationService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;
    private readonly ILogger<OllamaClassificationService> _logger;

    public OllamaClassificationService(
        HttpClient httpClient,
        IOptions<OllamaSettings> settings,
        ILogger<OllamaClassificationService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ClassificationResult> ClassifyAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text cannot be empty.", nameof(text));

        _logger.LogInformation("Classifying comment with Ollama model: {Model}", _settings.Model);

        try
        {
            // Construir el prompt
            var prompt = BuildClassificationPrompt(text);

            // Crear request para Ollama
            var request = new OllamaRequest
            {
                Model = _settings.Model,
                Prompt = prompt,
                Stream = false,
                Options = new OllamaOptions
                {
                    Temperature = _settings.Temperature,
                    NumPredict = _settings.MaxTokens
                }
            };

            // Llamar a Ollama API
            var response = await _httpClient.PostAsJsonAsync("/api/generate", request);
            response.EnsureSuccessStatusCode();

            var ollamaResponse = await response.Content.ReadFromJsonAsync<OllamaResponse>();
            
            if (ollamaResponse == null || string.IsNullOrWhiteSpace(ollamaResponse.Response))
            {
                throw new InvalidOperationException("Empty response from Ollama");
            }

            _logger.LogDebug("Ollama raw response: {Response}", ollamaResponse.Response);

            // Parsear la respuesta JSON del LLM
            var classificationResult = ParseLLMResponse(ollamaResponse.Response);

            _logger.LogInformation("Classification complete. Labels: {Labels}, Sentiment: {Sentiment}",
                string.Join(", ", classificationResult.Labels), classificationResult.Sentiment);

            return classificationResult;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error calling Ollama API");
            throw new InvalidOperationException("Failed to communicate with Ollama service", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Ollama response");
            throw new InvalidOperationException("Failed to parse LLM response", ex);
        }
    }

    private string BuildClassificationPrompt(string text)
    {
        return $@"You are a customer comment classifier for an e-commerce platform.

Classify the following customer comment into ONE OR MORE of these categories:
- Technical_Error: bugs, crashes, system errors
- Usability_Issue: confusing UX, difficult to use
- Pricing_Query: questions or complaints about price

Also determine the sentiment: Positive, Negative, or Neutral.

Respond ONLY with valid JSON in this exact format:
{{
  ""labels"": [""category1"", ""category2""],
  ""sentiment"": ""Positive|Negative|Neutral""
}}

Customer comment: ""{text}""

JSON Response:";
    }

    private ClassificationResult ParseLLMResponse(string jsonResponse)
    {
        try
        {
            // Extraer JSON del response (por si el LLM agrega texto extra)
            var jsonMatch = Regex.Match(jsonResponse, @"\{.*\}", RegexOptions.Singleline);
            if (!jsonMatch.Success)
            {
                throw new JsonException("No valid JSON found in response");
            }

            var cleanJson = jsonMatch.Value;
            var llmResponse = JsonSerializer.Deserialize<LLMClassificationResponse>(cleanJson);

            if (llmResponse == null || llmResponse.Labels.Count == 0)
            {
                throw new JsonException("Invalid classification response structure");
            }

            // Validar y normalizar labels
            var validLabels = new[] { "Technical_Error", "Usability_Issue", "Pricing_Query" };
            var normalizedLabels = llmResponse.Labels
                .Select(l => l.Replace(" ", "_"))
                .Where(l => validLabels.Contains(l, StringComparer.OrdinalIgnoreCase))
                .Distinct()
                .ToList();

            if (normalizedLabels.Count == 0)
            {
                _logger.LogWarning("No valid labels found, using default");
                normalizedLabels.Add("Usability_Issue");
            }

            // Parsear sentiment
            var sentiment = Enum.TryParse<Sentiment>(llmResponse.Sentiment, ignoreCase: true, out var parsedSentiment)
                ? parsedSentiment
                : Sentiment.Neutral;

            return ClassificationResult.Create(normalizedLabels, sentiment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing LLM response: {Response}", jsonResponse);
            throw new InvalidOperationException("Failed to parse LLM classification", ex);
        }
    }
}