using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Interface.Middlewares;

namespace TechChallengeWorkshop.IntegrationTests;

// Calls the handler directly, so it needs no database
public sealed class ApiExceptionHandlerTests
{
    public static TheoryData<Exception, int, string> MappedExceptions => new()
    {
        { new ValidationException("Name: o nome é obrigatório."), StatusCodes.Status400BadRequest, "Name: o nome é obrigatório." },
        { new EmptyCustomerNameException(), StatusCodes.Status400BadRequest, "O nome do cliente não pode estar vazio ou ser nulo." },
        { new CustomerConflictException(), StatusCodes.Status409Conflict, "Já existe um cliente com dados exclusivos conflitantes." },
        { new CustomerHasDependenciesException(), StatusCodes.Status409Conflict, "O cliente não pode ser excluído porque existem registros relacionados." },
        { new ConflictException("Já existe um serviço com este nome."), StatusCodes.Status409Conflict, "Já existe um serviço com este nome." },
    };

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task KnownExceptions_ReturnTheirStatusAndMessage(Exception exception, int expectedStatus, string expectedDetail)
    {
        var (status, problem) = await HandleAsync(exception);

        Assert.Equal(expectedStatus, status);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    [Fact]
    public async Task UnexpectedException_ReturnsInternalServerErrorWithoutLeakingTheMessage()
    {
        var (status, problem) = await HandleAsync(new InvalidOperationException("connection string secret"));

        Assert.Equal(StatusCodes.Status500InternalServerError, status);
        Assert.DoesNotContain("secret", problem.Detail);
    }

    private static async Task<(int Status, ProblemDetails Problem)> HandleAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);

        Assert.True(await handler.TryHandleAsync(context, exception, CancellationToken.None));

        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal("application/problem+json", context.Response.ContentType?.Split(';')[0]);
        return (context.Response.StatusCode, problem!);
    }
}
