using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/service-orders")]
public sealed class ServiceOrdersController(
    OpenServiceOrderHandler openHandler,
    GetServiceOrderByIdHandler getByIdHandler) : ControllerBase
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

        return result is null
            ? Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ordem de serviço não encontrada",
                detail: "Não existe ordem de serviço com o identificador informado.")
            : Ok(ServiceOrderResponse.FromResult(result));
    }
}
