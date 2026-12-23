using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.Auth.Login;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(LoginHandler loginHandler) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Autenticar usuário administrativo")]
    [EndpointDescription("Recebe e-mail e senha e devolve o token JWT usado no cabeçalho Authorization: Bearer.")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken cancellationToken)
    {
        var response = await loginHandler.HandleAsync(command, cancellationToken);

        return response is null
            ? Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Não autorizado",
                detail: "E-mail ou senha inválidos.")
            : Ok(response);
    }

    [HttpGet("me")]
    [EndpointSummary("Consultar usuário autenticado")]
    [EndpointDescription("Devolve os dados do usuário contidos no token apresentado.")]
    [ProducesResponseType<AuthenticatedUserResponse>(StatusCodes.Status200OK)]
    public ActionResult<AuthenticatedUserResponse> Me() => new AuthenticatedUserResponse(
        User.FindFirst("sub")!.Value,
        User.Identity!.Name!,
        User.FindFirst("role")!.Value);
}

public sealed record AuthenticatedUserResponse(string Id, string Name, string Role);
