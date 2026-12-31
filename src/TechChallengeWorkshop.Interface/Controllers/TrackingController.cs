using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TechChallengeWorkshop.Application.Features.Tracking.TrackServiceOrder;
using TechChallengeWorkshop.Interface.Contracts.Tracking;
using TechChallengeWorkshop.Interface.Extensions;

namespace TechChallengeWorkshop.Interface.Controllers;

// Public API for customers (issue #25). It uses the tracking token instead of administrative authentication
[ApiController]
[Route("api/tracking")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.TrackingPolicy)]
public sealed class TrackingController(TrackServiceOrderHandler trackHandler) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Track a service order")]
    [EndpointDescription("Returns the progress of the service order linked to the tracking token, without sign-in. The response holds only what is needed to follow the order: no CPF/CNPJ or other personal data. A missing, malformed, unknown or replaced token always gets the same 404. Requests are limited per client IP address.")]
    [ProducesResponseType<TrackingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public async Task<ActionResult<TrackingResponse>> Track(
        [FromBody] TrackServiceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await trackHandler.HandleAsync(request.Token, cancellationToken);

        // The same answer for every invalid token: it does not reveal whether an order exists
        return result is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Token de acompanhamento inválido",
                detail: "O token informado não corresponde a nenhuma ordem de serviço.")
            : Ok(TrackingResponse.FromResult(result));
    }
}
