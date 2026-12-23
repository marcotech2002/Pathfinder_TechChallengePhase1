using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles;
using TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;
using TechChallengeWorkshop.Interface.Contracts.Vehicles;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/vehicles")]
public sealed class VehiclesController(
    CreateVehicleHandler createHandler,
    GetVehicleByIdHandler getByIdHandler,
    GetVehiclesHandler getAllHandler,
    UpdateVehicleHandler updateHandler,
    DeleteVehicleHandler deleteHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<VehicleResponse>> Create(
        [FromBody] CreateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(request.CustomerId), "O ID do cliente é obrigatório.");
            return ValidationProblem(ModelState);
        }

        var result = await createHandler.HandleAsync(
            new CreateVehicleCommand(
                request.CustomerId,
                request.Brand,
                request.Model,
                request.Year,
                request.LicensePlate),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            new { id = result.Id });
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VehicleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VehicleResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var results = await getAllHandler.HandleAsync(cancellationToken);

        return Ok(results.Select(VehicleResponse.FromResult).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.HandleAsync(id, cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(VehicleResponse.FromResult(result));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleResponse>> Update(
        Guid id,
        [FromBody] UpdateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateHandler.HandleAsync(
            id,
            new UpdateVehicleCommand(
                request.LicensePlate,
                request.Brand,
                request.Model,
                request.Year),
            cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(VehicleResponse.FromResult(result));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await deleteHandler.HandleAsync(id, cancellationToken);

        return deleted
            ? NoContent()
            : NotFound();
    }
}