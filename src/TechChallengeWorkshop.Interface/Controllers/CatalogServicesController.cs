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
    [EndpointSummary("Create a catalog service")]
    [EndpointDescription("Creates a service available in the workshop catalog. Requires the Manager role.")]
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
    [EndpointSummary("List catalog services")]
    [EndpointDescription("Returns all active services in the workshop catalog.")]
    [ProducesResponseType<IReadOnlyList<CatalogServiceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogServiceResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(new GetCatalogServicesQuery(), cancellationToken);

        return Ok(results.Select(CatalogServiceResponse.FromResult).ToArray());
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a catalog service")]
    [EndpointDescription("Returns a catalog service by its unique identifier.")]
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
    [EndpointSummary("Update a catalog service")]
    [EndpointDescription("Replaces the editable data of a catalog service. Requires the Manager role.")]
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
    [EndpointSummary("Deactivate a catalog service")]
    [EndpointDescription("Removes a service from the active catalog while retaining its record for historical references. Requires the Manager role.")]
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
    [EndpointSummary("Reactivate a catalog service")]
    [EndpointDescription("Restores a previously deactivated service to the active catalog. Requires the Manager role.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        var reactivated = await reactivateHandler.HandleAsync(new ReactivateCatalogServiceCommand(id), cancellationToken);

        return reactivated ? NoContent() : CatalogServiceNotFound();
    }

    private ObjectResult CatalogServiceNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Serviço não encontrado",
        detail: "Não existe serviço de catálogo com o identificador informado.");
}
