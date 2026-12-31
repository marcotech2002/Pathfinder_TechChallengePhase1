using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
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
builder.Services.AddTrackingRateLimiting(builder.Configuration);
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        if (context.ProblemDetails.Status is not int statusCode)
            return;

        var (title, detail) = statusCode switch
        {
            StatusCodes.Status400BadRequest => ("Solicitação inválida", "Verifique os dados enviados e tente novamente."),
            StatusCodes.Status401Unauthorized => ("Não autenticado", "É necessário apresentar credenciais válidas para acessar este recurso."),
            StatusCodes.Status403Forbidden => ("Acesso negado", "Seu usuário não tem permissão para realizar esta operação."),
            StatusCodes.Status404NotFound => ("Recurso não encontrado", "O recurso solicitado não foi encontrado."),
            StatusCodes.Status405MethodNotAllowed => ("Método não permitido", "O método HTTP não é permitido para este recurso."),
            StatusCodes.Status409Conflict => ("Conflito de dados", "A operação não pode ser concluída devido a um conflito com os dados existentes."),
            StatusCodes.Status415UnsupportedMediaType => ("Formato não suportado", "O formato do conteúdo enviado não é aceito."),
            >= StatusCodes.Status500InternalServerError => ("Erro interno do servidor", "Ocorreu um erro inesperado. Tente novamente mais tarde."),
            _ => ("Não foi possível concluir a solicitação", "O servidor não conseguiu processar a solicitação.")
        };

        var reasonPhrase = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(statusCode);
        if (string.IsNullOrWhiteSpace(context.ProblemDetails.Title)
            || string.Equals(context.ProblemDetails.Title, reasonPhrase, StringComparison.Ordinal))
        {
            context.ProblemDetails.Title = title;
        }

        if (string.IsNullOrWhiteSpace(context.ProblemDetails.Detail))
            context.ProblemDetails.Detail = detail;
    };
});

// Add services to the container.

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    _ => new[] { "O valor informado para este campo é inválido." });

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dados inválidos",
                Detail = "Revise os campos informados e envie a solicitação novamente."
            };

            return new BadRequestObjectResult(problem);
        };
    })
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
app.UseRateLimiter();
app.MapControllers();

app.Run();
