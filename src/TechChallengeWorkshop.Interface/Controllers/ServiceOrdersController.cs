using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderDiagnosis;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Application.Features.ServiceOrders.RecordServiceOrderDiagnosis;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/service-orders")]
public sealed class ServiceOrdersController(
    OpenServiceOrderHandler openHandler,
    GetServiceOrderByIdHandler getByIdHandler,
    RecordServiceOrderDiagnosisHandler recordDiagnosisHandler,
    GetServiceOrderDiagnosisHandler getDiagnosisHandler) : ControllerBase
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

    [HttpPut("{id:guid}/diagnosis")]
    [Authorize(Roles = $"{nameof(UserRoleEnum.Mechanic)},{nameof(UserRoleEnum.Manager)}")]
    [EndpointSummary("Record the diagnosis of a service order")]
    [EndpointDescription("Records the mechanic's technical conclusion and the catalog services and parts it requires, copying their current prices. Replaces a previous diagnosis while the order is Received or Under Diagnosis and no quote uses its items. Does not change the status and does not start any repair. Requires the Mechanic or Manager role.")]
    [ProducesResponseType<ServiceOrderDiagnosisResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ServiceOrderDiagnosisResponse>> RecordDiagnosis(
        Guid id,
        [FromBody] RecordServiceOrderDiagnosisRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RecordServiceOrderDiagnosisCommand(
            id,
            request.Diagnosis!,
            (request.Services ?? [])
                .Select(item => new DiagnosedServiceInput(item.CatalogServiceId!.Value, item.Quantity!.Value))
                .ToList(),
            (request.Parts ?? [])
                .Select(item => new DiagnosedPartInput(item.PartConsumableId!.Value, item.Quantity!.Value))
                .ToList());
        var result = await recordDiagnosisHandler.HandleAsync(command, cancellationToken);

        return result is null ? ServiceOrderNotFound() : Ok(ServiceOrderDiagnosisResponse.FromResult(result));
    }

    [HttpGet("{id:guid}/diagnosis")]
    [EndpointSummary("Get the diagnosis of a service order")]
    [EndpointDescription("Returns the diagnosis with each diagnosed service and part, identified by its catalog data. Diagnosis is null and the lists are empty while no diagnosis was recorded.")]
    [ProducesResponseType<ServiceOrderDiagnosisResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ServiceOrderDiagnosisResponse>> GetDiagnosis(Guid id, CancellationToken cancellationToken)
    {
        var result = await getDiagnosisHandler.HandleAsync(id, cancellationToken);

        return result is null ? ServiceOrderNotFound() : Ok(ServiceOrderDiagnosisResponse.FromResult(result));
    }

    private ObjectResult ServiceOrderNotFound() =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Ordem de serviço não encontrada",
            detail: "Não existe ordem de serviço com o identificador informado.");
}
