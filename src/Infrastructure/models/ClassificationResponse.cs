namespace CommentClassificationService.Infrastructure.models;

using System.Text.Json.Serialization;

public class LLMClassificationResponse
{
    [JsonPropertyName("labels")]
    public List<string> Labels { get; set; } = new();

    [JsonPropertyName("sentiment")]
    public string Sentiment { get; set; } = string.Empty;
}