using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServices;
using TechChallengeWorkshop.Application.Features.CatalogServices.ReactivateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.RemoveCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.UpdateCatalogService;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.CatalogServices;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/catalog-services")]
// Every signed-in profile reads the catalog (the fallback policy requires login);
// only the manager creates, edits, removes or reactivates services: mark each write action with the Manager role
public sealed class CatalogServicesController(
    CreateCatalogServiceHandler createHandler,
    GetCatalogServiceByIdHandler getByIdHandler,
    GetCatalogServicesHandler getAllHandler,
    UpdateCatalogServiceHandler updateHandler,
    RemoveCatalogServiceHandler removeHandler,
    ReactivateCatalogServiceHandler reactivateHandler) : ControllerBase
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

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CatalogServiceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogServiceResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(new GetCatalogServicesQuery(), cancellationToken);

        return Ok(results.Select(CatalogServiceResponse.FromResult).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CatalogServiceResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(new GetCatalogServiceByIdQuery(id), cancellationToken);

        return result is null ? CatalogServiceNotFound() : Ok(CatalogServiceResponse.FromResult(result));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType<CatalogServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CatalogServiceResponse>> Update(
        Guid id,
        [FromBody] UpdateCatalogServiceRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCatalogServiceCommand(
            id,
            request.Name,
            request.Description,
            request.Price,
            request.EstimatedTimeInMinutes);
        var result = await updateHandler.HandleAsync(command, cancellationToken);

        return result is null ? CatalogServiceNotFound() : Ok(CatalogServiceResponse.FromResult(result));
    }

    // Removes the service from the catalog. The record is kept as inactive, so history that references it is preserved
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        var removed = await removeHandler.HandleAsync(new RemoveCatalogServiceCommand(id), cancellationToken);

        return removed ? NoContent() : CatalogServiceNotFound();
    }

    // Brings a removed service back to the catalog with the same identifier, so its name is not locked forever.
    // Reactivating an active service changes nothing and also returns 204
    [HttpPatch("{id:guid}/reactivate")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        var reactivated = await reactivateHandler.HandleAsync(new ReactivateCatalogServiceCommand(id), cancellationToken);

        return reactivated ? NoContent() : CatalogServiceNotFound();
    }

    private ObjectResult CatalogServiceNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Catalog service not found",
        detail: "No catalog service exists with the specified identifier.");
}
