using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Features.Customers;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Features.Customers.DeleteCustomer;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomerById;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomers;
using TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Customers;

namespace TechChallengeWorkshop.Interface.Controllers;

[ApiController]
[Route("api/customers")]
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
    [EndpointDescription("Returns customer summaries ordered by name and ID. Use the customer-by-ID endpoint to retrieve associated vehicles.")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerSummaryResponse>>> Get(
        CancellationToken cancellationToken)
    {
        var results = await _getCustomersHandler.Handle(cancellationToken);
        var response = results.Select(ToSummaryResponse).ToArray();
        return Ok(response);
    }

    [HttpPost]
    [EndpointSummary("Create a customer")]
    [EndpointDescription("Registers a customer and returns its summary and stable identifier.")]
    [ProducesResponseType(typeof(CustomerSummaryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CustomerSummaryResponse>> Create(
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
        var response = ToSummaryResponse(result);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a customer by ID")]
    [EndpointDescription("Returns a customer using its stable identifier, including its associated vehicles.")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CustomerResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _getCustomerByIdHandler.Handle(id, cancellationToken);
        if (result is null)
            return CustomerNotFound();

        return Ok(ToResponse(result));
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update a customer by ID")]
    [EndpointDescription("Replaces all editable customer data while preserving its identifier and registration date, then returns the customer summary.")]
    [ProducesResponseType(typeof(CustomerSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CustomerSummaryResponse>> Update(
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
            return CustomerNotFound();

        return Ok(ToSummaryResponse(result));
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete a customer by ID")]
    [EndpointDescription("Deletes a customer by its stable identifier. Deletion is rejected when related records exist.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted = await _deleteCustomerHandler.Handle(id, cancellationToken);
        if (!deleted)
            return CustomerNotFound();

        return NoContent();
    }

    private ObjectResult CustomerNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Cliente não encontrado",
        detail: "Não existe cliente com o identificador informado.");

    private static CustomerSummaryResponse ToSummaryResponse(CustomerResult result) => new(
        result.Id,
        result.Name,
        result.DocumentType,
        result.DocumentNumber,
        result.Phone,
        result.Email,
        result.RegistrationDate);

    private static CustomerResponse ToResponse(CustomerDetailsResult result) => new(
        result.Customer.Id,
        result.Customer.Name,
        result.Customer.DocumentType,
        result.Customer.DocumentNumber,
        result.Customer.Phone,
        result.Customer.Email,
        result.Customer.RegistrationDate,
        result.Vehicles.Select(TechChallengeWorkshop.Interface.Contracts.Vehicles.VehicleResponse.FromResult).ToArray());
}
