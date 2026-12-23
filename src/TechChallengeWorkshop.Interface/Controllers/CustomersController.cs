using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Features.Customers.DeleteCustomer;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomerById;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomers;
using TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Customers;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{nameof(UserRoleEnum.Attendant)},{nameof(UserRoleEnum.Manager)}")]
public sealed class CustomersController : ControllerBase
{
    private readonly CreateCustomerHandler _createCustomerHandler;
    private readonly GetCustomerByIdHandler _getCustomerByIdHandler;
    private readonly GetCustomersHandler _getCustomersHandler;
    private readonly UpdateCustomerHandler _updateCustomerHandler;
    private readonly DeleteCustomerHandler _deleteCustomerHandler;

    public CustomersController(
        CreateCustomerHandler createCustomerHandler,
        GetCustomerByIdHandler getCustomerByIdHandler,
        GetCustomersHandler getCustomersHandler,
        UpdateCustomerHandler updateCustomerHandler,
        DeleteCustomerHandler deleteCustomerHandler)
    {
        _createCustomerHandler = createCustomerHandler;
        _getCustomerByIdHandler = getCustomerByIdHandler;
        _getCustomersHandler = getCustomersHandler;
        _updateCustomerHandler = updateCustomerHandler;
        _deleteCustomerHandler = deleteCustomerHandler;
    }

    [HttpGet]
    [EndpointSummary("Get all customers")]
    [EndpointDescription("Returns all registered customers, ordered by name and ID.")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerResponse>>> Get(
        CancellationToken cancellationToken)
    {
        var results = await _getCustomersHandler.Handle(cancellationToken);
        var response = results.Select(ToResponse).ToArray();
        return Ok(response);
    }

    [HttpPost]
    [EndpointSummary("Create a customer")]
    [EndpointDescription("Registers a customer and returns its stable identifier.")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateCustomerCommand(
            request.Name,
            request.Document.DocumentType,
            request.Document.DocumentNumber,
            request.Phone,
            request.Email);

        var result = await _createCustomerHandler.Handle(command, cancellationToken);
        var response = ToResponse(result);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a customer by ID")]
    [EndpointDescription("Returns a customer using its stable identifier.")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _getCustomerByIdHandler.Handle(id, cancellationToken);
        if (result is null)
            return NotFound();

        return Ok(ToResponse(result));
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update a customer by ID")]
    [EndpointDescription("Replaces all editable customer data while preserving its identifier and registration date.")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid id,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCustomerCommand(
            id,
            request.Name,
            request.Document.DocumentType,
            request.Document.DocumentNumber,
            request.Phone,
            request.Email);

        var result = await _updateCustomerHandler.Handle(command, cancellationToken);
        if (result is null)
            return NotFound();

        return Ok(ToResponse(result));
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete a customer by ID")]
    [EndpointDescription("Delete a customer using its stable identifier.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await _deleteCustomerHandler.Handle(id, cancellationToken);
        if (!deleted)
            return NotFound();

        return NoContent();
    }

    private static CustomerResponse ToResponse(
        TechChallengeWorkshop.Application.Features.Customers.CustomerResult result) => new(
            result.Id,
            result.Name,
            result.DocumentType,
            result.DocumentNumber,
            result.Phone,
            result.Email,
            result.RegistrationDate);
}
