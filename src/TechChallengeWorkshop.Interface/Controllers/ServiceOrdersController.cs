using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.ServiceOrders.ChangeServiceOrderStatus;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/service-orders")]
public sealed class ServiceOrdersController(
    OpenServiceOrderHandler openHandler,
    GetServiceOrderByIdHandler getByIdHandler,
    ChangeServiceOrderStatusHandler changeStatusHandler) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{nameof(UserRoleEnum.Attendant)},{nameof(UserRoleEnum.Manager)}")]
    [EndpointSummary("Open a service order")]
    [EndpointDescription("Opens a service order in the Received status for a customer and one of their vehicles. The authenticated user is recorded as the responsible. A vehicle can have only one service order that was not delivered yet.")]
    [ProducesResponseType<ServiceOrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ServiceOrderResponse>> Open(
        [FromBody] OpenServiceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await openHandler.HandleAsync(
            new OpenServiceOrderCommand(
                request.CustomerId!.Value,
                request.VehicleId!.Value,
                Guid.Parse(User.FindFirst("sub")!.Value)),
            cancellationToken);
        var response = ServiceOrderResponse.FromResult(result);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a service order by ID")]
    [EndpointDescription("Returns a service order using its stable identifier.")]
    [ProducesResponseType<ServiceOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ServiceOrderResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(id, cancellationToken);

        return result is null ? ServiceOrderNotFound() : Ok(ServiceOrderResponse.FromResult(result));
    }

    [HttpPatch("{id:guid}/status")]
    [EndpointSummary("Change the status of a service order")]
    [EndpointDescription("Moves a service order to the next status of its lifecycle and records the change in the status history, with the date and the authenticated user. A transition that the lifecycle does not allow is rejected and changes nothing. The status is sent by name: Received, UnderDiagnosis, AwaitingApproval, InProgress, Paused, Completed or Delivered.")]
    [ProducesResponseType<ServiceOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ServiceOrderResponse>> ChangeStatus(
        Guid id,
        [FromBody] ChangeServiceOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await changeStatusHandler.HandleAsync(
            new ChangeServiceOrderStatusCommand(
                id,
                request.Status!.Value,
                Guid.Parse(User.FindFirst("sub")!.Value)),
            cancellationToken);

        return result is null ? ServiceOrderNotFound() : Ok(ServiceOrderResponse.FromResult(result));
    }

    private ObjectResult ServiceOrderNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Ordem de serviço não encontrada",
        detail: "Não existe ordem de serviço com o identificador informado.");
}
