using CommentClassificationService.Domain.Interfaces;
using CommentClassificationService.Infrastructure.services;
using CommentClassificationService.Infrastructure.persistence;
using CommentClassificationService.Infrastructure.repositories;
using Microsoft.EntityFrameworkCore;
using MediatR;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);


// ========== services configuration ==========

// 1. Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// 2. PostgreSQL + Entity Framework Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null);
    });
    
    // Solo en desarrollo
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

// 2. Controllers
builder.Services.AddControllers();


// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
// 3. Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Comment Classification API",
        Version = "v1",
        Description = "Microservice for classifying e-commerce customer comments using LLM"
    });

    // Incluir XML comments si existen
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// 4. MediatR - CQRS
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(
        typeof(CommentClassificationService.Application.commands.ClassifyCommentCommand).Assembly
    )

);


// 5. Domain Services
//builder.Services.AddScoped<IClassificationService, LLMClassificationService>();
builder.Services.Configure<CommentClassificationService.Infrastructure.configurations.OllamaSettings>(
    builder.Configuration.GetSection(CommentClassificationService.Infrastructure.configurations.OllamaSettings.SectionName));

builder.Services.AddHttpClient<IClassificationService, CommentClassificationService.Infrastructure.services.OllamaClassificationService>(client =>
{
    var ollamaBaseUrl = builder.Configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
    client.BaseAddress = new Uri(ollamaBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(60); // Ollama puede tardar en modelos grandes
});

// 7. Repositories
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
// 6. CORS (opcional, para desarrollo)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 7. Health Checks
builder.Services.AddHealthChecks()
 .AddNpgSql(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "postgres",
        timeout: TimeSpan.FromSeconds(3),
        tags: new[] { "db", "ready" });


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Comment Classification API v1");
        options.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}

// 2. HTTPS Redirection (comentado para Docker)
// app.UseHttpsRedirection();

// 3. CORS
app.UseCors("AllowAll");

// 4. Authorization
app.UseAuthorization();

// 5. Controllers
app.MapControllers();

// 6. Health Check
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        await context.Response.WriteAsync(result);
    }
});

// Health check simple para verificar que la API responde
app.MapGet("/health/simple", () => Results.Ok(new { status = "API is running", timestamp = DateTime.UtcNow }));

// 7. Aplicar migraciones automáticamente en desarrollo
if (app.Environment.IsDevelopment())
{
    app.Logger.LogInformation("Running in Development mode. Applying migrations...");
    
    try
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            app.Logger.LogInformation("Pending migrations found: {Migrations}", string.Join(", ", pendingMigrations));
            await dbContext.Database.MigrateAsync();
            app.Logger.LogInformation("Database migrations applied successfully");
        }
        else
        {
            app.Logger.LogInformation("No pending migrations found");
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Error applying migrations");
        throw;
    }
}// 8. Logging de inicio
app.Logger.LogInformation("Comment Classification Service started at {Time}", DateTime.UtcNow);


app.Run();

