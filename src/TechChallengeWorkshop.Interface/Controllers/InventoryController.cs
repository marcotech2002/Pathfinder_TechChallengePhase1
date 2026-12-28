using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalanceByPartConsumableId;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalances;
using TechChallengeWorkshop.Application.Features.InventoryBalances.SetMinimumStock;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Inventory;

namespace TechChallengeWorkshop.Interface.Controllers;

// Every signed-in profile reads the balances (the fallback policy requires login);
// only the manager changes the minimum stock
[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(
    GetInventoryBalancesHandler getAllHandler,
    GetInventoryBalanceByPartConsumableIdHandler getByPartConsumableIdHandler,
    SetMinimumStockHandler setMinimumStockHandler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<InventoryBalanceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InventoryBalanceResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(new GetInventoryBalancesQuery(), cancellationToken);

        return Ok(results.Select(InventoryBalanceResponse.FromResult).ToArray());
    }

    [HttpGet("{partConsumableId:guid}")]
    [ProducesResponseType<InventoryBalanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<InventoryBalanceResponse>> GetByPartConsumableId(
        Guid partConsumableId,
        CancellationToken cancellationToken)
    {
        var result = await getByPartConsumableIdHandler.HandleAsync(
            new GetInventoryBalanceByPartConsumableIdQuery(partConsumableId),
            cancellationToken);

        return result is null ? PartConsumableNotFound() : Ok(InventoryBalanceResponse.FromResult(result));
    }

    [HttpPut("{partConsumableId:guid}/minimum-stock")]
    [Authorize(Roles = nameof(UserRoleEnum.Manager))]
    [ProducesResponseType<InventoryBalanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<InventoryBalanceResponse>> SetMinimumStock(
        Guid partConsumableId,
        [FromBody] SetMinimumStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await setMinimumStockHandler.HandleAsync(
            new SetMinimumStockCommand(partConsumableId, request.MinimumStock!.Value),
            cancellationToken);

        return result is null ? PartConsumableNotFound() : Ok(InventoryBalanceResponse.FromResult(result));
    }

    private ObjectResult PartConsumableNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Part or consumable not found",
        detail: "No part or consumable exists with the specified identifier.");
}
