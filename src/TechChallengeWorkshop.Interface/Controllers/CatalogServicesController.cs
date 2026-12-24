using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.CatalogServices;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/catalog-services")]
// The attendant reads the catalog to build service orders; only the manager maintains it
[Authorize(Roles = $"{nameof(UserRoleEnum.Attendant)},{nameof(UserRoleEnum.Manager)}")]
public sealed class CatalogServicesController(
    CreateCatalogServiceHandler createHandler,
    GetCatalogServiceByIdHandler getByIdHandler) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CatalogServiceResponse>> Create(
        [FromBody] CreateCatalogServiceRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateCatalogServiceCommand(
            request.Name,
            request.Description,
            request.Price,
            request.EstimatedTimeInMinutes);
        var result = await createHandler.HandleAsync(command, cancellationToken);
        var response = CatalogServiceResponse.FromResult(result);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CatalogServiceResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(new GetCatalogServiceByIdQuery(id), cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Catalog service not found",
                detail: "No catalog service exists with the specified identifier.");
        }

        return Ok(CatalogServiceResponse.FromResult(result));
    }
}
