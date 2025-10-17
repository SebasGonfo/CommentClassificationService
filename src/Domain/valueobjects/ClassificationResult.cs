namespace CommentClassificationService.Domain.valueobjects;

public enum Sentiment
{
    Positive,
    Negative,
    Neutral
}

public record ClassificationResult(
    List<string> Labels,
    Sentiment Sentiment
)
{
    public static ClassificationResult Create(List<string> labels, Sentiment sentiment)
    {
        if (labels == null || labels.Count == 0)
            throw new ArgumentException("Labels cannot be empty.", nameof(labels));

        return new ClassificationResult(labels, sentiment);
    }
}