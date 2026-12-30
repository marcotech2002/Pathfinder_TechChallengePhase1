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
    [EndpointSummary("Authenticate a user")]
    [EndpointDescription("Authenticates a user with an email address and password and returns a JWT bearer token.")]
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
    [EndpointSummary("Get the authenticated user")]
    [EndpointDescription("Returns the identity and role claims from the authenticated user's access token.")]
    [ProducesResponseType<AuthenticatedUserResponse>(StatusCodes.Status200OK)]
    public ActionResult<AuthenticatedUserResponse> Me() => new AuthenticatedUserResponse(
        User.FindFirst("sub")!.Value,
        User.Identity!.Name!,
        User.FindFirst("role")!.Value);
}

public sealed record AuthenticatedUserResponse(string Id, string Name, string Role);
