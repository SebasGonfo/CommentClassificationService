namespace CommentClassificationService.Presentation.controllers;

using Microsoft.AspNetCore.Mvc;
using MediatR;
using CommentClassificationService.Application.commands;
using CommentClassificationService.Application.dtos;

[ApiController]
[Route("api/[controller]")]
public class ClassificationController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ClassificationController> _logger;

    public ClassificationController(IMediator mediator, ILogger<ClassificationController> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Classifies a customer comment using LLM
    /// </summary>
    /// <param name="request">The comment text to classify</param>
    /// <returns>Classification result with labels and sentiment</returns>
    /// [Authorize] 
    [HttpPost("classify")]
    [ProducesResponseType(typeof(ClassifyCommentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ClassifyCommentResponseDto>> ClassifyComment(
        [FromBody] ClassifyCommentRequestDto request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Classify comment request received. Text length: {TextLength}", 
            request.Text?.Length ?? 0);

        if (request == null || string.IsNullOrWhiteSpace(request.Text))
        {
            _logger.LogWarning("Invalid request: empty or null text");
            return BadRequest(new { error = "Comment text cannot be empty." });
        }

        var command = new ClassifyCommentCommand(request.Text);

        var response = await _mediator.Send(command, cancellationToken);

        _logger.LogInformation("Classification successful. Comment ID: {CommentId}", 
            response.CommentId);

        var dto = new ClassifyCommentResponseDto(
            CommentId: response.CommentId,
            Text: response.Text,
            Labels: response.Labels,
            Sentiment: response.Sentiment
        );

        return Ok(dto);
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> Health()
    {
        return Ok(new { status = "API is healthy", timestamp = DateTime.UtcNow });
    }
}