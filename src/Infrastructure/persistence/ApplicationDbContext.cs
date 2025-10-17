namespace CommentClassificationService.Infrastructure.persistence;

using Microsoft.EntityFrameworkCore;
using CommentClassificationService.Domain.entities;
using CommentClassificationService.Infrastructure.Persistence.configurations;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Comment> Comments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfiguration(new CommentConfiguration());
    }
}