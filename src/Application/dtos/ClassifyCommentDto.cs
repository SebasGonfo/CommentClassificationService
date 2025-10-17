namespace CommentClassificationService.Application.dtos;

public record ClassifyCommentRequestDto(string Text);

public record ClassifyCommentResponseDto(
    Guid CommentId,
    string Text,
    List<string> Labels,
    string Sentiment
);