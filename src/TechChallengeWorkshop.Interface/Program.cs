using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TechChallengeWorkshop.Application;
using TechChallengeWorkshop.Infrastructure;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;
using TechChallengeWorkshop.Interface.Extensions;
using TechChallengeWorkshop.Interface.Middlewares;
using TechChallengeWorkshop.Interface.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Dependency Injection
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddJwtAuthentication();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new()
        {
            Title = "FIAP Tech Challenge - Workshop API",
            Version = "1.0.0",
        };
        return Task.CompletedTask;
    });
    options.AddDocumentTransformer<BearerSecurityTransformer>();
    options.AddOperationTransformer<BearerSecurityTransformer>();
});

var app = builder.Build();
app.UseExceptionHandler();

// Gives a ProblemDetails body to responses such as 401 and 404
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Workshop OpenAPI V1");
    });

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
