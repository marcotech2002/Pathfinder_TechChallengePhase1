using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles;
using TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Vehicles;

namespace TechChallengeWorkshop.Interface.Controllers;

// Every profile reads vehicles (the mechanic needs them to work on the service order),
// but only the front desk profiles register, change or remove them
[ApiController]
[Route("api/vehicles")]
public sealed class VehiclesController(
    CreateVehicleHandler createHandler,
    GetVehicleByIdHandler getByIdHandler,
    GetVehiclesHandler getAllHandler,
    UpdateVehicleHandler updateHandler,
    DeleteVehicleHandler deleteHandler) : ControllerBase
{
    private const string FrontDeskRoles = $"{nameof(UserRoleEnum.Attendant)},{nameof(UserRoleEnum.Manager)}";

    [HttpPost]
    [Authorize(Roles = FrontDeskRoles)]
    [EndpointSummary("Register a vehicle")]
    [EndpointDescription("Registers a vehicle associated with an existing customer. Requires the Attendant or Manager role.")]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<VehicleResponse>> Create(
        [FromBody] CreateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createHandler.HandleAsync(
            new CreateVehicleCommand(
                request.CustomerId!.Value,
                request.LicensePlate,
                request.Brand,
                request.Model,
                request.Year),
            cancellationToken);
        var response = VehicleResponse.FromResult(result);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet]
    [EndpointSummary("List vehicles")]
    [EndpointDescription("Returns all registered vehicles and their associated customer identifiers.")]
    [ProducesResponseType<IReadOnlyList<VehicleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VehicleResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(cancellationToken);

        return Ok(results.Select(VehicleResponse.FromResult).ToArray());
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a vehicle")]
    [EndpointDescription("Returns a vehicle by its unique identifier, including the identifier of its associated customer.")]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<VehicleResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(id, cancellationToken);

        return result is null ? VehicleNotFound() : Ok(VehicleResponse.FromResult(result));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = FrontDeskRoles)]
    [EndpointSummary("Update a vehicle")]
    [EndpointDescription("Replaces the editable vehicle data while retaining its customer association. Requires the Attendant or Manager role.")]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<VehicleResponse>> Update(
        Guid id,
        [FromBody] UpdateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateHandler.HandleAsync(
            new UpdateVehicleCommand(id, request.LicensePlate, request.Brand, request.Model, request.Year),
            cancellationToken);

        return result is null ? VehicleNotFound() : Ok(VehicleResponse.FromResult(result));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = FrontDeskRoles)]
    [EndpointSummary("Delete a vehicle")]
    [EndpointDescription("Deletes a vehicle by its unique identifier. Requires the Attendant or Manager role.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await deleteHandler.HandleAsync(id, cancellationToken);

        return deleted ? NoContent() : VehicleNotFound();
    }

    private ObjectResult VehicleNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Veículo não encontrado",
        detail: "Não existe veículo com o identificador informado.");
}
