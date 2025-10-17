namespace CommentClassificationService.Infrastructure.repositories;

using Microsoft.EntityFrameworkCore;
using CommentClassificationService.Domain.entities;
using CommentClassificationService.Domain.Interfaces;
using CommentClassificationService.Infrastructure.persistence;
using Microsoft.Extensions.Logging;


public class CommentRepository : ICommentRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CommentRepository> _logger;

    public CommentRepository(
        ApplicationDbContext context,
        ILogger<CommentRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Retrieving comment with ID: {CommentId}", id);
        return await _context.Comments
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<List<Comment>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Retrieving all comments");
        return await _context.Comments
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Adding comment with ID: {CommentId}", comment.Id);
        await _context.Comments.AddAsync(comment, cancellationToken);
    }

    public async Task UpdateAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating comment with ID: {CommentId}", comment.Id);
        _context.Comments.Update(comment);
        await Task.CompletedTask;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting comment with ID: {CommentId}", id);
        var comment = await _context.Comments.FindAsync(new object[] { id }, cancellationToken);
        if (comment != null)
        {
            _context.Comments.Remove(comment);
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}