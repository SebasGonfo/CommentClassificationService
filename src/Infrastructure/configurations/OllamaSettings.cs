namespace CommentClassificationService.Infrastructure.configurations;

public class OllamaSettings
{
    public const string SectionName = "Ollama";
    
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2:3b";
    public double Temperature { get; set; } = 0.1;
    public int MaxTokens { get; set; } = 500;
}