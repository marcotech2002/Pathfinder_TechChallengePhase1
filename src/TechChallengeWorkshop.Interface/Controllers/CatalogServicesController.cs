using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.CatalogServices;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/catalog-services")]
[Produces("application/json")]
public sealed class CatalogServicesController(
    CreateCatalogServiceHandler createHandler,
    GetCatalogServiceByIdHandler getByIdHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(
        CreateCatalogServiceCommand command,
        CancellationToken cancellationToken)
    {
        var response = await createHandler.HandleAsync(command, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await getByIdHandler.HandleAsync(new GetCatalogServiceByIdQuery(id), cancellationToken);

        return response is null ? NotFound() : Ok(response);
    }
}
