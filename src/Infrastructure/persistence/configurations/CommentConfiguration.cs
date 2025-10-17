namespace CommentClassificationService.Infrastructure.Persistence.configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CommentClassificationService.Domain.entities;
using CommentClassificationService.Domain.valueobjects;
using System.Text.Json;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .IsRequired()
            .ValueGeneratedNever(); // Guid generado en el dominio

        builder.Property(c => c.Text)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        // Configuración del Value Object como JSON
        builder.OwnsOne(c => c.Classification, classification =>
        {
            classification.Property(cl => cl.Labels)
                .HasColumnName("Labels")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()
                )
                .HasColumnType("jsonb");

            classification.Property(cl => cl.Sentiment)
                .HasColumnName("Sentiment")
                .HasConversion<string>()
                .HasMaxLength(50);
        });

        // Índices para mejorar rendimiento
        builder.HasIndex(c => c.CreatedAt);
        // El índice GIN para full-text search requiere la extensión pg_trgm
        // builder.HasIndex(c => c.Text).HasMethod("gin").HasOperators("gin_trgm_ops");
    }
}