namespace CommentClassificationService.Application.handlers;
using MediatR;
using CommentClassificationService.Application.commands;
using CommentClassificationService.Domain.entities;
using CommentClassificationService.Domain.Interfaces;
using Microsoft.Extensions.Logging;

public class ClassifyCommentCommandHandler : IRequestHandler<ClassifyCommentCommand, ClassifyCommentResponse>
{
    private readonly IClassificationService _classificationService;
    private readonly ICommentRepository _commentRepository;
    private readonly ILogger<ClassifyCommentCommandHandler> _logger;

    public ClassifyCommentCommandHandler(
        IClassificationService classificationService,
        ICommentRepository commentRepository,
        ILogger<ClassifyCommentCommandHandler> logger)
    {
        _classificationService = classificationService ?? 
            throw new ArgumentNullException(nameof(classificationService));
        _commentRepository = commentRepository ?? 
            throw new ArgumentNullException(nameof(commentRepository));
        _logger = logger ?? 
            throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ClassifyCommentResponse> Handle(
        ClassifyCommentCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("Comment text cannot be empty.", nameof(request.Text));

        _logger.LogInformation("Processing classification for comment");

        // Crear la entidad Comment
        var comment = new Comment(request.Text);

        // Clasificar usando el servicio de dominio
        var classificationResult = await _classificationService.ClassifyAsync(request.Text);

        // Enriquecer la entidad con la clasificación
        comment.EnrichWithClassification(classificationResult);

        // Persistir en la base de datos
        await _commentRepository.AddAsync(comment, cancellationToken);
        await _commentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Comment {CommentId} classified and saved successfully", comment.Id);

        // Retornar el resultado
        return new ClassifyCommentResponse(
            CommentId: comment.Id,
            Text: comment.Text,
            Labels: classificationResult.Labels,
            Sentiment: classificationResult.Sentiment.ToString()
        );
    }
}