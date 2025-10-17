namespace CommentClassificationService.Application.commands;
using MediatR;

public record ClassifyCommentCommand(string Text) : IRequest<ClassifyCommentResponse>;

public record ClassifyCommentResponse(
    Guid CommentId,
    string Text,
    List<string> Labels,
    string Sentiment
);