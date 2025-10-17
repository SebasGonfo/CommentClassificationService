namespace CommentClassificationService.Domain.Interfaces;

using CommentClassificationService.Domain.valueobjects;

public interface IClassificationService
{
    Task<ClassificationResult> ClassifyAsync(string text);
}