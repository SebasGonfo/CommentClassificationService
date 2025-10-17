namespace CommentClassificationService.Infrastructure.services;

using CommentClassificationService.Domain.Interfaces;
using CommentClassificationService.Domain.valueobjects;
using Microsoft.Extensions.Logging;
using System.Text.Json;

public class LLMClassificationService : IClassificationService
{
    private readonly ILogger<LLMClassificationService> _logger;

    public LLMClassificationService(ILogger<LLMClassificationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ClassificationResult> ClassifyAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text cannot be empty.", nameof(text));

        _logger.LogInformation("Classifying comment: {CommentText}", text);

        // Simular delay de API
        await Task.Delay(500);

        // SIMULACIÓN: Prompt LLM
        // Clasifica el siguiente comentario de cliente en tres etiquetas de producto 
        // (Technical_Error, Usability_Issue, Pricing_Query) 
        // y asigna un Sentimiento (Positive, Negative, Neutral). 
        // Devuelve el resultado en formato JSON.

        // Simular respuesta JSON desde el LLM
        var mockLLMResponse = SimulateLLMResponse(text);

        // Parsear la respuesta JSON
        var result = ParseLLMResponse(mockLLMResponse);

        _logger.LogInformation("Classification complete. Labels: {Labels}, Sentiment: {Sentiment}",
            string.Join(", ", result.Labels), result.Sentiment);

        return result;
    }

    private string SimulateLLMResponse(string text)
    {
        // Simular diferentes respuestas según palabras clave
        return text.ToLower() switch
        {
            var s when s.Contains("error") || s.Contains("bug") || s.Contains("crash") =>
                """
                {
                  "labels": ["Technical_Error"],
                  "sentiment": "Negative"
                }
                """,

            var s when s.Contains("difícil") || s.Contains("confuso") || s.Contains("complejo") ||
                       s.Contains("difficult") || s.Contains("confusing") || s.Contains("complex") =>
                """
                {
                  "labels": ["Usability_Issue"],
                  "sentiment": "Negative"
                }
                """,

            var s when s.Contains("precio") || s.Contains("caro") || s.Contains("price") || 
                       s.Contains("expensive") || s.Contains("cost") =>
                """
                {
                  "labels": ["Pricing_Query"],
                  "sentiment": "Negative"
                }
                """,

            var s when s.Contains("excelente") || s.Contains("perfecto") || s.Contains("amazing") || 
                       s.Contains("excellent") || s.Contains("perfect") =>
                """
                {
                  "labels": ["Technical_Error"],
                  "sentiment": "Positive"
                }
                """,

            _ =>
                """
                {
                  "labels": ["Usability_Issue"],
                  "sentiment": "Neutral"
                }
                """
        };
    }

    private ClassificationResult ParseLLMResponse(string jsonResponse)
    {
        try
        {
            using (var jsonDoc = JsonDocument.Parse(jsonResponse))
            {
                var root = jsonDoc.RootElement;

                // Extraer labels
                var labelsArray = root.GetProperty("labels");
                var labels = labelsArray.EnumerateArray()
                    .Select(label => label.GetString() ?? string.Empty)
                    .Where(label => !string.IsNullOrEmpty(label))
                    .ToList();

                // Extraer sentiment
                var sentimentString = root.GetProperty("sentiment").GetString() ?? "Neutral";
                var sentiment = Enum.Parse<Sentiment>(sentimentString, ignoreCase: true);

                return ClassificationResult.Create(labels, sentiment);
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to parse LLM response.", ex);
        }
    }
}