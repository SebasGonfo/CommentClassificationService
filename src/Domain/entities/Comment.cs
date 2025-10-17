using CommentClassificationService.Domain.valueobjects;

namespace CommentClassificationService.Domain.entities;

public class Comment
{
    public Guid Id { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public ClassificationResult? Classification { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Comment() { } // Para EF Core

    public Comment(string text)
    {
        Id = Guid.NewGuid();
        Text = text ?? throw new ArgumentNullException(nameof(text));
        CreatedAt = DateTime.UtcNow;
    }

    public void EnrichWithClassification(ClassificationResult result)
    {
        Classification = result ?? throw new ArgumentNullException(nameof(result));
    }
}