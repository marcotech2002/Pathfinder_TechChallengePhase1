using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.InventoryMovements;
using TechChallengeWorkshop.Application.Features.InventoryMovements.GetInventoryMovements;
using TechChallengeWorkshop.Application.Features.InventoryMovements.RegisterInventoryMovement;
using TechChallengeWorkshop.Application.Features.InventoryMovements.WriteOffInventory;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Inventory;

namespace TechChallengeWorkshop.Interface.Controllers;

// Every signed-in profile reads the history (the fallback policy requires login).
// The history is permanent, so there are no routes to edit or delete a movement
[ApiController]
[Route("api/inventory/{partConsumableId:guid}")]
public sealed class InventoryMovementsController(
    RegisterInventoryMovementHandler registerHandler,
    WriteOffInventoryHandler writeOffHandler,
    GetInventoryMovementsHandler getMovementsHandler) : ControllerBase
{
    [HttpPost("movements")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType<RecordedMovementResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<RecordedMovementResponse>> Register(
        Guid partConsumableId,
        [FromBody] RegisterInventoryMovementRequest request,
        CancellationToken cancellationToken)
    {
        var result = await registerHandler.HandleAsync(
            new RegisterInventoryMovementCommand(
                partConsumableId,
                request.Type!.Value,
                request.Quantity!.Value,
                request.Reason,
                SignedInUserId()),
            cancellationToken);

        return Recorded(partConsumableId, result);
    }

    [HttpPost("write-offs")]
    [Authorize(Roles = $"{nameof(UserRoleEnum.Manager)},{nameof(UserRoleEnum.Mechanic)}")]
    [ProducesResponseType<RecordedMovementResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<RecordedMovementResponse>> WriteOff(
        Guid partConsumableId,
        [FromBody] WriteOffInventoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await writeOffHandler.HandleAsync(
            new WriteOffInventoryCommand(
                partConsumableId,
                request.Quantity!.Value,
                request.ReservedQuantity,
                request.Reason,
                SignedInUserId()),
            cancellationToken);

        return Recorded(partConsumableId, result);
    }

    [HttpGet("movements")]
    [ProducesResponseType<IReadOnlyList<InventoryMovementResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<InventoryMovementResponse>>> GetMovements(
        Guid partConsumableId,
        CancellationToken cancellationToken)
    {
        var results = await getMovementsHandler.HandleAsync(
            new GetInventoryMovementsQuery(partConsumableId),
            cancellationToken);

        return results is null
            ? PartConsumableNotFound()
            : Ok(results.Select(InventoryMovementResponse.FromResult).ToArray());
    }

    private Guid SignedInUserId() => Guid.Parse(User.FindFirst("sub")!.Value);

    // Location points to the history, which includes the new movement
    private ActionResult<RecordedMovementResponse> Recorded(Guid partConsumableId, RecordedMovementResult? result) =>
        result is null
            ? PartConsumableNotFound()
            : CreatedAtAction(
                nameof(GetMovements),
                new { partConsumableId },
                RecordedMovementResponse.FromResult(result));

    private ObjectResult PartConsumableNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Part or consumable not found",
        detail: "No part or consumable exists with the specified identifier.");
}
