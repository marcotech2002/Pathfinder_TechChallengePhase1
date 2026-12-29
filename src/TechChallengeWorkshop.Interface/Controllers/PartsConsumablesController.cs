using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.PartsConsumables.CreatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.DeactivatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartConsumableById;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartsConsumables;
using TechChallengeWorkshop.Application.Features.PartsConsumables.UpdatePartConsumable;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.PartsConsumables;

namespace TechChallengeWorkshop.Interface.Controllers;

// Every signed-in profile reads parts and consumables (the fallback policy requires login);
// only the manager creates, edits or deactivates them
[ApiController]
[Route("api/parts-consumables")]
public sealed class PartsConsumablesController(
    CreatePartConsumableHandler createHandler,
    GetPartConsumableByIdHandler getByIdHandler,
    GetPartsConsumablesHandler getAllHandler,
    UpdatePartConsumableHandler updateHandler,
    DeactivatePartConsumableHandler deactivateHandler) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [EndpointSummary("Create a part or consumable")]
    [EndpointDescription("Registers a part or consumable for workshop operations and inventory control. Requires the Manager role.")]
    [ProducesResponseType<PartConsumableResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<PartConsumableResponse>> Create(
        [FromBody] CreatePartConsumableRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createHandler.HandleAsync(
            new CreatePartConsumableCommand(
                request.Code,
                request.Name,
                request.Description,
                request.Type!.Value,
                request.Price!.Value),
            cancellationToken);
        var response = PartConsumableResponse.FromResult(result);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet]
    [EndpointSummary("List parts and consumables")]
    [EndpointDescription("Returns all registered parts and consumables, including their active status and current catalog data.")]
    [ProducesResponseType<IReadOnlyList<PartConsumableResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PartConsumableResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(new GetPartsConsumablesQuery(), cancellationToken);

        return Ok(results.Select(PartConsumableResponse.FromResult).ToArray());
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a part or consumable")]
    [EndpointDescription("Returns a part or consumable by its unique identifier.")]
    [ProducesResponseType<PartConsumableResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PartConsumableResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(new GetPartConsumableByIdQuery(id), cancellationToken);

        return result is null ? PartConsumableNotFound() : Ok(PartConsumableResponse.FromResult(result));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [EndpointSummary("Update a part or consumable")]
    [EndpointDescription("Replaces the editable data of a part or consumable. Requires the Manager role.")]
    [ProducesResponseType<PartConsumableResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<PartConsumableResponse>> Update(
        Guid id,
        [FromBody] UpdatePartConsumableRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateHandler.HandleAsync(
            new UpdatePartConsumableCommand(
                id,
                request.Code,
                request.Name,
                request.Description,
                request.Type!.Value,
                request.Price!.Value),
            cancellationToken);

        return result is null ? PartConsumableNotFound() : Ok(PartConsumableResponse.FromResult(result));
    }

    // Not a DELETE: the item stays available for historical viewing
    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [EndpointSummary("Deactivate a part or consumable")]
    [EndpointDescription("Marks an item inactive while retaining it for historical records. Requires the Manager role.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var deactivated = await deactivateHandler.HandleAsync(
            new DeactivatePartConsumableCommand(id),
            cancellationToken);

        return deactivated ? NoContent() : PartConsumableNotFound();
    }

    private ObjectResult PartConsumableNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Peça ou insumo não encontrado",
        detail: "Não existe peça ou insumo com o identificador informado.");
}
